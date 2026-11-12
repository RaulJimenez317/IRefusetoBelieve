using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Per-player controls. No attack action or gameplay rules.</summary>
[DefaultExecutionOrder(-200)]
public sealed class SurvivorInput : MonoBehaviour
{
    public ActorControlFrame ExternalControl { get; set; }
    private InputActionMap controls;
    private InputAction move, look, sprint, crouch, pickup, interact, ability, selection;
    private InputAction releaseCursor, shoulder;
    private bool cursorCaptured, lastCrouch;
    private int captureFrame;
    public Vector2 Move => ExternalControl != null ? ExternalControl.Move : Active ? move.ReadValue<Vector2>() : Vector2.zero;
    public Vector2 Look => ExternalControl != null ? ExternalControl.Look : Active ? look.ReadValue<Vector2>() : Vector2.zero;
    public bool LookingWithGamepad => look?.activeControl?.device is Gamepad;
    public bool Sprint => ExternalControl != null ? ExternalControl.Sprint : Active && sprint.IsPressed();
    public bool Crouch => ExternalControl != null ? ExternalControl.Crouch : InGameMenu.BlocksGameplay ? lastCrouch : Active && crouch.IsPressed();
    public bool PickupPressed => Active && pickup.WasPressedThisFrame();
    public bool InteractPressed => Active && interact.WasPressedThisFrame();
    public bool ShoulderHeld => ExternalControl != null ? ExternalControl.Shoulder : Active && shoulder.IsPressed();
    public bool InteractHeld => ExternalControl != null ? ExternalControl.Held : Active && interact.IsPressed();
    public bool AbilityPressed => ExternalControl != null ? ExternalControl.TakeAbility() : Active && ability.WasPressedThisFrame();
    public float SelectionDelta => Active ? selection.ReadValue<Vector2>().y : 0f;
    private bool Active => isActiveAndEnabled && Application.isFocused && controls != null
        && !InGameMenu.BlocksGameplay && cursorCaptured && Cursor.lockState == CursorLockMode.Locked
        && Time.frameCount > captureFrame;

    private void Awake()
    {
        controls = new InputActionMap("Survivor");
        move = controls.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
        move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        move.AddBinding("<Gamepad>/leftStick");
        look = controls.AddAction("Look", InputActionType.Value, "<Mouse>/delta"); look.AddBinding("<Gamepad>/rightStick");
        sprint = controls.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
        crouch = controls.AddAction("Crouch", InputActionType.Button, "<Keyboard>/c");
        pickup = controls.AddAction("Pickup", InputActionType.Button, "<Keyboard>/e");
        interact = controls.AddAction("Interact", InputActionType.Button, "<Mouse>/leftButton");
        ability = controls.AddAction("Ability", InputActionType.Button, "<Keyboard>/q");
        selection = controls.AddAction("Selection", InputActionType.Value, "<Mouse>/scroll");
        shoulder=controls.AddAction("ShoulderView",InputActionType.Button,"<Mouse>/rightButton");
        releaseCursor = controls.AddAction("ReleaseCursor", InputActionType.Button, "<Keyboard>/f1");
    }
    private void OnEnable()
    {
        controls?.Enable();
        SetCursorCaptured(Application.isFocused);
    }

    private void Update()
    {
        // F1 is the local debug cursor. Escape belongs exclusively to the game menu.
        if(Active)lastCrouch=crouch.IsPressed();
        if (!InGameMenu.BlocksGameplay && Application.isFocused && releaseCursor.WasPressedThisFrame())
            SetCursorCaptured(!cursorCaptured);
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) SetCursorCaptured(false);
    }

    public void CaptureGameplayCursor(bool captured) => SetCursorCaptured(captured);
    private void SetCursorCaptured(bool captured)
    {
        cursorCaptured = captured;
        Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !captured;
        // Ignore the capture frame to avoid mouse-warp deltas or accidental clicks.
        captureFrame = Time.frameCount;
    }

    private void OnDisable()
    {
        controls?.Disable();
        SetCursorCaptured(false);
    }
    private void OnDestroy() => controls?.Dispose();
}
