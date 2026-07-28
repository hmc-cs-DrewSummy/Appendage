using UnityEngine;

public class OrbitCamera : MonoBehaviour
{
    [Header("Target Setup")]
    [Tooltip("Drag your main Player Sphere here.")]
    public Transform target;
    [Tooltip("Optional: Will auto-detect on the Target if left blank.")]
    public PlayerInputHandler input;

    [Header("Orbit Tuning")]
    public float distance = 6f;
    public float height = 2.5f;
    public float yawSpeed = 130f;
    public float pitchAngle = 18f;
    public float smoothSpeed = 20f;

    private float currentYaw = 0f;
    private Vector3 currentVelocity;

    void Start()
    {
        if (target != null)
        {
            currentYaw = target.eulerAngles.y;
            if (input == null) input = target.GetComponent<PlayerInputHandler>();
        }
    }

    // LateUpdate guarantees the ball's physics movement is 100% finished before moving the camera!
    void LateUpdate()
    {
        if (target == null) return;

        // Line 45 compatibility: cleanly reads cameraYawInput from PlayerInputHandler!
        if (input != null && Mathf.Abs(input.cameraYawInput) > 0.01f)
        {
            currentYaw += input.cameraYawInput * yawSpeed * Time.deltaTime;
        }

        Quaternion rotation = Quaternion.Euler(pitchAngle, currentYaw, 0f);
        Vector3 desiredPosition = target.position - (rotation * Vector3.forward * distance) + (Vector3.up * height);

        // Smoothly glide to the target position to prevent micro-stuttering while rolling
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, 1f / smoothSpeed);
        transform.LookAt(target.position + (Vector3.up * (height * 0.4f)));
    }
}