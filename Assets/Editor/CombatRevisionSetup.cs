using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>Opt-in equipment authoring. Existing rigs, imported models and scene layout are untouched.</summary>
public static class CombatRevisionSetup
{
    private const string Root="Assets/Prefabs/CombatEquipment";
    public static readonly string[] Models={
        "Assets/Characters/KitchenRustyKnife/SM_KitchenRustyKnife.obj",
        "Assets/Characters/Pistol/f74621dba88f95c07cdc06b31fc817b0.obj",
        "Assets/Characters/MonsterWeapon/a82e83bf257ee031c063941f825e3b10.obj",
        "Assets/Characters/Portal/c185909d03f7520d9222319906f97ffe.obj",
        "Assets/Characters/TrapBear/e6051307ae0c00d13520d4a6a502e57d.obj"};
    private static readonly string[] Names={"Dagger","Pistol","Machete","Portal","BearTrapVisual"};
    [MenuItem("Tools/Combat Revision/1 Audit Imported Equipment")]
    public static void Audit()
    {
        var log=new StringBuilder();Directory.CreateDirectory("Logs/CombatRevisionViews");
        for(int i=0;i<Models.Length;i++)
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Models[i]);
            if(model==null)throw new InvalidOperationException("Missing model: "+Models[i]);
            var go=UnityEngine.Object.Instantiate(model);go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            try
            {
                var renderers=go.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                log.AppendLine(Names[i]+" bounds="+bounds+" meshes="+go.GetComponentsInChildren<MeshFilter>().Length);
                var preview=new PreviewRenderUtility();
                try
                {
                    var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.color=new Color(.5f,.4f,.3f);
                    foreach(var r in renderers)r.sharedMaterials=r.sharedMaterials.Select(_=>mat).ToArray();
                    preview.AddSingleGO(go);preview.camera.transform.position=bounds.center+new Vector3(1,.6f,-1).normalized*bounds.size.magnitude*2.5f;
                    preview.camera.transform.LookAt(bounds.center);preview.camera.nearClipPlane=.001f;preview.camera.farClipPlane=1000;
                    preview.camera.backgroundColor=new Color(.08f,.08f,.1f);preview.camera.clearFlags=CameraClearFlags.SolidColor;
                    preview.lights[0].intensity=1.5f;preview.lights[0].transform.rotation=Quaternion.Euler(45,-30,0);
                    preview.BeginStaticPreview(new Rect(0,0,600,600));preview.Render(true);var image=preview.EndStaticPreview();
                    File.WriteAllBytes("Logs/CombatRevisionViews/Raw-"+Names[i]+"-"+DateTime.Now.ToString("HHmmss")+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(mat);
                }
                finally{preview.Cleanup();}
            }
            finally{if(go!=null)UnityEngine.Object.DestroyImmediate(go);}
        }
        foreach(string file in new[]{"Monster_Attack","Monster_HitReaction"})log.AppendLine(file+" length="+MonsterSetup.Clip(file).length);
        foreach(string path in AssetDatabase.FindAssets("t:SurvivorAnimationSet").Select(AssetDatabase.GUIDToAssetPath))
        {var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(path);log.AppendLine(path+" special="+set.special?.name+" duration="+set.special?.length);}
        File.WriteAllText("Logs/CombatRevisionAudit.txt",log.ToString());Debug.Log("COMBAT REVISION AUDIT DONE");
    }
    [MenuItem("Tools/Combat Revision/2 Create Equipment Visuals")]
    public static void Build()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
        Directory.CreateDirectory(Root);Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory("Assets/Resources");AssetDatabase.Refresh();
        var library=AssetDatabase.LoadAssetAtPath<CombatEquipmentLibrary>("Assets/Resources/CombatEquipment.asset");
        if(library==null){library=ScriptableObject.CreateInstance<CombatEquipmentLibrary>();AssetDatabase.CreateAsset(library,"Assets/Resources/CombatEquipment.asset");}
        var prefabs=new GameObject[5];var report=new StringBuilder();
        for(int i=0;i<5;i++)
        {
            string existingPath=Root+"/"+Names[i]+".prefab";
            if(File.Exists(existingPath)){prefabs[i]=AssetDatabase.LoadAssetAtPath<GameObject>(existingPath);report.AppendLine("Preserved existing calibrated prefab: "+existingPath);continue;}
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Models[i]);
            string materialPath=Root+"/Materials/"+Names[i]+"URP.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null)
            {
                material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                string texturePath=Path.GetDirectoryName(Models[i]).Replace('\\','/')+(i==0?"/T_KitchenRustyKnife.tga":"/texture_pbr_20250901.png");
                material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
                material.SetFloat("_Metallic",i==3?.15f:.65f);material.SetFloat("_Smoothness",.28f);
                if(i==3){material.EnableKeyword("_EMISSION");material.SetTexture("_EmissionMap",material.GetTexture("_BaseMap"));material.SetColor("_EmissionColor",Color.white*.6f);}
                AssetDatabase.CreateAsset(material,materialPath);
            }
            var root=new GameObject(Names[i]);var model=UnityEngine.Object.Instantiate(source,root.transform);model.name="Imported visual";
            try
            {
                foreach(var c in model.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
                foreach(var r in model.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>material).ToArray();
                // OBJ axes and grips were inspected individually; dimensions are in metres.
                float scale=i==0?1.1f:i==1?.34f:i==2?.75f:i==3?1.5f:.72f;
                Quaternion rotation=i==0?Quaternion.Euler(0,0,90):i==1?Quaternion.identity:i==2?Quaternion.Euler(0,0,-90):Quaternion.identity;
                Vector3 grip=i==0?new Vector3(.09f,0,0):i==1?new Vector3(-.28f,.12f,0):i==2?new Vector3(0,1.03f,0):Vector3.zero;
                if(i>=3){var bounds=model.GetComponentsInChildren<Renderer>()[0].bounds;grip=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);}
                model.transform.localScale=Vector3.one*scale;model.transform.localRotation=rotation;model.transform.localPosition=-(rotation*(grip*scale));
                if(i<3){root.transform.localRotation=Quaternion.Euler(0,90,0);root.transform.localPosition=new Vector3(.06f,0,0);}
                if(i==1){var muzzle=new GameObject("Muzzle").transform;muzzle.SetParent(root.transform,false);muzzle.localPosition=(new Vector3(.64f,.43f,0)-grip)*scale;}
                prefabs[i]=PrefabUtility.SaveAsPrefabAsset(root,Root+"/"+Names[i]+".prefab");
                report.AppendLine(Names[i]+" source="+Models[i]+" scale="+scale+" decorative colliders=0");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        library.dagger=prefabs[0];library.pistol=prefabs[1];library.machete=prefabs[2];library.portal=prefabs[3];library.trap=prefabs[4];
        EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();File.WriteAllText("Logs/CombatEquipmentAuthoring.txt",report.ToString());Debug.Log("COMBAT EQUIPMENT CREATED");
    }

    public static void Capture(GameObject actor,string label)
    {
        if(!GameplayVerificationMedia.SaveScreenshots)return;
        Directory.CreateDirectory("Logs/CombatRevisionViews");
        var cameraObject=new GameObject("Temporary combat capture");var camera=cameraObject.AddComponent<Camera>();
        var lamp=new GameObject("Temporary combat key light");var light=lamp.AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;
        light.transform.rotation=Quaternion.Euler(40,-35,0);
        var texture=new RenderTexture(1200,900,24);var previous=RenderTexture.active;
        var transforms=actor.GetComponentsInChildren<Transform>(true);var layers=transforms.Select(t=>t.gameObject.layer).ToArray();
        foreach(var t in transforms)t.gameObject.layer=31;camera.cullingMask=1<<31;light.cullingMask=1<<31;
        try
        {
            camera.targetTexture=texture;camera.fieldOfView=37;camera.nearClipPlane=.03f;camera.farClipPlane=30;
            camera.backgroundColor=new Color(.08f,.09f,.12f);camera.clearFlags=CameraClearFlags.SolidColor;
            Vector3 center=actor.transform.position+Vector3.up*.1f;
            camera.transform.position=center+new Vector3(3,1.1f,4.5f);camera.transform.LookAt(center);
            camera.Render();RenderTexture.active=texture;
            var image=new Texture2D(1200,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1200,900),0,0);image.Apply();
            File.WriteAllBytes("Logs/CombatRevisionViews/"+label+"-"+DateTime.Now.ToString("HHmmss")+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
        }
        finally{for(int i=0;i<transforms.Length;i++)if(transforms[i]!=null)transforms[i].gameObject.layer=layers[i];RenderTexture.active=previous;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(cameraObject);UnityEngine.Object.DestroyImmediate(lamp);}
    }

    private static Transform Finger(Animator animator,HumanBodyBones bone,string name)
    {
        var mapped=animator.GetBoneTransform(bone);
        return mapped!=null?mapped:animator.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.EndsWith(name,StringComparison.Ordinal)) ?? animator.GetBoneTransform(HumanBodyBones.RightHand);
    }
    [MenuItem("Tools/Combat Revision/3 Calibrate Hand Grips")]
    public static void Calibrate()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
        var report=new StringBuilder();
        foreach(string character in new[]{"police","Monster","Duelista"})
        {
            bool police=character=="police",duelist=character=="Duelista";
            string path=duelist?"Assets/Prefabs/Characters/Survivor.prefab":police?"Assets/Prefabs/Characters/PoliceSurvivor.prefab":MonsterSetup.Prefab;
            var actor=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var animator=actor.GetComponentInChildren<Animator>();animator.runtimeAnimatorController=null;animator.applyRootMotion=false;
            var graph=UnityEngine.Playables.PlayableGraph.Create("Temporary grip calibration");graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
            try
            {
                var clip=character!="Monster"?AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(character)).special:MonsterSetup.Clip("Monster_Attack");
                var playable=UnityEngine.Animations.AnimationClipPlayable.Create(graph,clip);
                UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"Pose",animator).SetSourcePlayable(playable);graph.Play();playable.SetTime(police?.4f:duelist?.3f:0);graph.Evaluate(0);
                var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
                string prefabPath=Root+(duelist?"/Dagger.prefab":police?"/Pistol.prefab":"/Machete.prefab");
                var prop=PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    if(police)prop.transform.localRotation=Quaternion.Inverse(hand.rotation)*Quaternion.LookRotation(animator.transform.forward,Vector3.up)*Quaternion.Euler(0,-90,0);
                    else
                    {
                        Vector3 thumbSide=hand.InverseTransformDirection(Finger(animator,HumanBodyBones.RightIndexProximal,"RightHandIndex1").position-Finger(animator,HumanBodyBones.RightLittleProximal,"RightHandPinky1").position).normalized;
                        prop.transform.localRotation=Quaternion.FromToRotation(duelist?Vector3.down:Vector3.left,thumbSide.sqrMagnitude>.001f?thumbSide:Vector3.up);
                    }
                    var middle=Finger(animator,HumanBodyBones.RightMiddleProximal,"RightHandMiddle1");
                    prop.transform.localPosition=middle==hand?Vector3.up*.03f:hand.InverseTransformPoint(Vector3.Lerp(hand.position,middle.position,.65f));
                    PrefabUtility.SaveAsPrefabAsset(prop,prefabPath);
                    report.AppendLine(prefabPath+" grip="+prop.transform.localPosition+" rotation="+prop.transform.localEulerAngles+" handScale="+hand.lossyScale);
                }
                finally{PrefabUtility.UnloadPrefabContents(prop);}
                var equipped=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath),hand,false);
                var handScale=hand.lossyScale;equipped.transform.localScale=new Vector3(1/Mathf.Abs(handScale.x),1/Mathf.Abs(handScale.y),1/Mathf.Abs(handScale.z));
                if(duelist)Capture(actor,"Duelista-Grip");
                else if(police)Capture(actor,"Police-Calibrated");
                else foreach(float t in new[]{.2f,.35f,.5f,.6f}){playable.SetTime(clip.length*t);graph.Evaluate(0);Capture(actor,"Monster-Swing-"+t.ToString("F2",System.Globalization.CultureInfo.InvariantCulture));report.AppendLine("attack t="+t+" handRelative="+actor.transform.InverseTransformPoint(hand.position));}
            }
            finally{graph.Destroy();UnityEngine.Object.DestroyImmediate(actor);}
        }
        AssetDatabase.SaveAssets();File.WriteAllText("Logs/CombatGripCalibration.txt",report.ToString());
    }

    [MenuItem("Tools/Combat Revision/4 Apply Approved Melee Timing")]
    public static void ApplyMeleeTiming()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
        var prefab=PrefabUtility.LoadPrefabContents(MonsterSetup.Prefab);
        try
        {
            var attack=new SerializedObject(prefab.GetComponent<MonsterAttack>());
            attack.FindProperty("contactNormalizedTime").floatValue=.35f;
            attack.FindProperty("movementRecovery").floatValue=1f;attack.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefab,MonsterSetup.Prefab);
        }
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        File.WriteAllText("Logs/CombatMeleeTiming.txt","Existing Monster prefab: contactNormalizedTime=0.35; movementRecovery=1. All transform/collision/movement values preserved.");
    }

}
