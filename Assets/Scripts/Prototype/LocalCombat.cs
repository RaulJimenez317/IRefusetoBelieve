using UnityEngine;

/// <summary>Connects local match rules to scene physics and exploration.</summary>
public sealed class LocalCombat : MonoBehaviour
{
    public event System.Action HitReceived;
    [SerializeField] private bool externalBinding;
    public Vector3 LastImpactPoint {get;private set;}
    public Vector3 LastImpactNormal {get;private set;}
    public bool HoldAfterCapture { get; set; }
    public bool PresentationReplica {get;set;}
    public void PresentRemoteHit() { if(!enabled)HitReceived?.Invoke(); }
    public void BindOnline(Transform opponent) { monster=opponent;survivor=GetComponent<Rigidbody>();movement=GetComponent<LocalPlayerMovement>();_spawnPosition=survivor.position;_spawnRotation=survivor.rotation; }
    [SerializeField] private Transform monster;
    [SerializeField] private Rigidbody survivor;
    [SerializeField] private LocalPlayerMovement movement;
    [SerializeField] private LocalExploration exploration;
    [SerializeField, Min(0.1f)] private float attackRange = 1.8f;
    public LocalCombatState State { get; private set; }
    public LocalMonsterStatus MonsterStatus => monster != null ? monster.GetComponent<LocalMonsterStatus>() : null;
    public bool PlacementBlocked { get; private set; }
    public System.Func<bool> DayRespawn { get; set; }
    public bool CanSurvivorAct => (enabled || PresentationReplica) && !PlacementBlocked && State != null && State.CanAct;
    public void BindMonster(Transform target) => monster = target;
    private Vector3 _spawnPosition;
    private Quaternion _spawnRotation;
    public const float DayAbilityCooldown = 10f;
    private bool awaitingDayAbilities = true;

    private void Awake()
    {
        State = new LocalCombatState();
        if (!externalBinding && (monster == null || survivor == null || movement == null || exploration == null))
        {
            Debug.LogError("LocalCombat: faltan referencias de combate.", this);
            enabled = false;
            return;
        }
        if(externalBinding){survivor=GetComponent<Rigidbody>();movement=GetComponent<LocalPlayerMovement>();}
        _spawnPosition = survivor.position;
        _spawnRotation = survivor.rotation;
    }

    private void Update()
    {
        if(State.Transitioning)awaitingDayAbilities=true;
        if (exploration != null && exploration.Completed) State.FinishEscape();
        if (!HoldAfterCapture && State.Advance(Time.timeAsDouble))
        {
            if(DayRespawn!=null)
            {
                PlacementBlocked=!DayRespawn();
                ApplyMovementState();return;
            }
            survivor.linearVelocity = Vector3.zero;
            survivor.angularVelocity = Vector3.zero;
            survivor.position = _spawnPosition;
            survivor.rotation = _spawnRotation;
        }
        ApplyMovementState();
    }

    public void TryAttack(bool blockable = true)
    {
        if (!CanSurvivorAct) return;
        if (MonsterStatus != null && MonsterStatus.IsStunned) return;
        if (exploration != null && exploration.Completed) State.FinishEscape();
        Vector3 origin = monster.position;
        Vector3 destination = survivor.worldCenterOfMass;
        bool reachable = Vector3.Distance(origin, destination) <= attackRange;
        if (reachable && Physics.Linecast(origin, destination, out RaycastHit hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            reachable = hit.rigidbody == survivor;
        var ability = GetComponent<SurvivorAbilities>();
        bool defended = reachable && State.CanAttack(Time.timeAsDouble) && ability != null && ability.TryDefend(blockable);
        bool hitApplied = State.TryAttack(Time.timeAsDouble, reachable, defended);
        if(hitApplied && State.HitsToday>=2 && ability!=null && ability.AnimationSet!=null && ability.AnimationSet.death!=null)
            State.ExtendCapturePresentation(Time.timeAsDouble,ability.AnimationSet.death.length+.12);
        ApplyMovementState();
        if (hitApplied)
        {
            var bodyCollider=survivor.GetComponent<Collider>();
            Vector3 point=Vector3.Lerp(destination,bodyCollider!=null?bodyCollider.ClosestPoint(origin):destination,.65f);
            LastImpactPoint=point;LastImpactNormal=(origin-point).normalized;
            HitReceived?.Invoke();
            CombatBloodEffect.Spawn(gameObject,point,LastImpactNormal,CombatBloodEffect.Kind.SurvivorHit);
        }
    }

    private void ApplyMovementState()
    {
        // This adapter is enabled only on the local authority / online Host.
        // Wait for the actual day card and validated respawn, not a second UI timer.
        if(awaitingDayAbilities && CanSurvivorAct)
        {
            awaitingDayAbilities=false;
            GetComponent<SurvivorAbilities>()?.BeginDayCooldown(DayAbilityCooldown);
            MonsterStatus?.GetComponent<MonsterAbilities>()?.BeginDayCooldown(DayAbilityCooldown);
        }
        movement.SpeedMultiplier = State.SpeedMultiplier;
        movement.MovementLocked = !CanSurvivorAct;
        if (!CanSurvivorAct)
        {
            Vector3 velocity = survivor.linearVelocity;
            velocity.x = velocity.z = 0f;
            survivor.linearVelocity = velocity;
        }
    }
}
