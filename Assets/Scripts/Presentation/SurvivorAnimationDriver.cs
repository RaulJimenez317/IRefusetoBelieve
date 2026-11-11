using UnityEngine;

/// <summary>Reads physical/gameplay state and presents it without applying movement.</summary>
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Rigidbody), typeof(LocalPlayerMovement), typeof(LocalCrouch))]
public sealed class SurvivorAnimationDriver : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private LocalCombat combat;
    private Rigidbody body;
    private LocalPlayerMovement motor;
    private LocalCrouch posture;
    private SurvivorAbilities appearance;
    private Animator faceAnimator;
    private SurvivorAnimationSet faceSet;
    public Animator VisualAnimator => animator;
    public void BindVisual(Animator visual)
    {
        animator = visual;
        faceAnimator = null;
    }
    private static readonly int Speed = Animator.StringToHash("Speed");
    private static readonly int Running = Animator.StringToHash("IsRunning");
    private static readonly int Crouched = Animator.StringToHash("IsCrouched");
    private static readonly int Injured = Animator.StringToHash("IsInjured");

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        motor = GetComponent<LocalPlayerMovement>();
        posture = GetComponent<LocalCrouch>();
        appearance = GetComponent<SurvivorAbilities>();
        UpdateFace();
        if (combat == null) combat = GetComponent<LocalCombat>();
        if (animator == null || animator.runtimeAnimatorController == null || animator.applyRootMotion)
        {
            Debug.LogError("Survivor animation requires an assigned Animator with Apply Root Motion disabled.", this);
            enabled = false;
        }
    }

    private void UpdateFace()
    {
        var set = appearance != null ? appearance.AnimationSet : null;
        if (animator == faceAnimator && set == faceSet) return;
        set?.ApplyFace(animator);
        faceAnimator = animator;
        faceSet = set;
    }
    private void Update()
    {
        UpdateFace();
        Vector3 velocity = body.linearVelocity;
        float speed = new Vector2(velocity.x, velocity.z).magnitude;
        animator.SetFloat(Speed, motor.MovementLocked ? 0f : speed);
        animator.SetBool(Running, motor.IsRunning && !posture.IsCrouched && !motor.MovementLocked && speed > 0.1f);
        animator.SetBool(Crouched, posture.IsCrouched);
        animator.SetBool(Injured, combat != null && combat.State != null && combat.State.Wounded);
    }
}
