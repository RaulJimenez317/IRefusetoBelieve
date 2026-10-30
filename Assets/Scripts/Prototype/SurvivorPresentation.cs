using UnityEngine;

[RequireComponent(typeof(LocalPlayerMovement))]
public sealed class SurvivorPresentation : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private float turnSpeed = 540f;
    private LocalPlayerMovement motor;
    private void Awake() => motor = GetComponent<LocalPlayerMovement>();
    private void LateUpdate()
    {
        if (visual == null || motor.MoveDirection.sqrMagnitude < 0.001f) return;
        visual.rotation = Quaternion.RotateTowards(visual.rotation,
            Quaternion.LookRotation(motor.MoveDirection), turnSpeed * Time.deltaTime);
    }
}
