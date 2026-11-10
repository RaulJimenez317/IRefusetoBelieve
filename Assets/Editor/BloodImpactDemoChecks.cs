using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class BloodImpactDemoChecks
{
    const string Pending="BloodImpactDemoChecks.Pending";
    static readonly Stack<IEnumerator> stack=new();static readonly StringBuilder report=new();
    static BloodImpactDemo demo;static int errors;static string firstError;
    static BloodImpactDemoChecks()
    {
        EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin;}if(s==PlayModeStateChange.ExitingPlayMode){EditorApplication.update-=Tick;Application.logMessageReceived-=Log;}};
    }
    [MenuItem("Tools/Blood Impact Proposal/2 Run Preview Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve unsaved edits first");
        SessionState.SetString(Pending+".Pipeline",AssetDatabase.GetAssetPath(QualitySettings.renderPipeline));EditorSceneManager.OpenScene(BloodImpactDemoSetup.Scene);SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    static void Begin(){report.Clear();errors=0;firstError="";Application.logMessageReceived+=Log;demo=UnityEngine.Object.FindAnyObjectByType<BloodImpactDemo>();EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();stack.Clear();stack.Push(Suite());EditorApplication.update+=Tick;}
    static void Log(string text,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){errors++;if(firstError=="")firstError=text;}}
    static void Check(bool ok,string label){report.AppendLine((ok?"PASS ":"FAIL ")+label);Directory.CreateDirectory("Logs/BloodImpactDemo");File.WriteAllText("Logs/BloodImpactDemoChecks.txt",report.ToString());if(!ok)throw new InvalidOperationException(label);}
    static IEnumerator Wait(float seconds){double end=Time.unscaledTimeAsDouble+seconds;while(Time.unscaledTimeAsDouble<end)yield return null;}
    static IEnumerator Ready(){while(demo.Busy)yield return null;yield return Wait(.15f);}
    static IEnumerator Suite()
    {
        yield return Wait(.5f);
        Check(demo!=null&&QualitySettings.renderPipeline==demo.demoPipeline,"demo owns an isolated temporary URP pipeline");
        var original=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");var copy=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(BloodImpactDemoSetup.Root+"/Rendering/BloodPreviewRenderer.asset");
        Check(!original.rendererFeatures.OfType<DecalRendererFeature>().Any()&&copy.rendererFeatures.OfType<DecalRendererFeature>().Any(f=>f.isActive),"only copied renderer enables native Decal Projector");
        Check(demo.variants.Length==3&&demo.variants.Select(m=>m.GetTexture("Base_Map")).Distinct().Count()==3,"three independent texture/material variants, original resources preserved");
        Check(demo.Combat!=null&&demo.Combat.State.HitsToday==0&&!demo.Combat.GetComponentInChildren<Animator>().applyRootMotion,"existing survivor rig/combat begins healthy with root motion off");
        for(int variant=0;variant<3;variant++)
        {
            yield return Ready();demo.variantButtons[variant].onClick.Invoke();Check(demo.SelectedVariant==variant,"variant button updates only visual selection "+variant);
            int before=demo.ConfirmedImpacts;demo.impactButton.onClick.Invoke();yield return Wait(.1f);
            Check(demo.ConfirmedImpacts==before&&demo.Combat.State.HitsToday==0,"no blood or wounds during attack windup "+variant);
            double timeout=Time.unscaledTimeAsDouble+5;while(demo.ConfirmedImpacts==before&&Time.unscaledTimeAsDouble<timeout)yield return null;
            Check(demo.ConfirmedImpacts==before+1&&demo.Combat.State.HitsToday==1&&demo.LastVariant==variant,"existing animated attack confirms exactly one wound and preview "+variant);
            var decals=UnityEngine.Object.FindObjectsByType<BloodImpactDecal>();
            Check(decals.Length==2&&decals.All(d=>d.Projector.material==demo.variants[variant]),"native projectors on actual floor and wall, chosen PNG "+variant);
            Check(CombatBloodEffect.SpawnedCount==0&&UnityEngine.Object.FindObjectsByType<CombatBloodGroundMark>().Length==0&&UnityEngine.Object.FindObjectsByType<CombatBloodTrail>().Length==0,"legacy circles/trail suppressed only for preview target "+variant);
            var ps=demo.effects.GetComponentsInChildren<ParticleSystem>();var grains=new ParticleSystem.Particle[4];int grainCount=ps.Length==1?ps[0].GetParticles(grains):0;Check(ps.Length==1&&ps[0].main.maxParticles==4&&grains.Take(grainCount).All(p=>p.startSize<=.016f),"only four tiny secondary grains, no large particle spheres "+variant);
            yield return RenderComparison(decals,variant);
            yield return Wait(.2f);Check(demo.ConfirmedImpacts==before+1,"remaining swing cannot duplicate projected blood "+variant);
        }
        yield return Ready();int hits=demo.ConfirmedImpacts;demo.missButton.onClick.Invoke();yield return Wait(2);
        Check(demo.ConfirmedImpacts==hits&&demo.Combat.State.HitsToday==0&&demo.effects.childCount==0,"miss button uses real range validation and creates no blood");
        yield return Ready();demo.ImpactButton();double deadline=Time.unscaledTimeAsDouble+5;while(demo.ConfirmedImpacts==hits&&Time.unscaledTimeAsDouble<deadline)yield return null;
        var live=UnityEngine.Object.FindObjectsByType<BloodImpactDecal>();Check(live.Length==2,"fade/lifetime setup");
        yield return Wait(4.7f);Check(live.All(d=>d!=null&&d.Projector.fadeFactor>0&&d.Projector.fadeFactor<.9f),"native projector alpha fades without material copies");
        yield return Wait(2.6f);Check(UnityEngine.Object.FindObjectsByType<BloodImpactDecal>().Length==0&&demo.effects.GetComponentsInChildren<ParticleSystem>().Length==0,"all projectors and tiny drops expire");
        var expected=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(SessionState.GetString(Pending+".Pipeline",""));demo.enabled=false;
        Check(QualitySettings.renderPipeline==expected&&CombatBloodEffect.PresentationOverride==null,"disabling proposal restores original pipeline and production presentation");demo.enabled=true;
        Check(errors==0,"no runtime errors in isolated decal proposal: "+firstError);
    }
    static IEnumerator RenderComparison(BloodImpactDecal[] decals,int variant)
    {
        var camera=Camera.main;var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>();var rt=new RenderTexture(1920,1080,24);var previous=camera.targetTexture;
        camera.targetTexture=rt;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.06f;
        Texture2D Render()
        {
            camera.Render();var active=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();RenderTexture.active=active;return image;
        }
        Texture2D baseline=null,projected=null;
        var actors=UnityEngine.Object.FindObjectsByType<Animator>();var speeds=actors.Select(a=>a.speed).ToArray();foreach(var actor in actors)actor.speed=0;
        var particles=demo.effects.GetComponentsInChildren<ParticleSystemRenderer>();foreach(var particle in particles)particle.enabled=false;
        // Shader compilation/readback may exceed the seven-second visual lifetime in the Editor.
        // Freeze only the demo fade updater while comparing identical GPU frames; native projectors still render.
        foreach(var decal in decals)decal.enabled=false;
        try
        {
            foreach(var decal in decals)decal.Projector.enabled=false;yield return null;yield return null;Canvas.ForceUpdateCanvases();baseline=Render();
            foreach(var decal in decals)decal.Projector.enabled=true;yield return null;yield return null;projected=Render();
            var before=baseline.GetPixels32();var after=projected.GetPixels32();int changed=0;
            for(int i=0;i<before.Length;i++)if(after[i].r>after[i].g*1.15f&&after[i].r>after[i].b*1.05f&&Mathf.Abs(after[i].r-before[i].r)+Mathf.Abs(after[i].g-before[i].g)+Mathf.Abs(after[i].b-before[i].b)>8)changed++;
            Check(changed>120,"GPU render contains projected burgundy pixels (not only configured parameters) variant="+variant+" pixels="+changed);
            File.WriteAllBytes("Logs/BloodImpactDemo/Variant-"+(variant+1)+".png",projected.EncodeToPNG());
        }
        finally{foreach(var decal in decals)if(decal!=null)decal.enabled=true;for(int i=0;i<actors.Length;i++)if(actors[i]!=null)actors[i].speed=speeds[i];foreach(var particle in particles)if(particle!=null)particle.enabled=true;if(baseline!=null)UnityEngine.Object.Destroy(baseline);if(projected!=null)UnityEngine.Object.Destroy(projected);camera.targetTexture=previous;canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;rt.Release();UnityEngine.Object.Destroy(rt);}
    }
    static void Tick(){try{if(stack.Count==0){Finish();return;}var item=stack.Peek();if(!item.MoveNext())stack.Pop();else if(item.Current is IEnumerator nested)stack.Push(nested);}catch(Exception ex){report.AppendLine("EXCEPTION "+ex);Finish();}}
    static void Finish(){File.WriteAllText("Logs/BloodImpactDemoChecks.txt",report.ToString());Debug.Log("Blood impact proposal checks finished\n"+report);Application.logMessageReceived-=Log;EditorApplication.update-=Tick;stack.Clear();EditorApplication.isPlaying=false;}
}
