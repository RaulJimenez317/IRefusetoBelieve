using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class BloodImpactDemoSetup
{
    public const string Root="Assets/Art/BloodImpactDemo";
    public const string Scene="Assets/Scenes/BloodImpactDemoScene.unity";
    [MenuItem("Tools/Blood Impact Proposal/1 Build Isolated Demo")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve unsaved scene edits and exit Play Mode");
        if(File.Exists(Scene))throw new InvalidOperationException("Demo already exists; preserve it instead of rebuilding");
        Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Rendering");AssetDatabase.Refresh();
        string rendererPath=Root+"/Rendering/BloodPreviewRenderer.asset",pipelinePath=Root+"/Rendering/BloodPreviewPipeline.asset";
        if(!File.Exists(rendererPath))AssetDatabase.CopyAsset("Assets/Settings/PC_Renderer.asset",rendererPath);
        var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
        if(!renderer.rendererFeatures.OfType<DecalRendererFeature>().Any())
        {
            var feature=ScriptableObject.CreateInstance<DecalRendererFeature>();feature.name="Decals · preview only";AssetDatabase.AddObjectToAsset(feature,renderer);
            var settings=new SerializedObject(feature);settings.FindProperty("m_Settings.technique").enumValueIndex=1;settings.FindProperty("m_Settings.maxDrawDistance").floatValue=25;settings.ApplyModifiedPropertiesWithoutUndo();
            renderer.rendererFeatures.Add(feature);renderer.SetDirty();EditorUtility.SetDirty(renderer);
        }
        if(!File.Exists(pipelinePath))AssetDatabase.CopyAsset("Assets/Settings/PC_RPAsset.asset",pipelinePath);
        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);var rp=new SerializedObject(pipeline);var list=rp.FindProperty("m_RendererDataList");list.arraySize=1;list.GetArrayElementAtIndex(0).objectReferenceValue=renderer;rp.FindProperty("m_DefaultRendererIndex").intValue=0;rp.ApplyModifiedPropertiesWithoutUndo();
        var materials=new Material[3];string[] names={"Slash","Burst","Branches"};
        var source=AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Decal.mat");if(source==null)throw new InvalidOperationException("Native URP Decal material unavailable");
        for(int i=0;i<names.Length;i++)
        {
            string texturePath=Root+"/Textures/Blood"+names[i]+".png";var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);if(texture==null)throw new InvalidOperationException("Missing texture: "+texturePath);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.alphaIsTransparency=true;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.maxTextureSize=1024;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            var material=new Material(source){name="ProjectedBlood"+names[i]};material.SetTexture("Base_Map",texture);material.SetFloat("Normal_Blend",0);material.enableInstancing=true;
            AssetDatabase.CreateAsset(material,Root+"/Materials/ProjectedBlood"+names[i]+".mat");materials[i]=material;
        }
        AssetDatabase.SaveAssets();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));camera.tag="MainCamera";camera.transform.SetPositionAndRotation(new Vector3(3.4f,2.4f,-3.6f),Quaternion.LookRotation(new Vector3(-3.4f,-1.5f,4)));
        var cam=camera.GetComponent<Camera>();cam.fieldOfView=45;cam.nearClipPlane=.05f;cam.farClipPlane=60;cam.backgroundColor=new Color(.03f,.028f,.035f);cam.clearFlags=CameraClearFlags.SolidColor;
        var light=new GameObject("Soft inspection light",typeof(Light));light.GetComponent<Light>().type=LightType.Directional;light.GetComponent<Light>().intensity=1.8f;light.transform.rotation=Quaternion.Euler(48,-35,0);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.28f,.27f,.30f);RenderSettings.fog=false;
        Surface("Existing mansion stone floor",new Vector3(0,-.15f,0),new Vector3(9,.3f,8),"Assets/Scenes/Mansion/StoneWall.mat");
        Surface("Existing mansion wood surface",new Vector3(2,.006f,.4f),new Vector3(2,.015f,4),"Assets/Scenes/MansionPrototype/Floor_Planks025C.mat");
        Surface("Existing mansion stone wall",new Vector3(0,1.65f,1.65f),new Vector3(9,3.3f,.25f),"Assets/Scenes/Mansion/StoneWall.mat");
        var monster=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MonsterSetup.Prefab));monster.name="Monster · existing rig and attack";monster.transform.position=new Vector3(0,1.16f,-1.2f);monster.GetComponent<MonsterInput>().enabled=false;
        foreach(var hud in monster.GetComponents<MonoBehaviour>().Where(c=>c.GetType().Name.EndsWith("HUD")||c is MonsterCombatBinding))hud.enabled=false;
        var target=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Survivor.prefab"));target.name="Inactive Duelista template · fresh instance per replay";target.transform.position=new Vector3(0,1.06f,0);target.GetComponent<SurvivorInput>().enabled=false;
        target.GetComponentInChildren<Animator>().transform.parent.rotation=Quaternion.Euler(0,180,0);
        var exploration=target.GetComponent<LocalExploration>()??target.AddComponent<LocalExploration>();MonsterSetup.Set(exploration,"player",target.transform);
        foreach(var key in new[]{"key","door","exit"}){var holder=new GameObject("Inactive fixture "+key);holder.transform.SetParent(target.transform,false);holder.SetActive(false);MonsterSetup.Set(exploration,key,holder);}
        var combat=target.GetComponent<LocalCombat>()??target.AddComponent<LocalCombat>();MonsterSetup.Set(combat,"monster",monster.transform);MonsterSetup.Set(combat,"survivor",target.GetComponent<Rigidbody>());MonsterSetup.Set(combat,"movement",target.GetComponent<LocalPlayerMovement>());MonsterSetup.Set(combat,"exploration",exploration);MonsterSetup.Set(exploration,"combat",combat);MonsterSetup.Set(target.GetComponent<SurvivorAnimationDriver>(),"combat",combat);MonsterSetup.Set(target.GetComponent<LocalPlayerMovement>(),"movementCamera",cam);
        foreach(var hud in target.GetComponents<MonoBehaviour>().Where(c=>c.GetType().Name.EndsWith("HUD")||c is LocalMonsterInput))hud.enabled=false;
        target.SetActive(false);
        var demo=new GameObject("Blood impact visual proposal").AddComponent<BloodImpactDemo>();demo.demoPipeline=pipeline;demo.survivorTemplate=target;demo.monster=monster.GetComponent<MonsterAttack>();demo.variants=materials;demo.secondaryMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/VFX/CombatBloodURP.mat");demo.effects=new GameObject("Temporary demo effects").transform;
        BuildUI(demo);
        EditorSceneManager.SaveScene(scene,Scene);AssetDatabase.SaveAssets();
        Debug.Log("Isolated blood proposal saved. Press Play, then Space. Original pipeline/settings/scenes preserved.");
    }
    static void Surface(string name,Vector3 position,Vector3 scale,string materialPath){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.position=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(materialPath);}
    static void BuildUI(BloodImpactDemo demo)
    {
        var go=new GameObject("Demo controls",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var panel=new GameObject("Controls",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();panel.SetParent(go.transform,false);panel.anchorMin=new Vector2(0,0);panel.anchorMax=new Vector2(1,0);panel.pivot=new Vector2(.5f,0);panel.anchoredPosition=Vector2.zero;panel.sizeDelta=new Vector2(0,104);panel.GetComponent<Image>().color=new Color(.04f,.03f,.035f,.93f);
        var theme=AssetDatabase.FindAssets("t:RoundUITheme").Select(g=>AssetDatabase.LoadAssetAtPath<RoundUITheme>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault();
        TMP_Text Label(string text,Vector2 position,Vector2 size,int fontSize)
        {
            var node=new GameObject(text,typeof(RectTransform),typeof(TextMeshProUGUI));var rect=node.GetComponent<RectTransform>();rect.SetParent(panel,false);rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;var t=node.GetComponent<TextMeshProUGUI>();t.font=theme!=null?theme.body:TMP_Settings.defaultFontAsset;t.text=text;t.fontSize=fontSize;t.alignment=TextAlignmentOptions.Center;t.color=new Color(.85f,.8f,.7f);t.raycastTarget=false;return t;
        }
        demo.caption=Label("Propuesta aislada · texturas proyectadas",new Vector2(0,29),new Vector2(1200,30),19);
        UnityEngine.UI.Button Button(string label,float x)
        {
            var root=new GameObject(label+" button",typeof(RectTransform),typeof(Image),typeof(UnityEngine.UI.Button)).GetComponent<RectTransform>();root.SetParent(panel,false);root.anchorMin=root.anchorMax=new Vector2(.5f,.5f);root.anchoredPosition=new Vector2(x,-22);root.sizeDelta=new Vector2(185,36);
            var image=root.GetComponent<Image>();image.color=new Color(.22f,.07f,.08f,.85f);var button=root.GetComponent<UnityEngine.UI.Button>();button.targetGraphic=image;
            var text=Label(label,Vector2.zero,new Vector2(185,36),17);text.rectTransform.SetParent(root,false);text.rectTransform.anchoredPosition=Vector2.zero;
            return button;
        }
        demo.impactButton=Button("ESPACIO · Impacto",-410);demo.missButton=Button("F · Fallo",-205);demo.variantButtons=new UnityEngine.UI.Button[3];for(int i=0;i<3;i++)demo.variantButtons[i]=Button("Variante "+(i+1),65+i*190);
        new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
    }
}
