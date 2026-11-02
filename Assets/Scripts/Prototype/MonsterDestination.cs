using UnityEngine;

/// <summary>Scene-authored zone anchor; checked again against current physics before every arrival.</summary>
public sealed class MonsterDestination : MonoBehaviour
{
    public enum Zone { Floor1, Floor2, Garden, Basement }
    public Zone zone;
    public bool TryGetPosition(CapsuleCollider traveller, out Vector3 position)
        => TryPosition(transform.position, traveller, out position);

    public static bool TryPosition(Vector3 floorHint, CapsuleCollider traveller, out Vector3 position)
    {
        position = default;
        if (traveller == null || !Physics.Raycast(floorHint + Vector3.up * 0.6f, Vector3.down, out var floor, 1.3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.9f) return false;
        // Gameplay prefabs have identity scale and a vertical capsule. Reject unsupported shapes.
        if (traveller.direction != 1 || (traveller.transform.lossyScale - Vector3.one).sqrMagnitude > 0.001f) return false;
        position = floor.point + Vector3.up * (traveller.height / 2 + 0.06f) - traveller.center;
        Vector3 center = position + traveller.center;
        float half = Mathf.Max(0, traveller.height / 2 - traveller.radius);
        foreach (var hit in Physics.OverlapCapsule(center - Vector3.up * half, center + Vector3.up * half,
                     traveller.radius + 0.02f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(traveller.transform)) return false;
        // Support around the whole footprint, not just a point beside an edge.
        foreach (Vector3 offset in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            if (!Physics.Raycast(floor.point + offset * traveller.radius * 0.85f + Vector3.up * 0.1f,
                    Vector3.down, out var support, 0.25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || support.normal.y < 0.9f) return false;
        return true;
    }
    private void OnDrawGizmos() { Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.6f); }
}
