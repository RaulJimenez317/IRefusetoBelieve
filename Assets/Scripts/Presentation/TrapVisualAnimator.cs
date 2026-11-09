using UnityEngine;

/// <summary>Mechanical jaw motion on project-owned mesh copies; no extra trap rules.</summary>
public sealed class TrapVisualAnimator : MonoBehaviour
{
    public Transform frontJaw,backJaw;
    [Range(0,85)] public float closedAngle=60;
    private bool caught;
    private float escape,closed;
    public float ClosedFraction=>closed;
    public void SetCaught(bool value)=>caught=value;
    public void SetEscapeProgress(float value)=>escape=Mathf.Clamp01(value);
    private void Update()
    {
        float target=caught?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.75f,1,escape)):0;
        closed=Mathf.MoveTowards(closed,target,Time.deltaTime*7);
        if(frontJaw!=null)frontJaw.localRotation=Quaternion.Euler(-closedAngle*closed,0,0);
        if(backJaw!=null)backJaw.localRotation=Quaternion.Euler(closedAngle*closed,0,0);
    }
}
