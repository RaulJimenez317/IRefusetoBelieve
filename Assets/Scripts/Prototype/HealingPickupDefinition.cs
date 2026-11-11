using UnityEngine;

/// <summary>Own imported medical visual and the footprint accepted by existing object supports.</summary>
public sealed class HealingPickupDefinition : ScriptableObject
{
    public GameObject visual;
    public Sprite icon;
    public AudioClip useSound;
    public Bounds localBounds;
    public bool Fits(MansionSpawnPoint point)
    {
        if (point == null || !point.Allows(MansionPuzzleState.Item.Healing)) return false;
        var t = point.transform;
        foreach (var offset in new[] { Vector3.zero,
            new Vector3(localBounds.extents.x,0,localBounds.extents.z),
            new Vector3(-localBounds.extents.x,0,localBounds.extents.z),
            new Vector3(localBounds.extents.x,0,-localBounds.extents.z),
            new Vector3(-localBounds.extents.x,0,-localBounds.extents.z) })
        {
            var origin = t.position + t.rotation * (new Vector3(localBounds.center.x,0,localBounds.center.z)+offset);
            if (!Physics.Raycast(origin+Vector3.up*.02f,Vector3.down,out var hit,.15f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.collider != point.support || hit.normal.y < .9f) return false;
        }
        foreach(var c in Physics.OverlapBox(t.position+t.rotation*localBounds.center,localBounds.extents+Vector3.one*.005f,
            t.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) if(c != point.support) return false;
        return true;
    }
}
