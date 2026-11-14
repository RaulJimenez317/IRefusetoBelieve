using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public enum OnlineButton { Sprint, Crouch, Attack, Ability, Portal, Trap, Hold, Shoulder, Pickup, NextItem, PreviousItem }
public struct OnlineInput : INetworkInput
{
    public Vector2 Move;
    public Vector3 Forward, AimOrigin, AimDirection;
    public NetworkButtons Buttons;
    public int Zone;
    public float LocalStamp;
}

/// <summary>One local device sampler per peer. Continuous controls travel through Fusion OnInput.</summary>
[DefaultExecutionOrder(-300)]
public sealed class OnlinePlayerInput : MonoBehaviour
{
    public OnlineActor Actor { get; set; }
    public bool MenuOpen { get; set; }
    private OnlineInput frame;
    private NetworkButtons latched;
    public OnlineInput? ProbeInput { get; set; }
    private bool captured;
    private int captureFrame;
    public float CaptureWaitMs {get;private set;}
    private void Update()
    {
        if(Actor==null || Actor.Object==null || !Actor.Object.IsValid || !Actor.HasInputAuthority)return;
        if(!MenuOpen&&Keyboard.current?.f1Key.wasPressedThisFrame==true)Capture(!captured);
        SampleDevice(true);
    }
    private void SampleDevice(bool sampleLook)
    {
        if(Actor==null || Actor.Object==null || !Actor.Object.IsValid || !Actor.HasInputAuthority)return;
        if(!Application.isFocused || MenuOpen){latched=default;frame=default;frame.Zone=-1;Actor.Controls.Look=Vector2.zero;return;}
        if(!captured || Time.frameCount<=captureFrame) {frame=default;frame.Zone=-1;Actor.Controls.Look=Vector2.zero;return;}
        var keyboard=Keyboard.current;var mouse=Mouse.current;if(keyboard==null||mouse==null)return;
        frame.Move=new Vector2((keyboard.dKey.isPressed?1:0)-(keyboard.aKey.isPressed?1:0),(keyboard.wKey.isPressed?1:0)-(keyboard.sKey.isPressed?1:0));
        frame.Move=Vector2.ClampMagnitude(frame.Move,1);
        if(sampleLook)Actor.Controls.Look=mouse.delta.ReadValue();Actor.Controls.Shoulder=mouse.rightButton.isPressed;
        var camera=Camera.main;
        frame.Forward=camera!=null?Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized:Vector3.forward;
        if(Actor.IsMonster){frame.AimOrigin=Vector3.zero;frame.AimDirection=Vector3.forward;}
        else
        {
            var ray=camera!=null?camera.ViewportPointToRay(new Vector3(.5f,.5f)):new Ray(Actor.transform.position,frame.Forward);
            frame.AimOrigin=ray.origin;frame.AimDirection=ray.direction;
        }
        frame.Buttons=default;
        frame.Buttons.Set(OnlineButton.Sprint,keyboard.leftShiftKey.isPressed);frame.Buttons.Set(OnlineButton.Crouch,keyboard.cKey.isPressed);
        frame.Buttons.Set(OnlineButton.Hold,mouse.leftButton.isPressed);frame.Buttons.Set(OnlineButton.Shoulder,mouse.rightButton.isPressed);
        frame.Buttons.Set(Actor.IsMonster?OnlineButton.Attack:OnlineButton.Hold,mouse.leftButton.isPressed);
        frame.Buttons.Set(Actor.IsMonster?OnlineButton.Portal:OnlineButton.Ability,keyboard.qKey.isPressed);
        frame.Buttons.Set(OnlineButton.Trap,Actor.IsMonster&&keyboard.fKey.isPressed);
        if(mouse.leftButton.wasPressedThisFrame)latched.Set(Actor.IsMonster?OnlineButton.Attack:OnlineButton.Hold,true);
        if(keyboard.qKey.wasPressedThisFrame)latched.Set(Actor.IsMonster?OnlineButton.Portal:OnlineButton.Ability,true);
        if(Actor.IsMonster&&keyboard.fKey.wasPressedThisFrame)latched.Set(OnlineButton.Trap,true);
        if(!Actor.IsMonster)
        {
            if(keyboard.eKey.wasPressedThisFrame)latched.Set(OnlineButton.Pickup,true);
            float scroll=mouse.scroll.ReadValue().y;
            if(scroll>0)latched.Set(OnlineButton.NextItem,true);else if(scroll<0)latched.Set(OnlineButton.PreviousItem,true);
        }
        frame.Zone=-1;
        if(keyboard.digit1Key.isPressed)frame.Zone=0;if(keyboard.digit2Key.isPressed)frame.Zone=1;if(keyboard.digit3Key.isPressed)frame.Zone=2;if(keyboard.digit4Key.isPressed)frame.Zone=3;
        frame.LocalStamp=Time.realtimeSinceStartup;
    }
    public OnlineInput Read()
    {
        // Fusion may request input before MonoBehaviour.Update. Poll the device here
        // too, without applying mouse delta or cursor-toggle actions more than once.
        if(!ProbeInput.HasValue && !OnlineResponseSettings.LegacyTiming)SampleDevice(false);
        var result=ProbeInput??frame;
        CaptureWaitMs=ProbeInput.HasValue||frame.LocalStamp<=0?0:Mathf.Max(0,(Time.realtimeSinceStartup-frame.LocalStamp)*1000);
        if(ProbeInput.HasValue || result.LocalStamp<=0)result.LocalStamp=Time.realtimeSinceStartup;
        if(ProbeInput.HasValue)return result;
        for(int i=0;i<11;i++)if(latched.IsSet(i))result.Buttons.Set(i,true);
        latched=default;return result;
    }
    public void Capture(bool value)
    {
        captured=value;captureFrame=Time.frameCount;if(!value){latched=default;frame=default;frame.Zone=-1;}Cursor.visible=!value;Cursor.lockState=value?CursorLockMode.Locked:CursorLockMode.None;
    }
    public void ResetGameplay(){Capture(false);Actor=null;MenuOpen=false;ProbeInput=null;}
    private void OnApplicationFocus(bool value){if(!value)Capture(false);}
    private void OnDisable()=>ResetGameplay();
}
