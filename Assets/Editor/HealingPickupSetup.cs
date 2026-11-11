using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class HealingPickupSetup
{
    const string Folder="Assets/ModelsHome/Escape/Healing";
    [MenuItem("Tools/Healing/1 Prepare Imported Medical Supply")]
    public static void Create()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first");
        const string definitionPath="Assets/Resources/HealingPickup.asset";
        if(AssetDatabase.LoadAssetAtPath<HealingPickupDefinition>(definitionPath)!=null)
            throw new InvalidOperationException("Medical definition already exists; preserve the reviewed resource");
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Directory.GetFiles("Assets/Characters/CuracionItem","*.obj").Single());
        var albedo=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Characters/CuracionItem/texture_pbr_20250901.png");
        if(model==null||albedo==null)throw new InvalidOperationException("Imported medical mesh/albedo missing");
        Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
        var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Medical supply URP"};
        material.SetTexture("_BaseMap",albedo);material.SetFloat("_Smoothness",.2f);material.SetFloat("_Metallic",.05f);
        AssetDatabase.CreateAsset(material,Folder+"/MedicalSupply.mat");
        var root=new GameObject("Medical supply visual");
        try
        {
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(model);instance.transform.SetParent(root.transform,false);
            foreach(var renderer in root.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>material).ToArray();
            Bounds Bounds(){var list=root.GetComponentsInChildren<Renderer>();var b=list[0].bounds;foreach(var r in list.Skip(1))b.Encapsulate(r.bounds);return b;}
            var original=Bounds();float scale=Mathf.Min(.28f/Mathf.Max(original.size.x,original.size.z),.16f/original.size.y);
            instance.transform.localScale*=scale;var sized=Bounds();instance.transform.position+=new Vector3(-sized.center.x,.015f-sized.min.y,-sized.center.z);
            var bounds=Bounds();var prefab=PrefabUtility.SaveAsPrefabAsset(root,Folder+"/MedicalSupply.prefab");
            var icon=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/UI/Icons/IconoCuracion.png") ?? RenderIcon(root,bounds);
            var definition=ScriptableObject.CreateInstance<HealingPickupDefinition>();definition.visual=prefab;
            definition.icon=icon;definition.localBounds=bounds;
            definition.useSound=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Music/Curacion.mp3");
            AssetDatabase.CreateAsset(definition,definitionPath);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs/Healing");File.WriteAllText("Logs/Healing/Resource.txt","Original dimensions="+original.size+"; uniformScale="+scale+"; final bounds="+bounds+"; source="+AssetDatabase.GetAssetPath(model)+"; audio="+(definition.useSound!=null));
            Debug.Log("Medical pickup prepared independently; original model/importers and scenes unchanged");
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }
    [MenuItem("Tools/Healing/3 Rebuild Medical Icon Alpha")]
    public static void RebuildIcon()
    {
        var definition=AssetDatabase.LoadAssetAtPath<HealingPickupDefinition>("Assets/Resources/HealingPickup.asset");
        if(definition==null)throw new InvalidOperationException("Prepare the medical resource first");
        RenderIcon(definition.visual,definition.localBounds);
    }
    static Sprite RenderIcon(GameObject root,Bounds bounds)
    {
        bool async=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
        var preview=new PreviewRenderUtility();Texture2D image=null,mask=null,rgba=null;
        var silhouette=new Material(Shader.Find("Universal Render Pipeline/Unlit"));silhouette.SetColor("_BaseColor",Color.white);
        try
        {
            var clone=UnityEngine.Object.Instantiate(root);preview.AddSingleGO(clone);preview.camera.clearFlags=CameraClearFlags.SolidColor;preview.camera.backgroundColor=Color.black;
            var offset=new Vector3(.8f,.55f,.9f).normalized*.6f;
            preview.camera.transform.SetPositionAndRotation(bounds.center+offset,Quaternion.LookRotation(-offset));
            preview.camera.orthographic=true;preview.camera.orthographicSize=.19f;preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=3;
            preview.lights[0].intensity=1.3f;preview.lights[0].transform.rotation=Quaternion.Euler(35,200,0);preview.lights[1].intensity=.8f;
            preview.BeginStaticPreview(new Rect(0,0,256,256));preview.Render(true);image=preview.EndStaticPreview();
            // Unity's static preview is RGB24. Render a separate geometry coverage pass for genuine alpha.
            foreach(var renderer in clone.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>silhouette).ToArray();
            preview.BeginStaticPreview(new Rect(0,0,256,256));preview.Render(true);mask=preview.EndStaticPreview();
            if(!mask.GetPixels().Any(c=>c.r>.5f))
            {
                UnityEngine.Object.DestroyImmediate(mask);
                preview.BeginStaticPreview(new Rect(0,0,256,256));preview.Render(true);mask=preview.EndStaticPreview();
            }
            var colors=image.GetPixels();var coverage=mask.GetPixels();
            for(int i=0;i<colors.Length;i++){float a=coverage[i].r;var c=colors[i];colors[i]=a>.001f?new Color(c.r/a,c.g/a,c.b/a,a):Color.clear;}
            rgba=new Texture2D(256,256,TextureFormat.RGBA32,false);rgba.SetPixels(colors);rgba.Apply();File.WriteAllBytes(Folder+"/MedicalSupplyIcon.png",rgba.EncodeToPNG());
        }
        finally
        {
            if(image!=null)UnityEngine.Object.DestroyImmediate(image);if(mask!=null)UnityEngine.Object.DestroyImmediate(mask);if(rgba!=null)UnityEngine.Object.DestroyImmediate(rgba);
            preview.Cleanup();UnityEngine.Object.DestroyImmediate(silhouette);ShaderUtil.allowAsyncCompilation=async;
        }
        AssetDatabase.ImportAsset(Folder+"/MedicalSupplyIcon.png",ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+"/MedicalSupplyIcon.png");importer.textureType=TextureImporterType.Sprite;
        importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"/MedicalSupplyIcon.png");
    }

}
