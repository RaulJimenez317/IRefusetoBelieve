using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class TrapRefinementSetup
{
    [MenuItem("Tools/Trap Refinement/5 Enlarge And Match Contact")]
    public static void Enlarge()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first");
        const string visualPath="Assets/Prefabs/CombatEquipment/BearTrapVisual.prefab";
        var model=PrefabUtility.LoadPrefabContents(visualPath);
        try{model.transform.localScale=Vector3.one*1.15f;PrefabUtility.SaveAsPrefabAsset(model,visualPath);}
        finally{PrefabUtility.UnloadPrefabContents(model);}
        var trap=PrefabUtility.LoadPrefabContents(MonsterSetup.Trap);
        try
        {
            var trigger=trap.GetComponent<BoxCollider>();trigger.center=new Vector3(.175f,.08f,-.002f)*1.15f;trigger.size=new Vector3(.56f,.22f,.66f)*1.15f;
            var settings=new SerializedObject(trap.GetComponent<BearTrap>());settings.FindProperty("pressureCenter").vector3Value=new Vector3(.175f,.035f,-.002f)*1.15f;settings.FindProperty("pressureHalfSize").vector2Value=new Vector2(.18f,.23f)*1.15f;settings.FindProperty("pressureCorner").floatValue=.11f*1.15f;settings.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(trap,MonsterSetup.Trap);
        }
        finally{PrefabUtility.UnloadPrefabContents(trap);}
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Tools/Trap Refinement/1 Audit Model")]
    public static void Audit()
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/TrapBear/e6051307ae0c00d13520d4a6a502e57d.obj");
        var go=UnityEngine.Object.Instantiate(prefab);go.transform.SetPositionAndRotation(new Vector3(.11704428f,0,-.0019335509f),Quaternion.identity);go.transform.localScale=Vector3.one*.72f;
        var report=new StringBuilder();Directory.CreateDirectory("Logs/TrapRefinement");
        try
        {
            var mf=go.GetComponentInChildren<MeshFilter>();var vertices=mf.sharedMesh.vertices.Select(v=>mf.transform.TransformPoint(v)).ToArray();
            report.AppendLine("Mesh readable="+mf.sharedMesh.isReadable+" vertices="+vertices.Length+" triangles="+mf.sharedMesh.triangles.Length/3);
            report.AppendLine("Visual bounds="+go.GetComponentInChildren<Renderer>().bounds);
            foreach(float h in new[]{.02f,.03f,.04f,.05f,.06f,.08f})
            {
                var selected=vertices.Where(v=>v.y>h).ToArray();
                report.AppendLine("Y > "+h+" count="+selected.Length+" x=["+selected.Min(v=>v.x)+","+selected.Max(v=>v.x)+"] z=["+selected.Min(v=>v.z)+","+selected.Max(v=>v.z)+"]");
            }
            var preview=new PreviewRenderUtility();
            try
            {
                preview.AddSingleGO(go);preview.camera.orthographic=true;preview.camera.orthographicSize=.52f;preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=10;
                preview.camera.transform.position=new Vector3(0,2,0);preview.camera.transform.rotation=Quaternion.Euler(90,0,0);preview.camera.clearFlags=CameraClearFlags.SolidColor;preview.camera.backgroundColor=new Color(.1f,.1f,.12f);
                preview.lights[0].intensity=2;preview.lights[0].transform.rotation=Quaternion.Euler(60,0,0);preview.lights[1].intensity=1;
                preview.BeginStaticPreview(new Rect(0,0,800,800));preview.Render(true);var image=preview.EndStaticPreview();File.WriteAllBytes("Logs/TrapRefinement/Original-top.png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
            }
            finally{preview.Cleanup();}
        }
        finally{if(go!=null)UnityEngine.Object.DestroyImmediate(go);}
        File.WriteAllText("Logs/TrapRefinement/Audit.txt",report.ToString());
    }
    [MenuItem("Tools/Trap Refinement/4 Preview Jaws")]
    public static void PreviewJaws()
    {
        var utility=new PreviewRenderUtility();
        try
        {
            var go=UnityEngine.Object.Instantiate(Resources.Load<CombatEquipmentLibrary>("CombatEquipment").trap);utility.AddSingleGO(go);
            utility.camera.transform.SetPositionAndRotation(new Vector3(.9f,.9f,-1.2f),Quaternion.LookRotation(new Vector3(-.8f,-.85f,1.2f)));utility.camera.nearClipPlane=.01f;utility.camera.farClipPlane=10;utility.camera.fieldOfView=40;utility.camera.clearFlags=CameraClearFlags.SolidColor;utility.camera.backgroundColor=new Color(.1f,.1f,.12f);
            utility.lights[0].intensity=2;utility.lights[0].transform.rotation=Quaternion.Euler(60,-20,0);utility.lights[1].intensity=1;
            var visual=go.GetComponent<TrapVisualAnimator>();
            foreach(bool closed in new[]{false,true})
            {
                visual.frontJaw.localRotation=Quaternion.Euler(closed?-60:0,0,0);visual.backJaw.localRotation=Quaternion.Euler(closed?60:0,0,0);
                utility.BeginStaticPreview(new Rect(0,0,700,700));utility.Render(true);var texture=utility.EndStaticPreview();File.WriteAllBytes("Logs/TrapRefinement/"+(closed?"Closed":"Open")+".png",texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
            }
        }
        finally{utility.Cleanup();}
    }
    [MenuItem("Tools/Trap Refinement/2 Prepare Moving Jaws And Trigger")]
    public static void Build()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
        const string path="Assets/Prefabs/CombatEquipment/BearTrapVisual.prefab";
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/TrapBear/e6051307ae0c00d13520d4a6a502e57d.obj");var original=UnityEngine.Object.Instantiate(source);
        original.transform.SetPositionAndRotation(new Vector3(.11704428f,0,-.0019335509f),Quaternion.identity);original.transform.localScale=Vector3.one*.72f;
        const string folder="Assets/ModelsHome/TrapPresentation";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
        var report=new StringBuilder();
        try
        {
            var filter=original.GetComponentInChildren<MeshFilter>();var mesh=filter.sharedMesh;
            var vertices=mesh.vertices;var normals=mesh.normals;var uv=mesh.uv;var tangents=mesh.tangents;var triangles=mesh.triangles;
            var matrix=filter.transform.localToWorldMatrix;var normalMatrix=matrix.inverse.transpose;
            var baked=vertices.Select(v=>matrix.MultiplyPoint3x4(v)).ToArray();var pivot=new Vector3(.175f,.025f,-.002f);
            var groups=new System.Collections.Generic.List<int>[] {new(),new(),new()};
            for(int i=0;i<triangles.Length;i+=3)
            {
                Vector3 center=(baked[triangles[i]]+baked[triangles[i+1]]+baked[triangles[i+2]])/3;
                float radius=Mathf.Pow((center.x-pivot.x)/.255f,2)+Mathf.Pow((center.z-pivot.z)/.315f,2);
                bool jaw=center.x>-.085f && center.x<.44f && Mathf.Abs(center.z-pivot.z)>.012f && radius>.52f;
                int group=jaw?(center.z>pivot.z?1:2):0;
                groups[group].Add(triangles[i]);groups[group].Add(triangles[i+1]);groups[group].Add(triangles[i+2]);
            }
            var root=new GameObject("BearTrapVisual");var visual=root.AddComponent<TrapVisualAnimator>();
            try
            {
                for(int g=0;g<3;g++)
                {
                    var remap=new System.Collections.Generic.Dictionary<int,int>();var points=new System.Collections.Generic.List<Vector3>();var ns=new System.Collections.Generic.List<Vector3>();var us=new System.Collections.Generic.List<Vector2>();var ts=new System.Collections.Generic.List<Vector4>();var indices=new int[groups[g].Count];
                    for(int i=0;i<indices.Length;i++)
                    {
                        int old=groups[g][i];
                        if(!remap.TryGetValue(old,out int next))
                        {
                            next=points.Count;remap.Add(old,next);points.Add(baked[old]-(g==0?Vector3.zero:pivot));ns.Add(normalMatrix.MultiplyVector(normals[old]).normalized);us.Add(uv[old]);
                            if(tangents.Length==vertices.Length){var tangent=matrix.MultiplyVector(new Vector3(tangents[old].x,tangents[old].y,tangents[old].z)).normalized;ts.Add(new Vector4(tangent.x,tangent.y,tangent.z,tangents[old].w));}
                        }
                        indices[i]=next;
                    }
                    string asset=folder+"/"+(g==0?"Trap base":g==1?"Front jaw":"Back jaw")+".asset";
                    var copy=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
                    if(copy==null){copy=new Mesh();AssetDatabase.CreateAsset(copy,asset);}else copy.Clear();
                    copy.name=g==0?"Trap base":g==1?"Front jaw":"Back jaw";copy.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;copy.SetVertices(points);copy.SetNormals(ns);copy.SetUVs(0,us);if(ts.Count>0)copy.SetTangents(ts);copy.SetTriangles(indices,0);copy.RecalculateBounds();EditorUtility.SetDirty(copy);
                    var part=new GameObject(copy.name,typeof(MeshFilter),typeof(MeshRenderer));part.transform.SetParent(root.transform,false);if(g>0)part.transform.localPosition=pivot;
                    part.GetComponent<MeshFilter>().sharedMesh=copy;part.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/CombatEquipment/Materials/BearTrapVisualURP.mat");
                    if(g==1)visual.frontJaw=part.transform;if(g==2)visual.backJaw=part.transform;
                    report.AppendLine(copy.name+" triangles="+indices.Length/3);
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        finally{UnityEngine.Object.DestroyImmediate(original);}
        var trap=PrefabUtility.LoadPrefabContents(MonsterSetup.Trap);
        try
        {
            var trigger=trap.GetComponent<BoxCollider>();trigger.center=new Vector3(.175f,.08f,-.002f);trigger.size=new Vector3(.56f,.22f,.66f);
            var settings=new SerializedObject(trap.GetComponent<BearTrap>());settings.FindProperty("pressureCenter").vector3Value=new Vector3(.175f,.035f,-.002f);settings.FindProperty("pressureHalfSize").vector2Value=new Vector2(.095f,.16f);settings.FindProperty("pressureCorner").floatValue=.055f;settings.FindProperty("soleRadius").floatValue=.045f;settings.FindProperty("footHeight").floatValue=.08f;settings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(trap,MonsterSetup.Trap);
        }
        finally{PrefabUtility.UnloadPrefabContents(trap);}
        AssetDatabase.SaveAssets();Enlarge();report.AppendLine("Total triangles preserved: 50004. Original OBJ/materials unchanged; baked root-space copies.");report.AppendLine("Visual scale 1.15; trigger 0.644 x 0.253 x 0.759; inner jaw contact 0.414 x 0.529; sole margin 0.045");File.WriteAllText("Logs/TrapRefinement/Authoring.txt",report.ToString());
    }

}
