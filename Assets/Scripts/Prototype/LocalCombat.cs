using UnityEngine;

/// <summary>Connects local match rules to scene physics and exploration.</summary>
public sealed class LocalCombat : MonoBehaviour
{
    public event System.Action HitReceived;
    [SerializeField] private Transform monster;
    [SerializeField] private Rigidbody survivor;
    [SerializeField] private LocalPlayerMovement movement;
    [SerializeField] private LocalExploration exploration;
    [SerializeField, Min(0.1f)] private float attackRange = 1.8f;
    public LocalCombatState State { get; private set; }
    public LocalMonsterStatus MonsterStatus => monster != null ? monster.GetComponent<LocalMonsterStatus>() : null;
    public bool CanSurvivorAct => enabled && State != null && State.CanAct;
    public void BindMonster(Transform target) => monster = target;
    private Vector3 _spawnPosition;
    private Quaternion _spawnRotation;

    private void Awake()
    {
        State = new LocalCombatState();
        if (monster == null || survivor == null || movement == null || exploration == null)
        {
            Debug.LogError("LocalCombat: faltan referencias de combate.", this);
            enabled = false;
            return;
        }
        _spawnPosition = survivor.position;
        _spawnRotation = survivor.rotation;
    }

    private void Update()
    {
        if (exploration.Completed) State.FinishEscape();
        if (State.Advance(Time.timeAsDouble))
        {
            survivor.linearVelocity = Vector3.zero;
            survivor.angularVelocity = Vector3.zero;
            survivor.position = _spawnPosition;
            survivor.rotation = _spawnRotation;
        }
        ApplyMovementState();
    }

    public void TryAttack(bool blockable = true)
    {
        if (!enabled || State == null) return;
        if (MonsterStatus != null && MonsterStatus.IsStunned) return;
        if (exploration.Completed) State.FinishEscape();
        Vector3 origin = monster.position;
        Vector3 destination = survivor.worldCenterOfMass;
        bool reachable = Vector3.Distance(origin, destination) <= attackRange;
        if (reachable && Physics.Linecast(origin, destination, out RaycastHit hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            reachable = hit.rigidbody == survivor;
        var ability = GetComponent<SurvivorAbilities>();
        bool defended = reachable && State.CanAttack(Time.timeAsDouble) && ability != null && ability.TryDefend(blockable);
        bool hitApplied = State.TryAttack(Time.timeAsDouble, reachable, defended);
        ApplyMovementState();
        if (hitApplied) HitReceived?.Invoke();
    }

    private void ApplyMovementState()
    {
        movement.SpeedMultiplier = State.SpeedMultiplier;
        movement.MovementLocked = !State.CanAct;
        if (!State.CanAct)
        {
            Vector3 velocity = survivor.linearVelocity;
            velocity.x = velocity.z = 0f;
            survivor.linearVelocity = velocity;
        }
    }
}
