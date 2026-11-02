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
    [SerializeField, Min(0)] private float pistolCooldown = 12f, pistolStun = 1.25f;
    [SerializeField, Min(1)] private int pistolAmmo = 3;
    [SerializeField, Min(0.1f)] private float pistolRange = 20f;
    private SurvivorInteractor interactor;
    private LocalPlayerMovement motor;
    private LocalCombat combat;
    private LocalExploration exploration;
    private double visualUntil;
    public SurvivorAbilityState State { get; private set; }
    public Vector3 DodgeDirection { get; private set; }
    public float DodgeSpeed => dodgeSpeed;
    public string Notice { get; private set; } = "";
    public Vector3 LastShotEnd { get; private set; }
    public SurvivorAnimationSet AnimationSet => animationSet;
    public bool Allowed => isActiveAndEnabled && !motor.MovementLocked && !motor.IsRestrained && !(exploration != null && exploration.Completed)
        && (combat == null || combat.CanSurvivorAct);
    public bool Presenting => Allowed && Time.timeAsDouble < visualUntil;

    private void Awake()
    {
        interactor = GetComponent<SurvivorInteractor>(); motor = GetComponent<LocalPlayerMovement>();
        combat = GetComponent<LocalCombat>(); exploration = GetComponent<LocalExploration>();
        ResetState();
    }
    private void OnEnable() { if (interactor != null) interactor.AbilityRequested += OnRequest; }
    private void OnDisable() { if (interactor != null) interactor.AbilityRequested -= OnRequest; State?.CancelActive(); visualUntil = 0; }
    private void OnRequest() => TryActivate();
    private void Update()
    {
        if (!Allowed) { State.CancelActive(); visualUntil = 0; }
        if (State.Ability == SurvivorAbilityState.Kind.Parry && State.Uses > 0 && !State.Active(Time.timeAsDouble) && !State.ParrySucceeded && Notice == "Parry preparado")
            Notice = "Parry fallido";
    }
    private void ResetState()
    {
        State = new SurvivorAbilityState(ability, ability == SurvivorAbilityState.Kind.Parry ? parryCooldown : ability == SurvivorAbilityState.Kind.Dodge ? dodgeCooldown : pistolCooldown,
            ability == SurvivorAbilityState.Kind.Parry ? parryWindow : ability == SurvivorAbilityState.Kind.Dodge ? dodgeDuration : 0.5f, pistolAmmo);
        visualUntil = 0; Notice = "";
    }
    // Character selection/setup only; never called on capture or at a day boundary.
    public void Configure(SurvivorAbilityState.Kind kind, SurvivorAnimationSet set)
    { ability = kind; animationSet = set; if (Application.isPlaying) ResetState(); }

    public bool TryActivate()
    {
        double now = Time.timeAsDouble;
        if (!State.TryActivate(now, Allowed)) return false;
        visualUntil = now + (ability == SurvivorAbilityState.Kind.Parry ? Mathf.Max(parryWindow, animationSet != null && animationSet.special != null ? animationSet.special.length : parryWindow) : State.Duration);
        if (ability == SurvivorAbilityState.Kind.Parry) Notice = "Parry preparado";
        else if (ability == SurvivorAbilityState.Kind.Dodge)
        {
            var animator = GetComponentInChildren<Animator>();
            Vector3 forward = animator != null ? animator.transform.parent.forward : transform.forward;
            Vector2 input = GetComponent<SurvivorInput>().Move;
            var camera = Camera.main;
            Vector3 requested = camera != null
                ? Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized * input.y + Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized * input.x
                : motor.MoveDirection;
            DodgeDirection = Vector3.ProjectOnPlane(requested.sqrMagnitude > 0.001f ? requested : forward, Vector3.up).normalized;
            Notice = "Evasión";
        }
        else Fire();
        return true;
    }
    public bool TryDefend(bool blockable)
    {
        if (!Allowed || !State.TryParry(Time.timeAsDouble, blockable)) return false;
        combat.MonsterStatus?.Stun(parryStun);
        Notice = "Parry: monstruo aturdido";
        return true;
    }
    private void Fire()
    {
        var camera = Camera.main;
        if (camera == null) { Notice = "Disparo sin cámara válida"; return; }
        Ray ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
        Vector3 end = ray.GetPoint(pistolRange);
        var aim = FirstHit(ray.origin, ray.direction, pistolRange);
        if (aim.HasValue) end = aim.Value.point;
        // A second ray from the survivor prevents firing through a wall beside the camera.
        Vector3 origin = transform.position + Vector3.up * 0.3f;
        Vector3 delta = end - origin;
        var hit = FirstHit(origin, delta.normalized, delta.magnitude + 0.01f);
        var target = hit.HasValue ? hit.Value.collider.GetComponentInParent<LocalMonsterStatus>() : null;
        bool valid = target != null && combat != null && target == combat.MonsterStatus;
        if (valid) target.Stun(pistolStun);
        LastShotEnd = hit.HasValue ? hit.Value.point : end;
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
