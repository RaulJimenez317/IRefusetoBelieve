using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class SurvivorFaceRepairChecks
{
    const string Pending="SurvivorFaceRepairChecks.Pending";
    static readonly StringBuilder report=new();static readonly Stack<IEnumerator> stack=new();static int errors;
    static readonly string[] profiles={"Duelista","YoungBoy","police"};
    static SurvivorFaceRepairChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin;}if(s==PlayModeStateChange.ExitingPlayMode)Cleanup();};}
    [MenuItem("Tools/Face Repair/9 Run Integrated Face Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve scene edits first");
        report.Clear();report.AppendLine("Edit Mode invariants plus actual MansionEscapeScene Play Mode; rendered portraits are not a manual match.");
        foreach(var profile in profiles)
        {
            var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(profile));var original=set.model.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;var face=set.faceMesh;
            Check(face!=null&&set.faceMaterial!=null,profile+" owns integrated independent mesh/material references");
            Check(original!=face&&original.vertices.SequenceEqual(face.vertices)&&original.triangles.SequenceEqual(face.triangles),profile+" original geometry and topology retained exactly");
            Check(original.normals.SequenceEqual(face.normals)&&original.tangents.SequenceEqual(face.tangents)&&original.uv.SequenceEqual(face.uv),profile+" original normals, tangents and UV0 unchanged");
            Check(original.boneWeights.SequenceEqual(face.boneWeights)&&original.bindposes.SequenceEqual(face.bindposes)&&original.blendShapeCount==face.blendShapeCount,profile+" original skinning and blend shapes retained exactly");
            var coordinates=new List<Vector4>();face.GetUVs(2,coordinates);Check(coordinates.Count==face.vertexCount&&coordinates.All(p=>float.IsFinite(p.x)&&float.IsFinite(p.y)&&float.IsFinite(p.z)&&p.w==1),profile+" finite static facial correspondence, no vertex deformation");
            var lookup=(Texture2D)set.faceMaterial.GetTexture("_EyeMapping");Check(lookup!=null&&lookup.format==TextureFormat.RGBAFloat&&lookup.filterMode==FilterMode.Point&&lookup.mipmapCount==1,profile+" numerical UV atlas retains precise coordinates without colour filtering");
            Check(set.faceMaterial.mainTexture==set.bodyMaterial.mainTexture&&set.faceMaterial.GetColor("_BaseColor")==set.bodyMaterial.GetColor("_BaseColor"),profile+" original albedo and tint preserved");
            Check(set.faceMaterial.shader.isSupported&&!ShaderUtil.ShaderHasError(set.faceMaterial.shader),profile+" URP face shader compiles on current GPU");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(LocalSeriesSetup.SurvivorPath(profile));var renderer=prefab.GetComponentInChildren<SkinnedMeshRenderer>();Check(renderer.sharedMesh==face&&renderer.sharedMaterial==set.faceMaterial,profile+" reusable gameplay prefab serializes corrected face");
        }
        SessionState.SetString(Pending+".Report",report.ToString());EditorSceneManager.OpenScene("Assets/Scenes/MansionEscapeScene.unity");SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    static void Check(bool ok,string label){report.AppendLine((ok?"PASS ":"FAIL ")+label);Directory.CreateDirectory("Logs/FaceRepair");File.WriteAllText("Logs/FaceRepair/Checks.txt",report.ToString());if(!ok)throw new InvalidOperationException(label);}
    static IEnumerator Wait(float seconds){double until=Time.timeAsDouble+seconds;while(Time.timeAsDouble<until)yield return null;}
    static void Begin(){report.Clear();report.Append(SessionState.GetString(Pending+".Report",""));errors=0;Application.logMessageReceived+=Log;stack.Clear();stack.Push(Suite());EditorApplication.update+=Tick;EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();}
    static void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors++;}
    static IEnumerator Suite()
    {
        var session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();Check(session.Advance()&&session.Advance()&&session.Advance(),"actual mansion series prepares a playable round");yield return Wait(3.5f);
        var player=session.Combat.gameObject;player.GetComponent<SurvivorInput>().enabled=false;
        var capsule=player.GetComponent<CapsuleCollider>();float height=capsule.height,radius=capsule.radius;var body=player.GetComponent<Rigidbody>();
        foreach(var profile in profiles)
        {
            SurvivorCharacterSetup.ApplyVisual(player,profile);yield return Wait(.3f);
            var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(profile));var driver=player.GetComponent<SurvivorAnimationDriver>();var animator=driver.VisualAnimator;var renderer=animator.GetComponentInChildren<SkinnedMeshRenderer>();
            Check(renderer.sharedMesh==set.faceMesh&&renderer.sharedMaterial==set.faceMaterial,profile+" actual round actor binds the corresponding repair");
            Check(animator.avatar.isValid&&animator.avatar.isHuman&&!animator.applyRootMotion&&animator.runtimeAnimatorController==set.locomotion,profile+" original avatar/controller and physical locomotion retained");
            Check(!body.isKinematic&&capsule.height==height&&capsule.radius==radius,profile+" body and collider unaffected by facial presentation");
            var fixedBake=new Mesh();var sourceBake=new Mesh();var corrected=renderer.sharedMesh;
            try
            {
                renderer.BakeMesh(fixedBake,true);renderer.sharedMesh=set.model.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;renderer.BakeMesh(sourceBake,true);renderer.sharedMesh=corrected;
                var a=fixedBake.vertices;var b=sourceBake.vertices;Check(a.Length==b.Length&&a.Zip(b,(x,y)=>(x-y).sqrMagnitude<1e-10f).All(s=>s),profile+" actual animated skinned vertices match original under the same pose");
            }
            finally{renderer.sharedMesh=corrected;UnityEngine.Object.Destroy(fixedBake);UnityEngine.Object.Destroy(sourceBake);}
            float before=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;yield return Wait(.2f);Check(animator.GetCurrentAnimatorStateInfo(0).normalizedTime>before,profile+" locomotion clip keeps advancing after face binding");
        }
        Check(errors==0,"no runtime errors while applying three faces in MansionEscapeScene");
    }
    static void Tick(){try{if(stack.Count==0){Finish();return;}var it=stack.Peek();if(!it.MoveNext())stack.Pop();else if(it.Current is IEnumerator nested)stack.Push(nested);}catch(Exception ex){report.AppendLine("EXCEPTION "+ex);Finish();}}
    static void Finish(){File.WriteAllText("Logs/FaceRepair/Checks.txt",report.ToString());Debug.Log(report);Cleanup();EditorApplication.isPlaying=false;}
    static void Cleanup(){EditorApplication.update-=Tick;Application.logMessageReceived-=Log;stack.Clear();}
}
