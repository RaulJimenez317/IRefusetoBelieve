using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Read-only asset inventory; does not configure importers or save scenes.</summary>
public static class MonsterAssetInspection
{
    [MenuItem("Tools/Monster/Inspect Resources")]
    public static void Inspect()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        var report = new StringBuilder("Unity monster resource inventory (no configuration changes)\n");
        foreach (string path in Directory.GetFiles("Assets/Characters/Monster", "*.fbx", SearchOption.AllDirectories))
        {
            string assetPath = path.Replace('\\', '/');
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            var importer = (ModelImporter)AssetImporter.GetAtPath(assetPath);
            report.AppendLine(assetPath + " type=" + importer.animationType + " setup=" + importer.avatarSetup);
            if (model == null) { report.AppendLine("MISSING model"); continue; }
            var animator = model.GetComponent<Animator>();
            var avatar = animator != null ? animator.avatar : null;
            report.AppendLine($"avatar={avatar?.name} valid={avatar != null && avatar.isValid} human={avatar != null && avatar.isHuman}");
            foreach (var mesh in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                report.AppendLine($"mesh={mesh.name} vertices={mesh.sharedMesh?.vertexCount} bones={mesh.bones.Length} root={mesh.rootBone?.name} size={mesh.localBounds.size}");
            report.AppendLine("bones=" + string.Join(",", model.GetComponentsInChildren<Transform>(true).Select(t => t.name)));
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")))
                report.AppendLine($"clip={clip.name} length={clip.length} human={clip.isHumanMotion} loop={clip.isLooping}");
        }
        Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/MonsterResourceInspection.txt", report.ToString());
        Debug.Log("Monster resource inventory: Logs/MonsterResourceInspection.txt");
    }
}
