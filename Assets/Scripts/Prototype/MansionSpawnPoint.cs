using UnityEngine;

/// <summary>Authored support and separate standing approach, never a bare arbitrary position.</summary>
public sealed class MansionSpawnPoint : MonoBehaviour
{
    public string room;
    public Collider support;
    public Transform approach;
    public int allowedItems = 63;
    public bool reachable;
    public MansionPuzzleTarget Occupant { get; internal set; }
    // Existing masks retain their restrictions; medical supplies share only loose-item supports.
    public int EffectiveAllowedItems => (allowedItems & 57) != 0 ? allowedItems | (1 << (int)MansionPuzzleState.Item.Healing) : allowedItems;
    public bool Allows(MansionPuzzleState.Item item) => (EffectiveAllowedItems & (1 << (int)item)) != 0;
    public bool IsValid()
    {
        if (!reachable || support == null || !support.enabled || approach == null) return false;
        if (!Physics.Raycast(transform.position + Vector3.up * .02f, Vector3.down, out var hit, .15f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider != support || hit.normal.y < .9f) return false;
        if (!MansionWalkability.Clear(approach.position)) return false;
        foreach (var c in Physics.OverlapBox(transform.position + Vector3.up * .11f, new Vector3(.19f, .1f, .19f), transform.rotation,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (c != support) return false;
        return true;
    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Occupant != null ? Color.yellow : reachable ? Color.green : Color.red;
        Gizmos.DrawWireCube(transform.position + Vector3.up * .1f, new Vector3(.4f,.2f,.4f));
        Gizmos.DrawRay(transform.position, transform.forward * .4f);
        if (approach != null) Gizmos.DrawLine(transform.position, approach.position);
    }
}
