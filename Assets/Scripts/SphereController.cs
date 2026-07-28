using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(PlayerInputHandler))]
public class SphereController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 25f;
    public float torqueStrength = 80f;
    public float jumpForce = 6f;

    [Header("Appendage Joint Setup")]
    public Rigidbody armRigidbody;
    public ConfigurableJoint armJoint;
    public Collider tipCollider;
    public Renderer[] appendageRenderers;

    [Header("Section 3.3: Hammer Weight Physics")]
    [Tooltip("Create an Empty GameObject at the tip of your arm and assign it here to concentrate mass at the hammerhead.")]
    public Transform tipCenterOfMass;

    [Header("Arm Velocity & Damping Tuning")]
    public float maxPitchSpeed = 220f;
    public float armAcceleration = 350f;
    public float armDeceleration = 500f;
    public float manualYawSpeed = 150f;
    public float activeSpringStrength = 25000f;
    public float activeDamper = 4500f;
    public bool invertAppendageRotation = false;

    [Header("Requirement D: Dynamic Yaw Alignment")]
    [Tooltip("How fast (in deg/sec) the arm's swing plane automatically swivels to align with your movement vector")]
    public float yawAlignmentSpeed = 180f;

    [Header("Section 4.2: Anti-Reaction & Vault Propulsion")]
    public float normalAngularDrag = 0.05f;
    public float vaultPropulsionBoost = 1.2f;

    [Header("Obstacle & Terrain Layers")]
    public LayerMask solidEnvironmentLayers;

    private Rigidbody playerRb;
    private PlayerInputHandler input;

    // Mute & Safe Unmute State Tracking
    private bool isMuted = false;
    private bool pendingUnmute = false;
    private bool canJump = true;

    // Arm Rotation State
    private float currentArmPitch = 0f;
    private float currentArmYaw = 0f;
    private float currentPitchVelocity = 0f;
    private Quaternion startLocalRot;
    private bool wasTipGrounded = false;

    // Respawn Parameters
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;

    void Start()
    {
        playerRb = GetComponent<Rigidbody>();
        input = GetComponent<PlayerInputHandler>();

        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        currentArmYaw = transform.eulerAngles.y;

        // SECTION 3.1: Enforce Sibling Hierarchy (No Transform Loops)
        if (armRigidbody != null && armRigidbody.transform.IsChildOf(transform))
        {
            armRigidbody.transform.SetParent(null, true);
        }

        // SECTION 4.1: Enforce Sphere Center of Mass at exact geometric origin
        playerRb.centerOfMass = Vector3.zero;

        // SECTION 3.2: Extreme solver precision to prevent joint stretching/disconnection
        playerRb.solverIterations = 25;
        playerRb.solverVelocityIterations = 25;

        if (armRigidbody != null)
        {
            armRigidbody.solverIterations = 25;
            armRigidbody.solverVelocityIterations = 25;

            // Concentrate physical mass at the hammerhead
            if (tipCenterOfMass != null)
            {
                armRigidbody.centerOfMass = armRigidbody.transform.InverseTransformPoint(tipCenterOfMass.position);
            }
        }

        if (armJoint != null && armRigidbody != null)
        {
            armJoint.rotationDriveMode = RotationDriveMode.Slerp;
            armJoint.projectionMode = JointProjectionMode.PositionAndRotation;
            armJoint.projectionDistance = 0.005f;
            armJoint.projectionAngle = 0.5f;
            armJoint.enablePreprocessing = false;

            startLocalRot = (Quaternion.Inverse(playerRb.rotation.normalized) * armRigidbody.rotation.normalized).normalized;
            SetJointMotorState(true);
        }
    }

    void Update()
    {
        if (input.resetTriggered)
        {
            ResetToSpawn();
            input.ResetTriggers();
            return;
        }

        if (input.jumpTriggered && canJump)
        {
            playerRb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            canJump = false;
        }

        HandleArmAcceleration();
        HandleMuteLogic();
        input.ResetTriggers();
    }

    void FixedUpdate()
    {
        bool isTipGrounded = CheckTipGrounded();

        HandleLinearMovement();
        UpdateArmJointTarget();
        HandleAntiReactionAndPropulsion(isTipGrounded);

        wasTipGrounded = isTipGrounded;

        if (pendingUnmute)
        {
            CheckAndApplySafeUnmute();
        }
    }

    /// <summary>
    /// Smoothly accelerates pitch velocity via Right Stick Y, and applies manual yaw swiveling via Right Stick X.
    /// </summary>
    void HandleArmAcceleration()
    {
        // Right Stick Y controls vertical pitch swinging
        float targetSpeed = input.appendageInput.y * maxPitchSpeed * (invertAppendageRotation ? -1f : 1f);

        if (Mathf.Abs(targetSpeed) > 0.01f)
        {
            currentPitchVelocity = Mathf.MoveTowards(currentPitchVelocity, targetSpeed, armAcceleration * Time.deltaTime);
        }
        else
        {
            currentPitchVelocity = Mathf.MoveTowards(currentPitchVelocity, 0f, armDeceleration * Time.deltaTime);
        }

        currentArmPitch += currentPitchVelocity * Time.deltaTime;
        currentArmPitch %= 360f;

        // Right Stick X allows manual left/right swiveling of the appendage plane
        if (Mathf.Abs(input.appendageInput.x) > 0.01f)
        {
            currentArmYaw += input.appendageInput.x * manualYawSpeed * Time.deltaTime;
            currentArmYaw %= 360f;
        }
    }

    /// <summary>
    /// Blends manual Right Stick X yaw with Requirement D (auto-aligning to Left Stick movement vector).
    /// </summary>
    void UpdateArmJointTarget()
    {
        if (armJoint == null || playerRb == null) return;

        GetCameraAxes(out Vector3 camForward, out Vector3 camRight);
        Vector3 moveDir = (camForward * input.moveInput.y + camRight * input.moveInput.x).normalized;

        // Requirement D: If moving with Left Stick and not manually overriding yaw with Right Stick X, auto-align
        if (moveDir.sqrMagnitude > 0.01f && Mathf.Abs(input.appendageInput.x) <= 0.01f)
        {
            float targetYaw = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
            currentArmYaw = Mathf.MoveTowardsAngle(currentArmYaw, targetYaw, yawAlignmentSpeed * Time.fixedDeltaTime);
        }

        Quaternion yawRot = Quaternion.Euler(0f, currentArmYaw, 0f).normalized;
        Quaternion pitchRot = Quaternion.AngleAxis(currentArmPitch, Vector3.right).normalized;
        Quaternion desiredWorldRot = (yawRot * pitchRot).normalized;

        Quaternion desiredRelRot = (Quaternion.Inverse(playerRb.rotation.normalized) * desiredWorldRot).normalized;
        Quaternion targetRot = (Quaternion.Inverse(desiredRelRot) * startLocalRot).normalized;

        if (!float.IsNaN(targetRot.x) && !float.IsNaN(targetRot.y) && !float.IsNaN(targetRot.z) && !float.IsNaN(targetRot.w))
        {
            armJoint.targetRotation = targetRot;
        }
    }

    /// <summary>
    /// SECTION 4.2: Cancels wheel-spin and centrifugal drift in mid-air, and injects vaulting propulsion on ground strike.
    /// </summary>
    void HandleAntiReactionAndPropulsion(bool isTipGrounded)
    {
        bool isSwinging = Mathf.Abs(currentPitchVelocity) > 10f;

        if (isSwinging && !isTipGrounded && !isMuted)
        {
            // 1. Reaction Torque Cancellation: Strip horizontal wheel-spin so the ball doesn't drive forward along the floor
            Vector3 verticalSpinOnly = Vector3.Project(playerRb.angularVelocity, Vector3.up);
            playerRb.angularVelocity = Vector3.Lerp(playerRb.angularVelocity, verticalSpinOnly, Time.fixedDeltaTime * 20f);
            playerRb.angularDamping = 50f;

            // 2. Centrifugal Drift Cancellation: Dampen horizontal linear drift caused by swinging weight in mid-air
            if (input.moveInput == Vector2.zero)
            {
                Vector3 verticalVelOnly = Vector3.Project(playerRb.linearVelocity, Vector3.up);
                playerRb.linearVelocity = Vector3.Lerp(playerRb.linearVelocity, verticalVelOnly, Time.fixedDeltaTime * 10f);
            }
        }
        else
        {
            playerRb.angularDamping = normalAngularDrag;
        }

        // Section 4.2 Grounded Propulsion Exception: Catapult upward when slamming the spinning hammer into terrain
        if (isTipGrounded && !wasTipGrounded && isSwinging && !isMuted)
        {
            Vector3 vaultForce = Vector3.up * Mathf.Abs(currentPitchVelocity) * vaultPropulsionBoost;
            playerRb.AddForce(vaultForce, ForceMode.Impulse);
            canJump = true;
        }
    }

    bool CheckTipGrounded()
    {
        if (tipCollider == null) return false;
        return Physics.CheckSphere(tipCollider.bounds.center, tipCollider.bounds.extents.magnitude * 0.4f, solidEnvironmentLayers, QueryTriggerInteraction.Ignore);
    }

    void HandleLinearMovement()
    {
        if (input.moveInput == Vector2.zero) return;

        GetCameraAxes(out Vector3 camForward, out Vector3 camRight);
        Vector3 moveDir = (camForward * input.moveInput.y + camRight * input.moveInput.x).normalized;

        // Left Stick applies both linear pushing force and rolling torque relative to camera orientation
        playerRb.AddForce(moveDir * moveSpeed, ForceMode.Force);
        Vector3 torqueVector = (camRight * input.moveInput.y) - (camForward * input.moveInput.x);
        playerRb.AddTorque(torqueVector * torqueStrength, ForceMode.Force);
    }

    void HandleMuteLogic()
    {
        if (input.isMuteHeld)
        {
            isMuted = true;
            pendingUnmute = false;
            SetAppendageTriggers(true);
            SetAppendageOpacity(0.3f);
        }
        else if (isMuted)
        {
            isMuted = false;
            pendingUnmute = true;
        }
    }

    /// <summary>
    /// SECTION 5: Safe Unmute Protocol. Prevents unmuting while the appendage is clipping inside environment geometry.
    /// </summary>
    void CheckAndApplySafeUnmute()
    {
        if (!IsAppendageInsideObstacle())
        {
            SetAppendageTriggers(false);
            SetAppendageOpacity(1.0f);
            pendingUnmute = false;
        }
    }

    bool IsAppendageInsideObstacle()
    {
        if (armRigidbody == null) return false;

        Collider[] colliders = armRigidbody.GetComponentsInChildren<Collider>();
        foreach (var col in colliders)
        {
            Collider[] hits = Physics.OverlapBox(
                col.bounds.center,
                col.bounds.extents,
                col.transform.rotation,
                solidEnvironmentLayers,
                QueryTriggerInteraction.Ignore
            );

            foreach (var hit in hits)
            {
                if (hit.transform != transform &&
                    !hit.transform.IsChildOf(armRigidbody.transform) &&
                    !hit.transform.IsChildOf(transform))
                {
                    return true;
                }
            }
        }
        return false;
    }

    void SetAppendageTriggers(bool isTrigger)
    {
        if (armRigidbody == null) return;
        Collider[] colliders = armRigidbody.GetComponentsInChildren<Collider>();
        foreach (var col in colliders)
        {
            col.isTrigger = isTrigger;
        }
    }

    void SetAppendageOpacity(float alpha)
    {
        if (appendageRenderers == null) return;
        foreach (var rend in appendageRenderers)
        {
            if (rend != null)
            {
                Color c = rend.material.color;
                c.a = alpha;
                rend.material.color = c;
            }
        }
    }

    void SetJointMotorState(bool active)
    {
        if (armJoint == null) return;
        JointDrive drive = new JointDrive();
        drive.positionSpring = active ? activeSpringStrength : 0f;
        drive.positionDamper = active ? activeDamper : 0f;
        drive.maximumForce = float.MaxValue;
        armJoint.slerpDrive = drive;
    }

    void GetCameraAxes(out Vector3 camForward, out Vector3 camRight)
    {
        camForward = Vector3.forward;
        camRight = Vector3.right;

        if (Camera.main != null)
        {
            camForward = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
            camRight = Vector3.ProjectOnPlane(Camera.main.transform.right, Vector3.up).normalized;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (((1 << collision.gameObject.layer) & solidEnvironmentLayers) != 0 || collision.gameObject.CompareTag("Environment"))
        {
            canJump = true;
        }
    }

    void ResetToSpawn()
    {
        transform.position = spawnPosition;
        transform.rotation = spawnRotation;
        playerRb.linearVelocity = Vector3.zero;
        playerRb.angularVelocity = Vector3.zero;

        if (armRigidbody != null)
        {
            armRigidbody.linearVelocity = Vector3.zero;
            armRigidbody.angularVelocity = Vector3.zero;
        }

        canJump = true;
        isMuted = false;
        pendingUnmute = false;
        currentArmPitch = 0f;
        currentArmYaw = transform.eulerAngles.y;
        currentPitchVelocity = 0f;
        wasTipGrounded = false;
        SetAppendageTriggers(false);
        SetAppendageOpacity(1.0f);
    }

    // VISUAL DEBUGGING: Draws a yellow sphere in the Scene view exactly over your active Center of Mass.
    private void OnDrawGizmosSelected()
    {
        if (armRigidbody != null)
        {
            Gizmos.color = Color.yellow;
            Vector3 worldCoM = Application.isPlaying
                ? armRigidbody.transform.TransformPoint(armRigidbody.centerOfMass)
                : (tipCenterOfMass != null ? tipCenterOfMass.position : armRigidbody.worldCenterOfMass);

            Gizmos.DrawWireSphere(worldCoM, 0.2f);
        }
    }
}