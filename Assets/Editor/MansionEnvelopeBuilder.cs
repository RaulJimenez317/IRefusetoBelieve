using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static partial class MansionSceneBuilder
{
    [MenuItem("Tools/I Refuse to Believe/Finish Mansion Envelope")]
    public static void FinishEnvelope()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ScenePath || GameObject.Find("Finished envelope") != null)
            throw new InvalidOperationException("Open MansionScene in Edit Mode; finish must not already exist.");
        PreserveOpenScene();
        wood = Load<Material>(Shared + "Floor_Planks025C.mat");
        stone = Load<Material>(Shared + "Threshold_PavingStones111.mat");
        stoneWall = Load<Material>(Output + "/StoneWall.mat");
        var root = new GameObject("Finished envelope").transform;
        var ceilings = Group("Upper ceilings - hide with Scene visibility for inspection", root);
        var optional = GameObject.Find("Playable upper floor").transform.Find("Optional upper ceilings - toggle for inspection");
        optional.gameObject.SetActive(true);
        foreach (float x in new[] { -15f, 15f }) Roof(new Vector3(x, UpperFloorY, 0), new Vector2(12, 10), ceilings, "Lateral room");
        Roof(new Vector3(-15, UpperFloorY, -30.5f), new Vector2(12, 15), ceilings, "Front upper room");
        Roof(new Vector3(-15, 0, -30.5f), new Vector2(12, 15), ceilings, "Front lower room");
        Roof(new Vector3(0.65f, UpperFloorY, -30.8f), new Vector2(10.1f, 19.6f), ceilings, "Main stairwell");
        Roof(new Vector3(-31.3f, UpperFloorY, 13.8f), new Vector2(21, 9.6f), ceilings, "Service stairwell");
        // A common high ceiling covers galleries and atrium without closing the atrium at floor height.
        Roof(new Vector3(0, UpperFloorY, 0), new Vector2(18, 18), ceilings, "Atrium and galleries");
        foreach (float x in new[] { -15f, 15f })
        foreach (float z in new[] { -7f, 7f }) Roof(new Vector3(x, UpperFloorY, z), new Vector2(12, 4), ceilings, "Outer gallery");
        foreach (float x in new[] { -7.5f, 7.5f })
        foreach (float z in new[] { -15f, 15f }) Roof(new Vector3(x, UpperFloorY, z), new Vector2(3, 3.4f), ceilings, "Side link");
        Roof(new Vector3(4, UpperFloorY, -22), new Vector2(3.2f, 2), ceilings, "Main stair doorway link");
        Roof(new Vector3(-6.7f, 0, -26.5f), new Vector2(4.6f, 3.2f), ceilings, "Lower front link");
        Roof(new Vector3(-3.3f, UpperFloorY, -26.5f), new Vector2(11.4f, 3.2f), ceilings, "Upper bridge");
        foreach (float y in new[] { 0f, UpperFloorY }) Roof(new Vector3(y == 0 ? -16 : -15, y, -22), new Vector2(3.2f, 2), ceilings, "Front north link");
        // Fill the exposed between-floor strip on the outside of the original house.
        var bands = Group("Between-floor masonry", root);
        foreach (float z in new[] { -21f, 21f })
        foreach (float x in new[] { -15f, 0f, 15f }) StructuralBand(new Vector3(x, 3.6f, z), z > 0 ? 0 : 180, 12, bands);
        foreach (float x in new[] { -21f, 21f }) StructuralBand(new Vector3(x, 3.6f, 0), x > 0 ? 90 : 270, 10, bands);
        var report = new StringBuilder();
        var source = Load<Material>("Assets/Maps/Glass/Glass/Examples/Pipelines/Materials/Glass.mat");
        var glass = new Material(source) { name = "Mansion window glass" };
        if (glass.shader == null || !glass.shader.isSupported || ShaderUtil.ShaderHasError(glass.shader))
            throw new InvalidOperationException("Imported glass shader unsupported; original preserved.");
        glass.SetColor("_TintColor", new Color(0.7f, 0.76f, 0.73f, 0.08f));
        glass.SetFloat("_ChromaticAberration", 0); glass.SetFloat("_DistortionStrength", 0.02f);
        AssetDatabase.CreateAsset(glass, Output + "/MansionWindowGlass.mat");
        Camera.main.GetUniversalAdditionalCameraData().requiresColorTexture = true;
        var windows = Group("Recessed window glazing - no new openings", root);
        int count = 0;
        foreach (var renderer in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshRenderer>()).ToArray())
        {
            if (!renderer.sharedMaterials.Any(m => m != null && m.name.StartsWith("dfk_window"))) continue;
            Bounds b = renderer.bounds;
            report.AppendLine("Window mesh " + HierarchyPath(renderer.transform) + " | " + b);
            // Small inset panes leave the existing frame, sill and wall geometry intact.
            bool alongX = b.size.x > b.size.z;
            Vector3 p = b.center + Vector3.up * 0.15f;
            Vector3 size = alongX ? new Vector3(0.85f, 1.1f, 0.25f) : new Vector3(0.25f, 1.1f, 0.85f);
            var pane = Primitive("Inset glazing " + (++count), PrimitiveType.Cube, p, size, glass, windows);
            pane.GetComponent<Collider>().enabled = false;
        }
        Physics.SyncTransforms();
        report.AppendLine("Glazing panes=" + count + "; imported glass original preserved; opaque texture enabled on scene camera only.");
        report.AppendLine(ValidateCurrent()); report.AppendLine(ValidateUpperFloor());
        report.AppendLine("Exposed floor-edge samples=" + AuditFloorEdges(report));
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        File.WriteAllText(Output + "/EnvelopeInspection.txt", report.ToString());
        Debug.Log("ENVELOPE FINISHED: " + count + " panes. See EnvelopeInspection.txt. Runtime and visual checks still required.");
    }

    [MenuItem("Tools/I Refuse to Believe/Refine Window Insets")]
    public static void RefineWindowInsets()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode only.");
        var windows = GameObject.Find("Finished envelope").transform.Find("Recessed window glazing - no new openings");
        foreach (Transform pane in windows)
        {
            Vector3 old = pane.localScale;
            if (old.y < 1.2f) continue;
            pane.localScale = old.x > old.z ? new Vector3(0.85f, 1.1f, 0.25f) : new Vector3(0.25f, 1.1f, 0.85f);
            pane.position += Vector3.up * 0.15f;
        }
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }
}
