using UnityEngine;

/// <summary>Independent temporary trap lock. Does not overwrite combat's MovementLocked.</summary>
public sealed class SurvivorRestraint : MonoBehaviour
{
    public event System.Action<Vector3> EscapeCompleted;
    public bool PresentationOnly { get; set; }
    private float remoteProgress;private bool remoteHeld;
    public void PresentRemote(BearTrap source,float progress,bool held) { if(!PresentationOnly)return;trap=source;remoteProgress=progress;remoteHeld=held; }
    private BearTrap trap;
    private TrapEscapeState escape;
    private SurvivorInput input;
    private LocalCombat combat;
    private Rigidbody body;private RigidbodyConstraints previousConstraints;private bool anchored;
    public bool IsTrapped => trap != null;
    public BearTrap Trap=>trap;
    public bool IsEscaping=>PresentationOnly?IsTrapped&&remoteHeld:IsTrapped && input!=null && input.InteractHeld;
    public float Progress => PresentationOnly?remoteProgress:escape?.Progress ?? 0;
    private void Awake() { body=GetComponent<Rigidbody>();input = GetComponent<SurvivorInput>(); combat = GetComponent<LocalCombat>(); if(GetComponent<TrapEscapeHUD>()==null)gameObject.AddComponent<TrapEscapeHUD>(); }
    public bool TryCapture(BearTrap source)
    {
        if (PresentationOnly || IsTrapped || source == null || input == null || (combat != null && !combat.CanSurvivorAct)) return false;
        trap = source; escape = new TrapEscapeState();
        if(body!=null)
        {
            previousConstraints=body.constraints;anchored=true;
            body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;
            body.constraints=previousConstraints|RigidbodyConstraints.FreezeAll;
        }
        GetComponent<SurvivorAbilities>()?.CancelCurrentAction();
        return true;
    }
    private void Update()
    {
        if (PresentationOnly || !IsTrapped) return;
        if ((combat != null && !combat.CanSurvivorAct) || escape.Advance(input.InteractHeld, Time.deltaTime)) Release();
    }
    public void Release() { if(PresentationOnly){trap=null;return;} if(trap!=null && escape!=null && escape.Progress>=TrapEscapeState.Duration){GameAudio.Play(GameSound.TrapPlace,trap.PressurePosition);EscapeCompleted?.Invoke(trap.PressurePosition);}if(anchored&&body!=null){body.constraints=previousConstraints;body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.WakeUp();}anchored=false;var previous = trap; trap = null; escape = null; if (previous != null) previous.Deactivate(); }
    private void OnDisable() => Release();
    private void OnGUI()
    {
        if(GetComponent<TrapEscapeHUD>()!=null)return;
        if(MansionRoundUI.OwnsPresentation)return;
        if (!IsTrapped || input == null || !input.enabled) return;
        float width = Mathf.Min(380, Screen.width - 24);
        GUI.Box(new Rect((Screen.width - width) / 2, Screen.height * .35f, width, 65),
            "Mantén clic izquierdo para liberarte\n" + Progress.ToString("0.0") + " / 5 s");
    }
}
