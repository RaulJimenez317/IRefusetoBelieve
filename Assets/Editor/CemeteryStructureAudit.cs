using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Read-only source measurements. Preview scenes are never saved over source content.</summary>
public static class CemeteryStructureAudit
{
    [MenuItem("Tools/Cemetery/1 Inspect Mansion And Cemetery Kit")]
    public static void Inspect()
    {
        Directory.CreateDirectory("Logs/Cemetery");
        var report=new StringBuilder("Read-only inspection; original scenes, prefabs and materials are not saved.\n");
        var scene=EditorSceneManager.OpenPreviewScene("Assets/Scenes/MansionEscapeScene.unity");
        try
        {
            var roots=scene.GetRootGameObjects();
            var session=roots.SelectMany(r=>r.GetComponentsInChildren<LocalSeriesSession>(true)).FirstOrDefault();
            var template=session!=null?(GameObject)new SerializedObject(session).FindProperty("roundTemplate").objectReferenceValue:null;
            if(template!=null)template.SetActive(true);
            var renderers=roots.SelectMany(r=>r.GetComponentsInChildren<Renderer>(false)).ToArray();
            if(renderers.Length>0){var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);report.AppendLine("Mansion active renderer bounds: "+b);}
            var all=roots.SelectMany(r=>r.GetComponentsInChildren<Collider>(false)).Where(c=>!c.isTrigger).ToArray();
            foreach(float y in new[]{-5.6f,0f,5.6f})
            {
                var deck=all.Where(c=>c.bounds.size.y<.8f&&Mathf.Abs(c.bounds.max.y-y)<.3f&&c.bounds.size.x>2&&c.bounds.size.z>2).ToArray();
                var cells=new HashSet<Vector2Int>();
                foreach(var c in deck){var b=c.bounds;for(int x=Mathf.CeilToInt(b.min.x);x<b.max.x;x++)for(int z=Mathf.CeilToInt(b.min.z);z<b.max.z;z++)cells.Add(new Vector2Int(x,z));}
                report.AppendLine($"Mansion y={y}: candidate horizontal deck colliders={deck.Length}; union 1m cells={cells.Count} (gross area proxy, not navigable area)");
            }
            foreach(var p in roots.SelectMany(r=>r.GetComponentsInChildren<MansionPuzzleWorld>(true)))report.AppendLine($"Puzzle template: {p.name}; points={p.points.Length}; mechanisms={p.mechanisms.Length}; bounds={p.navigationBounds}");
            foreach(var p in new[]{"Survivor","Monster"}){var c=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/"+p+".prefab").GetComponent<CapsuleCollider>();report.AppendLine($"{p}: radius={c.radius}; height={c.height}; center={c.center}");}
        }
        finally{EditorSceneManager.ClosePreviewScene(scene);}
        var preview=EditorSceneManager.NewPreviewScene();
        try
        {
            foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Cemetery Kit V1.25/Prefabs"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),preview);
                var rr=go.GetComponentsInChildren<Renderer>();
                if(rr.Length>0){var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);report.AppendLine(path+" | size="+b.size+" center="+b.center+" colliders="+go.GetComponentsInChildren<Collider>().Length+" shaders="+string.Join(",",rr.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.shader.name).Distinct()));}
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
        finally{EditorSceneManager.ClosePreviewScene(preview);}
        File.WriteAllText("Logs/Cemetery/Inspection.txt",report.ToString());Debug.Log("Cemetery source inspection saved to Logs/Cemetery/Inspection.txt");
    }
}
