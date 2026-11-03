using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Curates existing dressing in the integrated mansion. Inactive variants remain in the scene.</summary>
public static class MansionFurnishingPass
{
    private const string GroupName = "House decoration - room compositions";
    private static readonly HashSet<string> Furniture = new()
    {
        "Armchair", "Sideboard", "Supply crate", "Covered furniture", "Meeting lectern", "Coat stand"
    };
    private static readonly HashSet<string> SmallProps = new()
    {
        "Candelabrum", "Reading papers", "Book pile", "Tea service", "Kitchen utensils", "Storage jars", "Potted plant", "Vase"
    };

    [MenuItem("Tools/Quality Review/8 Curate Mansion Furniture and Verify")]
    public static void Apply()
    {
        ProjectQualityReview.Guard();
        var scene = EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath);
        var world = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
        var template = world.transform.root;
        var group = template.GetComponentsInChildren<Transform>(true).Single(t => t.name == GroupName);
        var protectedObjects = world.mechanisms.SelectMany(t => new[] { t.transform, t.approach, t.interactionPoint, t.content != null ? t.content.transform : null }
            .Concat((t.blockers ?? Array.Empty<GameObject>()).Where(b => b != null).Select(b => b.transform)))
            .Concat(world.points.SelectMany(p => new[] { p.transform, p.approach, p.support.transform }))
            .Where(t => t != null).ToArray();
        var changed = new Dictionary<Transform, (Vector3 Position, Quaternion Rotation, bool Active)>();
        var report = new List<string>();
        bool active = template.gameObject.activeSelf;
        bool accepted = false;
        try
        {
            template.gameObject.SetActive(true);
            Physics.SyncTransforms();
            foreach (Transform room in group)
            {
                int separator = room.name.LastIndexOf(" - ", StringComparison.Ordinal);
                if (separator < 0) continue;
                string theme = room.name.Substring(separator + 3);
                if (!TryComposition(room.name, theme, out var keep)) continue;
                var objects = room.Cast<Transform>().Where(t => t.gameObject.activeSelf && !protectedObjects.Any(p => p.IsChildOf(t))).ToArray();
                var floor = objects.Where(t => Furniture.Contains(t.name)).ToArray();
                var bounds = floor.ToDictionary(t => t, GetBounds);
                var kept = keep.Select(name => floor.FirstOrDefault(t => t.name == name)).Where(t => t != null).ToArray();
                var retired = new List<string>();
                var arranged = new List<string>();
                foreach (var furniture in floor.Except(kept))
                    Retire(furniture);

                foreach (var name in new[] { "Framed silhouette", "Sect relief" })
                {
                    int limit = theme == "chapel" && room.name.StartsWith("Chapel") ? 0 : 1;
                    foreach (var extra in objects.Where(t => t.name == name).Skip(limit)) Retire(extra);
                }
                foreach (var clock in objects.Where(t => t.name == "Wall clock" && theme != "hall")) Retire(clock);

                var assignments = objects.Where(t => SmallProps.Contains(t.name)).ToLookup(t => NearestSurface(t, bounds));
                foreach (var furniture in floor)
                {
                    var attached = assignments[furniture].ToArray();
                    if (!kept.Contains(furniture))
                    {
                        foreach (var prop in attached) Retire(prop);
                        continue;
                    }
                    var surface = bounds[furniture];
                    var fit = attached.OrderBy(p => p.name == "Candelabrum").GroupBy(p => p.name).Select(g => g.First()).Take(2).ToArray();
                    foreach (var prop in attached.Except(fit)) Retire(prop);
                    for (int i = 0; i < fit.Length; i++)
                    {
                        var prop = fit[i];
                        var b = GetBounds(prop);
                        Vector3 offset = furniture.right * (fit.Length == 1 ? 0f : (i == 0 ? -.23f : .23f));
                        Vector3 target = surface.center + offset;
                        target.y = surface.max.y + .008f;
                        if (b.size.x + Mathf.Abs(offset.x) * 2 > surface.size.x || b.size.z + Mathf.Abs(offset.z) * 2 > surface.size.z)
                            continue;
                        Save(prop);
                        prop.position += target - new Vector3(b.center.x, b.min.y, b.center.z);
                        arranged.Add(prop.name);
                    }
                }

                var trunk = kept.FirstOrDefault(t => t.name == "Covered furniture");
                var crate = kept.FirstOrDefault(t => t.name == "Supply crate");
                if (trunk != null && crate != null && !assignments[trunk].Any())
                {
                    var b = bounds[trunk];
                    var anchor = bounds[crate];
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var candidate = new Vector3(anchor.center.x + side * (anchor.extents.x + b.extents.x + .15f), b.center.y, anchor.center.z);
                        if (Vector3.Distance(candidate, b.center) > 3f) continue;
                        if (!Physics.Raycast(new Vector3(candidate.x, b.min.y + .2f, candidate.z), Vector3.down, out var hit, .4f, ~0, QueryTriggerInteraction.Ignore)
                            || Mathf.Abs(hit.point.y - b.min.y) > .06f) continue;
                        if (Physics.OverlapBox(candidate, b.extents - Vector3.up * .04f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
                            .Any(c => !c.transform.IsChildOf(trunk))) continue;
                        Save(trunk);
                        trunk.position += candidate - b.center;
                        Physics.SyncTransforms();
                        arranged.Add("Covered trunk beside supplies");
                        break;
                    }
                }

                var chair = kept.FirstOrDefault(t => t.name == "Armchair");
                foreach (var rug in objects.Where(t => t.name == "Rug"))
                {
                    if (chair == null || theme != "lounge") { Retire(rug); continue; }
                    // Keep this flat, collision-free textile under the seating corner.
                    if (rug.GetComponentsInChildren<Collider>().Length != 0) continue;
                    var b = GetBounds(rug);
                    var position = chair.position + chair.forward * -.28f;
                    if (!Physics.Raycast(position + Vector3.up * .4f, Vector3.down, out var hit, .65f, ~0, QueryTriggerInteraction.Ignore)
                        || Mathf.Abs(hit.point.y - chair.position.y) > .08f) continue;
                    Vector3 center = new(position.x, b.center.y, position.z);
                    var half = b.extents;
                    half.y = .12f;
                    if (Physics.OverlapBox(center + Vector3.up * .14f, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
                        .Any(c => !c.transform.IsChildOf(chair))) continue;
                    Save(rug);
                    rug.position += new Vector3(position.x - b.center.x, 0, position.z - b.center.z);
                    arranged.Add("Rug under seating");
                }
                report.Add($"{room.name}: kept [{string.Join(", ", kept.Select(t => t.name))}]; retired [{string.Join(", ", retired)}]; arranged [{string.Join(", ", arranged)}]");

                void Retire(Transform item)
                {
                    Save(item);
                    item.gameObject.SetActive(false);
                    retired.Add(item.name);
                }
            }

            Physics.SyncTransforms();
            var walk = new MansionWalkability(world.player.GetComponent<Rigidbody>().position - Vector3.up, world.navigationBounds);
            if (world.points.Any(p => !p.IsValid() || !walk.CanReach(p.approach.position))
                || world.mechanisms.Any(t => t.approach == null || !walk.CanReach(t.approach.position)))
                throw new InvalidOperationException("A gameplay approach became invalid. Furniture edits restored.");
            accepted = true;
            report.Add($"Validated {world.points.Length} spawn supports and {world.mechanisms.Length} mechanism approaches.");
            report.Add($"Edited {changed.Count} existing decoration objects in {report.Count - 1} rooms.");
        }
        finally
        {
            if (!accepted)
                foreach (var (item, original) in changed)
                {
                    item.SetPositionAndRotation(original.Position, original.Rotation);
                    item.gameObject.SetActive(original.Active);
                }
            template.gameObject.SetActive(active);
        }
        foreach (var t in changed.Keys)
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Directory.CreateDirectory("Logs");
        File.WriteAllLines("Logs/MansionFurnishingPass.txt", report);
        ProjectQualityReview.RenderRoomsTo("Logs/QualityViewsFurniture");
        ProjectQualityReview.Audit();
        EditorApplication.ExecuteMenuItem("Tools/Mansion Escape/2 Run Puzzle And Round Checks");

        void Save(Transform item) => changed.TryAdd(item, (item.position, item.rotation, item.gameObject.activeSelf));
    }

    private static Transform NearestSurface(Transform prop, Dictionary<Transform, Bounds> candidates)
    {
        var b = GetBounds(prop);
        return candidates.Where(pair => Mathf.Abs(b.min.y - pair.Value.max.y) < .22f
                && Mathf.Abs(b.center.x - pair.Value.center.x) < pair.Value.extents.x + .16f
                && Mathf.Abs(b.center.z - pair.Value.center.z) < pair.Value.extents.z + .16f)
            .OrderBy(pair => (pair.Value.center - b.center).sqrMagnitude).Select(pair => pair.Key).FirstOrDefault();
    }

    private static Bounds GetBounds(Transform item)
    {
        var renderers = item.GetComponentsInChildren<Renderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static bool TryComposition(string room, string theme, out string[] furniture)
    {
        furniture = theme switch
        {
            "study" => new[] { "Sideboard" },
            "library" => new[] { "Sideboard" },
            "chapel" when room.StartsWith("Chapel") => Array.Empty<string>(),
            "chapel" => new[] { "Meeting lectern" },
            "kitchen" => new[] { "Sideboard", "Supply crate" },
            "hall" when room.StartsWith("Central") => new[] { "Coat stand" },
            "hall" => new[] { "Sideboard" },
            "lounge" => new[] { "Armchair", "Sideboard" },
            "dining" => new[] { "Sideboard" },
            "greenhouse" => new[] { "Supply crate", "Sideboard" },
            "bedroom" => new[] { "Sideboard", "Covered furniture" },
            "store" when room.StartsWith("Basement east") => new[] { "Sideboard", "Supply crate" },
            "store" => new[] { "Supply crate", "Covered furniture" },
            _ => null
        };
        return furniture != null;
    }
}
