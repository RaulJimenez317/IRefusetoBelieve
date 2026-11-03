using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MansionIntegrityAudit
{
    [MenuItem("Tools/Mansion Escape/6 Audit and Repair Spawn Markers")]
    public static void Run() => Audit(true, false);

    [MenuItem("Tools/Mansion Escape/7 Inspect Open Mansion Without Saving")]
    public static void Inspect() => Audit(false, false);

    [MenuItem("Tools/Mansion Escape/8 Apply Approved Mechanism Markers")]
    public static void ApplyMechanisms() => Audit(true, true);

    private static void Audit(bool repair, bool mechanisms)
    {
        if (repair) ProjectQualityReview.Guard();
        else if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != MansionEscapeSetup.ScenePath) throw new InvalidOperationException("Open MansionEscapeScene first.");
        var world = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
        var root = world.transform.root.gameObject;
        bool active = root.activeSelf;
        var lines = new List<string>();
        int invalid = 0, repaired = 0, adjusted = 0;
        try
        {
            root.SetActive(true);
            Physics.SyncTransforms();
            var walk = new MansionWalkability(world.player.GetComponent<Rigidbody>().position - Vector3.up, world.navigationBounds);
            foreach (var point in world.points)
            {
                if (point == null) { lines.Add("INVALID missing point reference"); invalid++; continue; }
                var old = point.transform.position;
                string id = point.room + "/" + point.name;
                bool ok = point.IsValid();
                if (!ok)
                {
                    invalid++;
                    var hit = Ground(old, .02f, .15f);
                    string support = point.support != null ? ProjectQualityReview.PathOf(point.support.transform) : "none";
                    var overlaps = Physics.OverlapBox(old + Vector3.up*.11f,new Vector3(.19f,.1f,.19f),point.transform.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                    lines.Add($"INVALID {id} {old:F3} reachableFlag={point.reachable} expected={support} ray={Name(hit.collider)} normalY={hit.normal.y:F2} clearance={(point.approach != null && MansionWalkability.Clear(point.approach.position))} overlaps={string.Join(", ",overlaps.Where(c=>c!=point.support).Select(Name))}");
                    if (point.approach != null)
                    {
                        var a=point.approach.position;
                        lines.Add("APPROACH blockers " + string.Join(", ",Physics.OverlapCapsule(a+Vector3.up*.64f,a+Vector3.up*1.68f,.52f,
                            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(c=>!MansionWalkability.Actor(c)).Select(Name)));
                    }
                    if (repair && point.approach != null && !walk.CanReach(point.approach.position)
                        && FindApproach(walk, point.transform.position, point.approach.position.y, null, out var newApproach))
                    {
                        var oldApproach=point.approach.position;
                        point.approach.position=newApproach;
                        if (point.IsValid())
                        {
                            repaired++;
                            PrefabUtility.RecordPrefabInstancePropertyModifications(point.approach);
                            lines.Add($"REPAIRED {id} approach {oldApproach:F3} -> {newApproach:F3}");
                            continue;
                        }
                        point.approach.position=oldApproach;
                    }
                    if (repair && point.support != null && point.support.enabled && point.reachable && point.approach != null
                        && walk.CanReach(point.approach.position) && Repair(point, world.points))
                    {
                        repaired++;
                        lines.Add($"REPAIRED {id}: {old:F3} -> {point.transform.position:F3}");
                    }
                }
                lines.Add($"{(point.IsValid() ? "VALID" : "STILL INVALID")} {id} nav={(point.approach!=null && walk.CanReach(point.approach.position))}");
            }
            var capsule = world.player.GetComponent<CapsuleCollider>();
            foreach (var target in world.mechanisms)
            {
                if (target == null || target.approach == null) { lines.Add("MECHANISM missing reference/approach"); continue; }
                if (!walk.CanReach(target.approach.position) && (target.kind == MansionPuzzleTarget.Kind.Safe || target.kind == MansionPuzzleTarget.Kind.Generator))
                {
                    var face=target.Point;
                    if(target.kind==MansionPuzzleTarget.Kind.Generator)
                    {
                        var panel=target.GetComponentsInChildren<Collider>().FirstOrDefault(c=>c.name=="Front panel");
                        if(panel!=null) face=new Vector3(panel.bounds.center.x,panel.bounds.center.y,panel.bounds.min.z-.06f);
                    }
                    if(FindApproach(walk,face,target.approach.position.y,target.transform,out var next))
                    {
                        lines.Add($"PROPOSAL {target.label} approach={next:F3} interaction={face:F3}");
                        if(mechanisms && target.interactionPoint != null)
                        {
                            target.approach.position=next;
                            target.interactionPoint.position=face;
                            PrefabUtility.RecordPrefabInstancePropertyModifications(target.approach);
                            PrefabUtility.RecordPrefabInstancePropertyModifications(target.interactionPoint);
                            adjusted++;
                        }
                    }
                }
                Vector3 from = target.approach.position + Vector3.up * (capsule.height/2 - capsule.center.y + .31f);
                Vector3 delta = target.Point - from;
                var blockers = Physics.RaycastAll(from,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    .Where(h=>!MansionWalkability.Actor(h.collider) && !h.transform.IsChildOf(target.transform));
                lines.Add($"MECHANISM {target.label} approach={target.approach.position:F3} target={target.Point:F3} nav={walk.CanReach(target.approach.position)} distance={delta.magnitude:F2} occlusion={string.Join(", ", blockers.Select(h=>Name(h.collider)))}");
                if (target.kind == MansionPuzzleTarget.Kind.Generator)
                {
                    lines.Add($"GENERATOR scale={target.transform.lossyScale:F3}");
                    foreach (var c in target.GetComponentsInChildren<Collider>()) lines.Add($"COLLIDER {Name(c)} bounds={c.bounds}");
                    foreach (var r in target.GetComponentsInChildren<Renderer>()) lines.Add($"RENDER {r.name} bounds={r.bounds}");
                }
            }
            lines.Add($"Total={world.points.Length}; initially invalid={invalid}; repaired={repaired}; remaining invalid={invalid-repaired}.");
        }
        finally { root.SetActive(active); }
        Directory.CreateDirectory("Logs");
        File.WriteAllLines("Logs/MansionIntegrityAudit.txt",lines);
        if(repaired+adjusted>0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        if(repair && invalid==repaired && world.mechanisms.All(t=>t!=null && t.approach!=null) && !lines.Any(l=>l.StartsWith("MECHANISM") && l.Contains("nav=False"))) EditorApplication.ExecuteMenuItem("Tools/Mansion Escape/2 Run Puzzle And Round Checks");
    }

    private static string Name(Collider c) => c != null ? ProjectQualityReview.PathOf(c.transform) : "none";
    private static RaycastHit Ground(Vector3 p,float height,float distance)
    {
        Physics.Raycast(p+Vector3.up*height,Vector3.down,out var hit,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        return hit;
    }
    private static bool FindApproach(MansionWalkability walk, Vector3 target, float floorY, Transform owner, out Vector3 result)
    {
        foreach(float distance in new[]{.8f,1f,1.25f,1.5f,1.75f,1.95f})
        for(int angle=0;angle<24;angle++)
        {
            var p=new Vector3(target.x,floorY,target.z)+Quaternion.Euler(0,angle*15,0)*Vector3.back*distance;
            var floor=Ground(p,.22f,.45f);
            if(floor.collider==null || floor.normal.y<.9f || Mathf.Abs(floor.point.y-floorY)>.13f || !walk.CanReach(floor.point))continue;
            var eye=floor.point+Vector3.up*1.31f;
            Vector3 delta=target-eye;
            if(delta.magnitude>2.1f || Physics.RaycastAll(eye,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                .Any(h=>!MansionWalkability.Actor(h.collider) && (owner==null || !h.transform.IsChildOf(owner)))) continue;
            result=floor.point;
            return true;
        }
        result=default;
        return false;
    }

    private static bool Repair(MansionSpawnPoint point, MansionSpawnPoint[] points)
    {
        Vector3 old = point.transform.position;
        var bounds = point.support.bounds;
        var seeds = new[] { old, new Vector3(bounds.center.x,bounds.max.y,bounds.center.z) };
        foreach(var seed in seeds)
        foreach(float radius in new[]{0f,.1f,.2f,.35f,.5f,.7f})
        for(int step=0;step<(radius==0?1:12);step++)
        {
            Vector3 hint = seed + Quaternion.Euler(0,step*30,0)*Vector3.forward*radius;
            if(Vector3.Distance(hint,old)>1.25f) continue;
            var hit = Ground(hint,.3f,.65f);
            if(hit.collider!=point.support || hit.normal.y<.9f)continue;
            var candidate = hit.point + Vector3.up*.005f;
            if(points.Any(p=>p!=null && p!=point && Vector3.Distance(p.transform.position,candidate)<.45f))continue;
            var eye = point.approach.position + Vector3.up*1.31f;
            Vector3 delta=candidate-eye;
            if(delta.magnitude>2.15f || Physics.RaycastAll(eye,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                .Any(h=>h.collider!=point.support && !MansionWalkability.Actor(h.collider)))continue;
            point.transform.position=candidate;
            if(point.IsValid()) { PrefabUtility.RecordPrefabInstancePropertyModifications(point.transform); return true; }
        }
        point.transform.position=old;
        return false;
    }
}
