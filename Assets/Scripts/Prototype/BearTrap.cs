using UnityEngine;

/// <summary>Single-use primitive trap; only survivor colliders can trigger it.</summary>
public sealed class BearTrap : MonoBehaviour
{
    [SerializeField] private Transform leftJaw, rightJaw;
    public bool Active { get; private set; } = true;
    private SurvivorRestraint captive;
    public bool TryCatch(GameObject target)
    {
        if (!Active || captive != null || target == null || target.GetComponent<LocalPlayerMovement>() == null) return false;
        var restraint = target.GetComponent<SurvivorRestraint>() ?? target.AddComponent<SurvivorRestraint>();
        if (!restraint.TryCapture(this)) return false;
        captive = restraint;
        if (leftJaw != null) leftJaw.localRotation = Quaternion.Euler(0, 0, -65);
        if (rightJaw != null) rightJaw.localRotation = Quaternion.Euler(0, 0, 65);
        return true;
    }
    private void OnTriggerEnter(Collider other) { if (other.attachedRigidbody != null) TryCatch(other.attachedRigidbody.gameObject); }
    public void Deactivate()
    {
        Active = false; var previous = captive; captive = null;
        if (previous != null && previous.IsTrapped) previous.Release();
        var trigger = GetComponent<Collider>(); if (trigger != null) trigger.enabled = false;
        if (leftJaw != null) leftJaw.localRotation = Quaternion.identity;
        if (rightJaw != null) rightJaw.localRotation = Quaternion.identity;
    }
    private void OnDisable() => Deactivate();
}
