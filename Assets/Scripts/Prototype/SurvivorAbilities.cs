using UnityEngine;

/// <summary>Local authority adapter: Q requests an ability; combat and physics resolve its effects.</summary>
[RequireComponent(typeof(SurvivorInteractor), typeof(LocalPlayerMovement))]
public sealed class SurvivorAbilities : MonoBehaviour
{
    [SerializeField] private SurvivorAbilityState.Kind ability;
    [SerializeField] private SurvivorAnimationSet animationSet;
    [SerializeField, Min(0.01f)] private float parryWindow = 0.25f;
    [SerializeField, Min(0)] private float parryCooldown = 22f, parryStun = 1f;
    [SerializeField, Min(0.01f)] private float dodgeDuration = 0.4f;
    [SerializeField, Min(0)] private float dodgeCooldown = 24f, dodgeSpeed = 8f;
    [SerializeField, Min(0)] private float pistolStun = 1.25f;
    [SerializeField, Min(0.1f)] private float pistolRange = 20f;
    private SurvivorInteractor interactor;
    private LocalPlayerMovement motor;
    private LocalCombat combat;
    private LocalExploration exploration;
    public const float PoliceCooldown = 90f;
    public bool Aiming { get; private set; }
    public Ray? RequestedAim { get; set; }
    public void PresentRemoteAim(bool value) { if(!enabled)Aiming=value; }
    public void PresentRemoteShot(Vector3 end) { if(enabled)return;LastShotEnd=end;Shot?.Invoke(); }
    public void PresentRemoteParry() { if(!enabled)Parried?.Invoke(); }
    public event System.Action Parried,Shot;
    public bool MovementBlocked => Presenting && ability==SurvivorAbilityState.Kind.Parry;
    private double visualUntil;
    private double dayReadyAt;
    public void BeginDayCooldown(float seconds)
    { Interrupt();dayReadyAt=Time.timeAsDouble+Mathf.Max(0,seconds);State.BeginDayCooldown(Time.timeAsDouble,seconds);Notice=""; }
    public SurvivorAbilityState State { get; private set; }
    public Vector3 DodgeDirection { get; private set; }
    public float DodgeSpeed => dodgeSpeed;
    public string Notice { get; private set; } = "";
    public bool LastShotHitMonster {get;private set;}
    public Vector3 LastShotEnd { get; private set; }
    public Vector3 LastShotNormal { get; private set; }
    public SurvivorAnimationSet AnimationSet => animationSet;
    public bool Allowed => isActiveAndEnabled && Time.timeAsDouble>=dayReadyAt && !motor.MovementLocked && !motor.IsRestrained && !(exploration != null && exploration.Completed)
        && (combat == null || combat.CanSurvivorAct);
    public bool Presenting => Allowed && (ability==SurvivorAbilityState.Kind.Pistol?Aiming:Time.timeAsDouble < visualUntil);

    private void Awake()
    {
        interactor = GetComponent<SurvivorInteractor>(); motor = GetComponent<LocalPlayerMovement>();
        combat = GetComponent<LocalCombat>(); exploration = GetComponent<LocalExploration>();
        if(GetComponent<CharacterEquipment>()==null)gameObject.AddComponent<CharacterEquipment>();
        if(GetComponent<TrapCharacterPresentation>()==null)gameObject.AddComponent<TrapCharacterPresentation>();
        ResetState();
        if(GetComponent<CharacterAudio>()==null)gameObject.AddComponent<CharacterAudio>();
        if(GetComponent<PistolShotVisual>()==null)gameObject.AddComponent<PistolShotVisual>();
    }
    private void OnEnable() { if (interactor != null) interactor.AbilityRequested += OnRequest; if(combat!=null)combat.HitReceived+=Interrupt; }
    private void OnDisable() { if (interactor != null) interactor.AbilityRequested -= OnRequest; if(combat!=null)combat.HitReceived-=Interrupt;Interrupt(); }
    private void Interrupt(){State?.CancelActive();visualUntil=0;Aiming=false;}
    public void CancelCurrentAction()=>Interrupt();
    private void OnRequest() => TryActivate();
    private void Update()
    {
        if (!Allowed) Interrupt();
        if (State.Ability == SurvivorAbilityState.Kind.Parry && State.Uses > 0 && !State.Defending(Time.timeAsDouble) && !State.ParrySucceeded && Notice == "Parry preparado")
            Notice = "Parry fallido";
    }
    private void ResetState()
    {
        State = new SurvivorAbilityState(ability, ability == SurvivorAbilityState.Kind.Parry ? parryCooldown : ability == SurvivorAbilityState.Kind.Dodge ? dodgeCooldown : PoliceCooldown,
            ability == SurvivorAbilityState.Kind.Parry ? parryWindow : ability == SurvivorAbilityState.Kind.Dodge ? dodgeDuration : 0.5f, 0, ability==SurvivorAbilityState.Kind.Pistol);
        visualUntil = 0; dayReadyAt=0; Aiming=false; Notice = "";
    }
    // Character selection/setup only; never called on capture or at a day boundary.
    public void Configure(SurvivorAbilityState.Kind kind, SurvivorAnimationSet set)
    { ability = kind; animationSet = set; if (Application.isPlaying) ResetState(); }

    public bool TryActivate()
    {
        double now = Time.timeAsDouble;
        if(ability==SurvivorAbilityState.Kind.Pistol)
        {
            if(Aiming){Aiming=false;Notice="Pistola guardada";return true;}
            if(!Allowed)return false;Aiming=true;Notice="Clic izquierdo · disparar | Q · guardar";return true;
        }
        // Defense follows the same clip interval as presentation, not the short physical impulse.
        double presentationDuration = System.Math.Max(State.Duration,animationSet!=null&&animationSet.special!=null?animationSet.special.length:0);
        if(Presenting || !State.TryActivate(now, Allowed, presentationDuration))return false;
        visualUntil = now + presentationDuration;
        if (ability == SurvivorAbilityState.Kind.Parry) Notice = "Parry preparado";
        else if (ability == SurvivorAbilityState.Kind.Dodge)
        {
            var animator = GetComponentInChildren<Animator>();
            Vector3 forward = animator != null ? animator.transform.parent.forward : transform.forward;
            Vector2 input = GetComponent<SurvivorInput>().Move;
            var camera = Camera.main;
            Vector3 requested = GetComponent<SurvivorInput>().ExternalControl != null ? GetComponent<SurvivorInput>().ExternalControl.Direction : camera != null
                ? Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized * input.y + Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized * input.x
                : motor.MoveDirection;
            DodgeDirection = Vector3.ProjectOnPlane(requested.sqrMagnitude > 0.001f ? requested : forward, Vector3.up).normalized;
            Notice = "Evasión";
        }
        return true;
    }
    public bool TryDefend(bool blockable)
    {
        if (!Allowed || !Presenting || !State.Defending(Time.timeAsDouble)) return false;
        if(State.Ability==SurvivorAbilityState.Kind.Dodge)return true;
        if(!blockable || State.Ability!=SurvivorAbilityState.Kind.Parry)return false;
        // Keep blocking through the clip, but never restart the stun for the same use.
        if(State.ParrySucceeded)return true;
        if(!State.TryParry(Time.timeAsDouble,true))return false;
        combat.MonsterStatus?.Stun(parryStun);
        Notice = "Parry: monstruo aturdido";
        Parried?.Invoke();
        return true;
    }
    public bool TryFire()
    {
        if(!Aiming || !Allowed || (!RequestedAim.HasValue && Camera.main==null) || !State.TryActivate(Time.timeAsDouble,true))return false;
        Fire();Shot?.Invoke();return true;
    }
    private void Fire()
    {
        var camera = Camera.main;
        if (!RequestedAim.HasValue && camera == null) { Notice = "Disparo sin cámara válida"; return; }
        Ray ray = RequestedAim ?? camera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
        Vector3 end = ray.GetPoint(pistolRange);
        var aim = FirstHit(ray.origin, ray.direction, pistolRange);
        if (aim.HasValue) end = aim.Value.point;
        // A second ray from the survivor prevents firing through a wall beside the camera.
        Vector3 origin = GetComponent<CharacterEquipment>()?.Muzzle != null ? GetComponent<CharacterEquipment>().Muzzle.position : transform.position + Vector3.up * 0.3f;
        Vector3 delta = end - origin;
        Vector3 chest=transform.position+Vector3.up*.3f;
        Vector3 barrel=origin-chest;
        // A protruding weapon must not allow the muzzle to skip a wall next to the body.
        var hit = FirstHit(chest,barrel.normalized,barrel.magnitude) ?? FirstHit(origin, delta.normalized, delta.magnitude + 0.01f);
        var target = hit.HasValue ? hit.Value.collider.GetComponentInParent<LocalMonsterStatus>() : null;
        bool valid = target != null && combat != null && target == combat.MonsterStatus;
        LastShotHitMonster=valid;
        if (valid)
        {
            target.Stun(pistolStun);
            CombatBloodEffect.Spawn(target.gameObject,hit.Value.point+hit.Value.normal*.015f,hit.Value.normal,CombatBloodEffect.Kind.MonsterShot);
        }
        LastShotEnd = hit.HasValue ? hit.Value.point : end;
        LastShotNormal = hit.HasValue ? hit.Value.normal : Vector3.up;
        Notice = valid ? "Impacto: monstruo aturdido" : "Disparo fallido";
    }
    private RaycastHit? FirstHit(Vector3 origin, Vector3 direction, float distance)
    {
        RaycastHit? nearest = null;
        foreach (var hit in Physics.RaycastAll(origin, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(transform) && (!nearest.HasValue || hit.distance < nearest.Value.distance)) nearest = hit;
        return nearest;
    }
}
