using UnityEngine;

[RequireComponent(typeof(LocalPlayerMovement))]
public sealed class SurvivorPresentation : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private float turnSpeed = 540f;
    public Transform VisualRoot => visual;
    private LocalPlayerMovement motor;
    private void Awake() => motor = GetComponent<LocalPlayerMovement>();
    private void LateUpdate()
    {
        if(visual==null)return;
        var ability=GetComponent<SurvivorAbilities>();
        if(ability!=null&&ability.Aiming&&Camera.main!=null){var controls=GetComponent<SurvivorInput>().ExternalControl;var forward=controls!=null?controls.Forward:Vector3.ProjectOnPlane(Camera.main.transform.forward,Vector3.up);if(forward.sqrMagnitude>.001f)visual.rotation=Quaternion.RotateTowards(visual.rotation,Quaternion.LookRotation(forward),turnSpeed*Time.deltaTime);return;}
        if(motor.MoveDirection.sqrMagnitude < 0.001f) return;
        visual.rotation = Quaternion.RotateTowards(visual.rotation,
            Quaternion.LookRotation(motor.MoveDirection), turnSpeed * Time.deltaTime);
    }
}
