using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Local monster controls; no survivor actions or ability rules.</summary>
[DefaultExecutionOrder(-200)]
public sealed class MonsterInput : MonoBehaviour
{
    public ActorControlFrame ExternalControl { get; set; }
    private InputActionMap map;
    private InputAction move, look, sprint, attack, portal, trap, cancel;
    private InputAction[] zones;
    private bool captured;
    private int captureFrame;
    private bool attackArmed;
    public bool Active => isActiveAndEnabled && Application.isFocused && captured
        && !InGameMenu.BlocksGameplay && Cursor.lockState == CursorLockMode.Locked && Time.frameCount > captureFrame;
    public Vector2 Move => ExternalControl != null ? ExternalControl.Move : Active ? move.ReadValue<Vector2>() : Vector2.zero;
    public Vector2 Look => ExternalControl != null ? ExternalControl.Look : Active ? look.ReadValue<Vector2>() : Vector2.zero;
    public bool Sprint => ExternalControl != null ? ExternalControl.Sprint : Active && sprint.IsPressed();
    public bool AttackPressed => ExternalControl != null ? ExternalControl.TakeAttack() : Active && attackArmed && attack.WasPressedThisFrame();
    public bool PortalPressed => ExternalControl != null ? ExternalControl.TakePortal() : Active && portal.WasPressedThisFrame();
    public bool TrapPressed => ExternalControl != null ? ExternalControl.TakeTrap() : Active && trap.WasPressedThisFrame();
    public int RequestedZone
    {
        get { if(ExternalControl!=null)return ExternalControl.Zone; if (Active) for (int i = 0; i < zones.Length; i++) if (zones[i].WasPressedThisFrame()) return i; return -1; }
    }
    private void Awake()
    {
        map = new InputActionMap("Monster");
        move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
        move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        look = map.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
        sprint = map.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
        attack = map.AddAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
        portal = map.AddAction("Portal", InputActionType.Button, "<Keyboard>/q");
        trap = map.AddAction("Trap", InputActionType.Button, "<Keyboard>/f");
        cancel = map.AddAction("Cursor", InputActionType.Button, "<Keyboard>/f1");
        zones = new InputAction[4];
        for (int i = 0; i < 4; i++) zones[i] = map.AddAction("Zone" + i, InputActionType.Button, "<Keyboard>/" + (i + 1));
    }
    private void OnEnable() { map?.Enable(); Capture(Application.isFocused); }
    private void Update()
    {
        if (!InGameMenu.BlocksGameplay && Application.isFocused && cancel.WasPressedThisFrame()) Capture(!captured);
        // A click used to enter/focus Game must be released before it can request an attack.
        if (Active && !attack.IsPressed()) attackArmed = true;
    }
    public void CaptureGameplayCursor(bool value) => Capture(value);
    private void Capture(bool value) { captured = value; captureFrame = Time.frameCount; attackArmed = false; Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !value; }
    private void OnApplicationFocus(bool value) { if (!value) Capture(false); }
    private void OnDisable() { map?.Disable(); Capture(false); }
    private void OnDestroy() => map?.Dispose();
}
