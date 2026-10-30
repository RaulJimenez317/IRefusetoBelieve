using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class MansionSceneBuilder
{
    private const string Retained = "Assets/ModelsHome/Retained";
    private const string Plants = "Assets/Vegetation/ZNS3D/FREE_VEGETATION_PACK/PREFABS/";
    private static bool RetainSource(string p) => p.StartsWith("Assets/Vegetation/") || p.StartsWith("Assets/Maps/") && !p.StartsWith("Assets/Maps/Glass/");
    private static string RetainedPath(string p) => Retained + "/" + p.Substring("Assets/".Length);

    [MenuItem("Tools/I Refuse to Believe/Clear Decorated Greenhouse Access")]
    public static void ClearDecoratedGreenhouseAccess()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
        var room=GameObject.Find("House decoration - room compositions").transform.Find("Greenhouse - greenhouse");
        var crate=room.Find("Supply crate");if(crate==null)throw new InvalidOperationException("Crate absent.");
        PreserveOpenScene();Vector3 old=crate.position;
        foreach(Transform child in room)
            if(old.z<15 && (child==crate||Vector3.Distance(child.position,old+Vector3.up*.81f)<.1f))
            {child.position+=Vector3.forward*2;PrefabUtility.RecordPrefabInstancePropertyModifications(child);}
        foreach(Transform ornament in GameObject.Find("Cult and courtyard dressing").transform)
        {
            if(ornament.name!="Sect relief"||ornament.localScale.x<.5f)continue;
            Vector3 c=ornament.position-new Vector3(2.7f,2.4f,4.6f);
            float half=c.y>1?6:Mathf.Abs(c.x)<1&&Mathf.Abs(c.z)<1?8:Mathf.Approximately(c.x,-16)&&c.z>=0||Mathf.Approximately(c.x,16)&&Mathf.Abs(c.z)<1?6:5;
            ornament.position=c+new Vector3(0,3.18f,half-.22f);ornament.localScale=Vector3.one*.4f;PrefabUtility.RecordPrefabInstancePropertyModifications(ornament);
        }
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }

    [MenuItem("Tools/I Refuse to Believe/Finish Cult And Courtyard")]
    public static void FinishCultAndCourtyard()
    {
        if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!=ScenePath||GameObject.Find("Cult and courtyard dressing")!=null)
            throw new InvalidOperationException("Open MansionScene in Edit Mode; dressing must not already exist.");
        PreserveOpenScene(); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        var report=new StringBuilder();
        var selected=new[]{Plants+"Oak_Tree.prefab",Plants+"Shrub.prefab", "Assets/Maps/Abandoned_Asylum/Prefabs/Chandelier.prefab"};
        // Include older structural dependencies of this scene, not only the newly selected props.
        var sources=AssetDatabase.GetDependencies(selected.Concat(new[]{ScenePath}).ToArray(),true).Where(RetainSource).Distinct().ToArray();
        var guids=new Dictionary<string,string>();
        foreach(string source in sources)
        {
            string dest=RetainedPath(source);Directory.CreateDirectory(System.IO.Path.GetDirectoryName(dest));
            AssetDatabase.Refresh();
            if(!File.Exists(dest)&&!AssetDatabase.CopyAsset(source,dest))throw new IOException("Could not retain "+source);
            guids[AssetDatabase.AssetPathToGUID(source)]=AssetDatabase.AssetPathToGUID(dest);
            report.AppendLine(source+" -> "+dest);
        }
        // Remap only copies. Source assets, import settings and textures remain intact.
        foreach(string source in sources)
        {
            string dest=RetainedPath(source);
            foreach(string file in new[]{dest,dest+".meta"})
            {
                if(!File.Exists(file))continue;
                string ext=System.IO.Path.GetExtension(file).ToLowerInvariant();
                if(!new[]{".prefab",".mat",".asset",".meta",".shadergraph",".shadersubgraph"}.Contains(ext))continue;
                string data=File.ReadAllText(file);foreach(var pair in guids)data=data.Replace("guid: "+pair.Key,"guid: "+pair.Value);
                File.WriteAllText(file,data);
            }
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        string sceneText=File.ReadAllText(ScenePath);foreach(var pair in guids)sceneText=sceneText.Replace("guid: "+pair.Key,"guid: "+pair.Value);
        File.WriteAllText(ScenePath,sceneText);AssetDatabase.ImportAsset(ScenePath,ImportAssetOptions.ForceSynchronousImport);
        var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        var root=new GameObject("Cult and courtyard dressing").transform;
        DecorModels.Clear();
        foreach(string k in new[]{"Sect relief","Candelabrum","Meeting lectern","Potted plant","Vase"})DecorModels[k]=Load<GameObject>(DecorPath+"/"+k+".prefab");
        // Fictional household cult: empty throne motifs and devotional candle arrangements, no real religious iconography.
        foreach(var c in new[]{new Vector3(-16,0,-16),new Vector3(-16,0,0),new Vector3(-16,0,16),new Vector3(0,0,-16),Vector3.zero,new Vector3(0,0,16),new Vector3(16,0,-16),new Vector3(16,0,0),new Vector3(16,0,16),new Vector3(-15,5.6f,-15),new Vector3(0,5.6f,-15),new Vector3(15,5.6f,-15),new Vector3(-15,5.6f,15),new Vector3(0,5.6f,15),new Vector3(15,5.6f,15)})
            DecorPlace("Sect relief",c+new Vector3(2.7f,2.4f,4.6f),0,root,.55f);
        // Use the copied imported chandelier as ornament, with an existing compatible material.
        var iron=Load<Material>(HomePath+"/Dark iron.mat");
        foreach(var p in new[]{new Vector3(-16,2.7f,16),new Vector3(16,2.7f,0),new Vector3(-15,8.3f,-30.5f)})
            Place(RetainedPath(selected[2]),p,0,new Vector3(0,.7f,0),root,iron);
        var garden=Group("Courtyard - stylized planted edges",root);
        var leaf=GardenMaterial("Retained leaves",new Color(.26f,.38f,.20f));
        var leafSource=Load<GameObject>(RetainedPath(selected[0])).GetComponentsInChildren<Renderer>().FirstOrDefault(r=>r.name.ToLowerInvariant().Contains("leaf"));
        if(leafSource!=null&&leafSource.sharedMaterial!=null)
        {
            leaf.SetTexture("_BaseMap",leafSource.sharedMaterial.mainTexture);leaf.SetFloat("_AlphaClip",1);leaf.SetFloat("_Cutoff",.45f);leaf.SetFloat("_Cull",0);leaf.EnableKeyword("_ALPHATEST_ON");EditorUtility.SetDirty(leaf);
        }
        var trunk=GardenMaterial("Retained bark",new Color(.24f,.16f,.10f));
        var ground=GardenMaterial("Courtyard leaves",new Color(.48f,.46f,.33f));
        ground.SetTexture("_BaseMap",Load<Texture2D>("Assets/TexturasJPG/ScatteredLeaves008_2K-JPG_Color.jpg"));EditorUtility.SetDirty(ground);
        int trees=0;
        foreach(var p in new[]{new Vector3(27,0,-19),new Vector3(48,0,-18),new Vector3(27,0,19),new Vector3(48,0,18)})
        {
            var tree=Place(RetainedPath(selected[0]),p,trees++*73,new Vector3(0,6,0),garden,trunk);
            foreach(var r in tree.GetComponentsInChildren<Renderer>())
            {if(r.name.ToLowerInvariant().Contains("leaf")){r.sharedMaterial=leaf;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}}
            var col=tree.AddComponent<CapsuleCollider>();col.center=tree.transform.InverseTransformPoint(p+Vector3.up*1.5f);
            col.height=3/tree.transform.lossyScale.y;col.radius=.28f/Mathf.Max(tree.transform.lossyScale.x,tree.transform.lossyScale.z);
        }
        foreach(float z in new[]{-20f,20f})foreach(float x in new[]{31f,39f,44f})
        {
            Place(RetainedPath(selected[1]),new Vector3(x,0,z),x*11,new Vector3(0,.85f,0),garden,leaf);
            var patch=Primitive("Leaf-covered planting bed",PrimitiveType.Cube,new Vector3(x,.015f,z),new Vector3(3,.025f,2),ground,garden);patch.GetComponent<Collider>().enabled=false;
        }
        foreach(float z in new[]{-11f,11f})DecorPlace("Potted plant",new Vector3(47,0,z),0,garden,1.5f);
        Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        var remaining=AssetDatabase.GetDependencies(ScenePath,true).Where(RetainSource).ToArray();
        report.AppendLine("Remaining Maps (except Glass) / Vegetation dependencies in MansionScene: "+remaining.Length);
        foreach(string p in remaining)report.AppendLine("PENDING: "+p);
        report.AppendLine(ValidateCurrent());report.AppendLine("Four copied oak trees, six shrubs, leaf beds, two pots; paths and fountain retained. Other scenes/builders may still reference original folders. Runtime traversal and performance not yet validated.");
        File.WriteAllText(HomePath+"/RetainedResources.txt",report.ToString());Debug.Log("COURTYARD COMPLETE: "+report);
    }
}

