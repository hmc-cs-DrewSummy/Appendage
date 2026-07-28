using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputHandler : MonoBehaviour
{
    [Header("Current Input States (Read-Only)")]
    public Vector2 moveInput;
    public Vector2 appendageInput;
    public float cameraYawInput;
    public float cameraRotateInput => cameraYawInput; // Alias to guarantee zero compiler errors across scripts!
    public bool isMuteHeld;
    public bool resetTriggered;
    public bool jumpTriggered;

    // Input Actions
    private InputAction moveAction;
    private InputAction appendageAction;
    private InputAction cameraRotateAction;
    private InputAction muteAction;
    private InputAction resetAction;
    private InputAction jumpAction;

    void Awake()
    {
        // 1. Move Ball (Left Stick / WASD)
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("Dpad")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddBinding("<Gamepad>/leftStick");

        // 2. Move Appendage (Right Stick / IJKL / Arrows)
        appendageAction = new InputAction("Appendage", InputActionType.Value);
        appendageAction.AddCompositeBinding("Dpad")
            .With("Up", "<Keyboard>/i")
            .With("Down", "<Keyboard>/k")
            .With("Left", "<Keyboard>/j")
            .With("Right", "<Keyboard>/l");
        appendageAction.AddCompositeBinding("Dpad")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        appendageAction.AddBinding("<Gamepad>/rightStick");

        // 3. Rotate Camera (LB/RB Shoulders / Q/E Keys)
        cameraRotateAction = new InputAction("CameraRotate", InputActionType.Value);
        cameraRotateAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/q")
            .With("Positive", "<Keyboard>/e");
        cameraRotateAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Gamepad>/leftShoulder")
            .With("Positive", "<Gamepad>/rightShoulder");

        // 4. Mute Appendage (Left Shift / Gamepad Left Trigger)
        muteAction = new InputAction("Mute", InputActionType.Button);
        muteAction.AddBinding("<Keyboard>/leftShift");
        muteAction.AddBinding("<Gamepad>/leftTrigger");

        // 5. Reset / Respawn (R Key / Gamepad Select-View-Share)
        resetAction = new InputAction("Reset", InputActionType.Button);
        resetAction.AddBinding("<Keyboard>/r");
        resetAction.AddBinding("<Gamepad>/select");

        // 6. Jump (Spacebar / Gamepad South Button - A/Cross)
        jumpAction = new InputAction("Jump", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");
    }

    void OnEnable()
    {
        moveAction.Enable();
        appendageAction.Enable();
        cameraRotateAction.Enable();
        muteAction.Enable();
        resetAction.Enable();
        jumpAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
        appendageAction.Disable();
        cameraRotateAction.Disable();
        muteAction.Disable();
        resetAction.Disable();
        jumpAction.Disable();
    }

    void Update()
    {
        moveInput = moveAction.ReadValue<Vector2>();
        appendageInput = appendageAction.ReadValue<Vector2>();
        cameraYawInput = cameraRotateAction.ReadValue<float>();
        isMuteHeld = muteAction.IsPressed();

        if (resetAction.WasPressedThisFrame()) resetTriggered = true;
        if (jumpAction.WasPressedThisFrame()) jumpTriggered = true;
    }

    /// <summary>
    /// Consumes one-shot triggers so they do not fire across multiple frames.
    /// </summary>
    public void ResetTriggers()
    {
        resetTriggered = false;
        jumpTriggered = false;
    }
}