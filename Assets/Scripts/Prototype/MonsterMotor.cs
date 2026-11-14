using UnityEngine;

/// <summary>Rigidbody locomotion, independent of survivor abilities and animation.</summary>
[RequireComponent(typeof(Rigidbody), typeof(MonsterInput), typeof(LocalMonsterStatus))]
public sealed class MonsterMotor : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 4f, runSpeed = 6f;
    public const float MovementBalanceMultiplier = .9f;
    public float WalkSpeed => walkSpeed * MovementBalanceMultiplier;
    public float RunSpeed => runSpeed * MovementBalanceMultiplier;
    [SerializeField] private Transform visual;
    private Rigidbody body;
    private MonsterInput input;
    private LocalMonsterStatus status;
    private MonsterAbilities abilities;
    private MonsterAttack attack;
    public Transform VisualRoot => visual;
    public Vector3 Direction { get; private set; }
    public bool Running { get; private set; }
    public LocalCombat Combat { get; set; }
    public bool SessionLocked { get; set; }
    public bool CanAct => isActiveAndEnabled && !SessionLocked && !status.IsStunned && (Combat == null || Combat.CanSurvivorAct);
    private void Awake() { body = GetComponent<Rigidbody>(); input = GetComponent<MonsterInput>(); status = GetComponent<LocalMonsterStatus>(); abilities = GetComponent<MonsterAbilities>(); attack=GetComponent<MonsterAttack>();
        if(GetComponent<CharacterEquipment>()==null)gameObject.AddComponent<CharacterEquipment>();
        if(GetComponent<TrapCharacterPresentation>()==null)gameObject.AddComponent<TrapCharacterPresentation>();
        if(GetComponent<CharacterAudio>()==null)gameObject.AddComponent<CharacterAudio>(); }
    private void FixedUpdate()
    {
        var camera = Camera.main;
        Vector3 forward = input.ExternalControl != null ? input.ExternalControl.Forward : camera != null ? Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized : Vector3.forward;
        Vector3 right = input.ExternalControl != null ? Vector3.Cross(Vector3.up,forward) : camera != null ? Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized : Vector3.right;
        bool allowed = CanAct && (abilities == null || !abilities.IsBusy) && (attack==null || !attack.MovementBlocked);
        Direction = allowed ? Vector3.ClampMagnitude(forward * input.Move.y + right * input.Move.x, 1) : Vector3.zero;
        Running = allowed && input.Sprint && Direction.sqrMagnitude > 0.001f;
        var velocity = Direction * (Running ? RunSpeed : WalkSpeed); velocity.y = body.linearVelocity.y;
        body.linearVelocity = velocity;
        if (visual != null && Direction.sqrMagnitude > 0.001f)
            visual.rotation = Quaternion.RotateTowards(visual.rotation, Quaternion.LookRotation(Direction), 540 * Time.fixedDeltaTime);
    }
}
