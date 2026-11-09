using UnityEngine;

/// <summary>Single-use primitive trap; only survivor colliders can trigger it.</summary>
public sealed class BearTrap : MonoBehaviour
{
    [SerializeField] private Transform leftJaw, rightJaw;
    public bool Active { get; private set; } = true;
    private SurvivorRestraint captive;
    private void Awake()
    {
        var library=Resources.Load<CombatEquipmentLibrary>("CombatEquipment");
        if(library==null || library.trap==null)return;
        // Preserve the original trigger and jaw anchors; only replace their presentation.
        foreach(var renderer in GetComponentsInChildren<Renderer>())renderer.enabled=false;
        Instantiate(library.trap,transform,false);
    }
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
        if(!Active)return;
        Active = false; var previous = captive; captive = null;
        if (previous != null && previous.IsTrapped) previous.Release();
        var trigger = GetComponent<Collider>(); if (trigger != null) trigger.enabled = false;
        if (leftJaw != null) leftJaw.localRotation = Quaternion.identity;
        if (rightJaw != null) rightJaw.localRotation = Quaternion.identity;
        if(Application.isPlaying){gameObject.SetActive(false);Destroy(gameObject);}
    }
    private void OnDisable() => Deactivate();
}
