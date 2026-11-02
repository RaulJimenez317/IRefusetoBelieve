using System.Collections.Generic;
using UnityEngine;

/// <summary>Conservative standing-capsule sampling. Rejects uncertain destinations rather than starting an invalid round.</summary>
public sealed class MansionWalkability
{
    private readonly Dictionary<Vector2Int, List<Vector3>> floors = new();
    private readonly HashSet<Vector3> reachable = new();
    public int Count => reachable.Count;
    public static bool Actor(Collider c) => c.GetComponentInParent<LocalPlayerMovement>() != null || c.GetComponentInParent<MonsterMotor>() != null;
    public static bool Clear(Vector3 floor)
    {
        foreach (var c in Physics.OverlapCapsule(floor + Vector3.up * .64f, floor + Vector3.up * 1.68f, .52f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!Actor(c)) return false;
        return true;
    }
    private static bool Link(Vector3 a, Vector3 b)
    {
        Vector3 delta = b - a;
        foreach (var h in Physics.CapsuleCastAll(a + Vector3.up * .64f, a + Vector3.up * 1.68f, .52f,
            delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!Actor(h.collider)) return false;
        return true;
    }
    public MansionWalkability(Vector3 spawn, Bounds? configuredBounds = null)
    {
        Physics.SyncTransforms();
        var bounds=configuredBounds ?? new Bounds(new Vector3(4.5f,2.5f,6),new Vector3(97,21,98));
        for (int x = Mathf.FloorToInt(bounds.min.x); x <= Mathf.CeilToInt(bounds.max.x); x++)
        for (int z = Mathf.FloorToInt(bounds.min.z); z <= Mathf.CeilToInt(bounds.max.z); z++)
        {
            var list = new List<Vector3>();
            foreach (var hit in Physics.RaycastAll(new Vector3(x, bounds.max.y, z), Vector3.down, bounds.size.y, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!Actor(hit.collider) && hit.normal.y >= .65f && Clear(hit.point) && !list.Exists(v => Mathf.Abs(v.y-hit.point.y)<.1f)) list.Add(hit.point);
            if (list.Count > 0) floors[new Vector2Int(x,z)] = list;
        }
        Vector3? start = Nearest(spawn, 2);
        if (!start.HasValue) return;
        var queue = new Queue<Vector3>(); queue.Enqueue(start.Value); reachable.Add(start.Value);
        var directions = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (queue.Count > 0)
        {
            Vector3 a = queue.Dequeue(); var cell = new Vector2Int(Mathf.RoundToInt(a.x),Mathf.RoundToInt(a.z));
            foreach (var d in directions) if (floors.TryGetValue(cell+d, out var list)) foreach (var b in list)
                if (!reachable.Contains(b) && Mathf.Abs(a.y-b.y)<.65f && Link(a,b)) { reachable.Add(b); queue.Enqueue(b); }
        }
    }
    private Vector3? Nearest(Vector3 p, float radius)
    {
        Vector3? found = null; float best = radius*radius;
        foreach (var list in floors.Values) foreach (var v in list)
        { float distance = (v-p).sqrMagnitude; if (distance < best && Link(v,p)) { best=distance; found=v; } }
        return found;
    }
    public bool CanReach(Vector3 point)
    {
        if (!Clear(point)) return false;
        foreach (var p in reachable) if ((p-point).sqrMagnitude < 2.5f && Link(p,point)) return true;
        return false;
    }
}
