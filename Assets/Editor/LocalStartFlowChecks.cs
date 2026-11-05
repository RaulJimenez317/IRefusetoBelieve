using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>API/button-driven real scene flow, not a human gameplay or network test.</summary>
[InitializeOnLoad]
public static class LocalStartFlowChecks
{
    private const string Pending="LocalStartFlowChecks.Pending";
    private static readonly Stack<IEnumerator> stack=new();
    private static readonly StringBuilder report=new();
    private static SeriesState identity;
    static LocalStartFlowChecks()
    {
        EditorApplication.playModeStateChanged+=mode=>
        {
            if(mode==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false))
            { SessionState.SetBool(Pending,false); EditorApplication.delayCall+=Begin; }
            if(mode==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;
        };
    }
    [MenuItem("Tools/Local Match/5 Run Connected UI Flow Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Preserve unsaved scene work and exit Play Mode first.");
        SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    private static void Begin() { report.Clear();stack.Clear();stack.Push(Suite());EditorApplication.update+=Tick; }
    private static void Check(bool ok,string label)
    {
        report.AppendLine((ok?"PASS ":"FAIL ")+label);File.WriteAllText("Docs/UI/Previews/LocalStartFlowChecks.txt",report.ToString());
        if(!ok)throw new InvalidOperationException(label);
    }
    private static IEnumerator Wait(float seconds) { var until=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<until)yield return null; }
    private static IEnumerator Scene(string name)
    {
        var until=Time.realtimeSinceStartup+90;
        while(SceneManager.GetActiveScene().name!=name && Time.realtimeSinceStartup<until)yield return null;
        Check(SceneManager.GetActiveScene().name==name,"loaded "+name);yield return Wait(.4f);
    }
    private static Button Button(string name)
    {
        var all=UnityEngine.Object.FindObjectsByType<Button>();
        var match=all.FirstOrDefault(x=>x.name==name);
        if(match==null)throw new InvalidOperationException("Missing button "+name+"; found: "+string.Join(" / ",all.Select(x=>x.name)));
        return match;
    }
    private static void Invoke(object instance,string method) => instance.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(instance,null);
    private static IEnumerator Suite()
    {
        SceneManager.LoadScene("MainMenuScene");yield return Scene("MainMenuScene");
        yield return Capture("MainMenu");
        Invoke(UnityEngine.Object.FindAnyObjectByType<MainMenu>(),"Play");
        yield return Scene("RoleAssignmentScene");
        var flow=LocalStartFlow.Instance;identity=flow.State;int initial=identity.SurvivorPlayer;
        Check(identity.Current==SeriesState.Phase.PreparingRound && (initial==1 || initial==2),"menu creates one assigned series");
        Check(!Button("Confirmar muestra").interactable,"ceremony blocks confirmation during animation");
        yield return Wait(3);
        var ceremony=UnityEngine.Object.FindAnyObjectByType<RoleAssignmentView>();
        Check(ceremony.RevealedSurvivorSeat==initial,"ceremony presents authority result");
        Check(EventSystem.current.currentSelectedGameObject==Button("Confirmar muestra").gameObject,"keyboard focus reaches ceremony continue after reveal");
        Check(GameObject.Find("Player A name").GetComponent<TMP_Text>().text==flow.NameA && GameObject.Find("Player B name").GetComponent<TMP_Text>().text==flow.NameB,"player names remain attached to their seats");
        yield return Capture("Ceremony");Button("Confirmar muestra").onClick.Invoke();
        yield return Prepare(2,true);
        var session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        Check(ReferenceEquals(identity,session.State) && session.State.SurvivorPlayer==initial,"same SeriesState and initial roles reach mansion");
        Check(session.ProfileOf(initial)==LocalSeriesSession.Profile.Police,"Police selection reaches runtime session");
        Check(session.RoundInstance.GetComponentInChildren<SurvivorAbilities>().State.Ability==SurvivorAbilityState.Kind.Pistol,"Police model/ability applied by existing profile system");
        // Capture the actual gameplay camera, not an empty UI camera.
        yield return Wait(.2f);
        ScreenCapture.CaptureScreenshot("Docs/UI/Previews/Flow-Mansion-GameView.png");
        yield return Wait(.3f); // Allow the gameplay screenshot to finish before simulating a result.
        string layout=session.Puzzles.Layout;string code=session.Puzzles.State.Code;
        identity.CompleteRound(1,SeriesState.Role.Survivor);yield return null;
        flow.ContinueSeries(session);yield return Scene("RoleAssignmentScene");yield return Wait(1.3f);
        Check(ReferenceEquals(identity,flow.State) && identity.Round==2 && identity.SurvivorPlayer==3-initial,"mandatory second round swap without another draw");
        Check(UnityEngine.Object.FindAnyObjectByType<RoleAssignmentView>().RevealedSurvivorSeat==3-initial,"exchange ceremony matches swapped result");
        Button("Confirmar muestra").onClick.Invoke();yield return Prepare(1,false);
        session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        Check(session.Puzzles.Layout!=layout && session.Puzzles.State.Code!=code,"existing regeneration excludes previous layout and code across scene transitions");
        Check(session.ProfileOf(identity.SurvivorPlayer)==LocalSeriesSession.Profile.YoungBoy,"YoungBoy selected in second round");
        identity.CompleteRound(2,SeriesState.Role.Survivor);yield return null;
        flow.ContinueSeries(session);yield return Scene("RoleAssignmentScene");yield return Wait(3);
        Check(identity.Round==3 && identity.Wins(1)==1 && identity.Wins(2)==1,"split winners create decisive third round");
        Check(ReferenceEquals(identity,flow.State),"decider keeps same series instance");
        Button("Confirmar muestra").onClick.Invoke();yield return Prepare(0,false);
        session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        Check(session.ProfileOf(identity.SurvivorPlayer)==LocalSeriesSession.Profile.Duelista,"Duelista selected in decisive round");
        string finalLayout=session.Puzzles.Layout;string finalCode=session.Puzzles.State.Code;
        identity.CompleteRound(3,SeriesState.Role.Monster);yield return null;flow.ContinueSeries(session);
        Check(identity.Current==SeriesState.Phase.FinalResult,"decisive result preserves final winner");
        flow.ContinueSeries(session);yield return Scene("RoleAssignmentScene");
        Check(ReferenceEquals(identity,flow.State) && identity.Results.Count==0 && identity.Round==1 && !flow.MonsterReady && !flow.SurvivorReady,"new series resets results and confirmations with same authority");
        Check(flow.PreviousLayout==finalLayout && flow.PreviousCode==finalCode,"new series preserves previous-generation exclusions as existing session does");
        flow.Cancel();yield return Scene("MainMenuScene");Check(LocalStartFlow.Instance==null,"cancel releases coordinator at main menu");
    }
    private static IEnumerator Prepare(int profile,bool screenshots)
    {
        yield return Scene("MonsterBriefingScene");var flow=LocalStartFlow.Instance;
        flow.ConfirmSurvivor(0);
        Check(!flow.SurvivorReady,"survivor cannot confirm before role handoff");
        Check(ReferenceEquals(identity,flow.State) && !flow.SurvivorReady,"monster screen keeps authority and blocks unconfirmed start");
        if(screenshots)yield return Capture("Monster");
        Button("ESTOY LISTO").onClick.Invoke();yield return null;
        Check(flow.Current==LocalStartFlow.Step.Handoff && flow.MonsterReady && !flow.SurvivorReady,"monster ready opens explicit local handoff only");
        if(screenshots)yield return Capture("Handoff");
        Button("CONTINUAR").onClick.Invoke();yield return Scene("SurvivorSelectionScene");
        var view=UnityEngine.Object.FindAnyObjectByType<SurvivorSelectionView>();
        Check(!Button("Confirmar selección").interactable,"explicit character choice required");
        for(int i=0;i<3;i++) { Button("Superviviente "+(i+1)).onClick.Invoke();Check(view.SelectedIndex==i,"selectable profile "+i); }
        Button("Superviviente "+(profile+1)).onClick.Invoke();
        if(screenshots)yield return Capture("Survivor");
        Button("Confirmar selección").onClick.Invoke();yield return null;
        Check(flow.Current==LocalStartFlow.Step.Countdown && flow.MonsterReady && flow.SurvivorReady,"countdown requires both local confirmations");
        flow.ConfirmSurvivor((profile+1)%3);Check((int)flow.ProfileOf(identity.SurvivorPlayer)==profile,"duplicate confirmation cannot change profile");
        if(screenshots)yield return Capture("Countdown");
        yield return Scene("MansionEscapeScene");yield return Wait(.8f);
        var session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        Check(session.State.Current==SeriesState.Phase.Playing && session.RoundInstance!=null && session.RoundInstance.activeSelf,"mansion validation and actual round initialization pass");
    }
    private static IEnumerator Capture(string name)
    {
        var canvas=UnityEngine.Object.FindObjectsByType<Canvas>().Where(c=>c.isRootCanvas).ToArray();
        var cameraGo=new GameObject("Flow capture camera");var camera=cameraGo.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
        foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1440),new Vector2Int(3440,1440)})
        {
            var rt=new RenderTexture(size.x,size.y,24);camera.targetTexture=rt;
            foreach(var c in canvas) { c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=1; }
            yield return null;Canvas.ForceUpdateCanvases();camera.Render();
            foreach(var c in canvas)
            {
                var scaler=c.GetComponent<CanvasScaler>();
                if(scaler!=null)
                {
                    float x=size.x/scaler.referenceResolution.x,y=size.y/scaler.referenceResolution.y;
                    float expected=scaler.screenMatchMode==CanvasScaler.ScreenMatchMode.Expand?Mathf.Min(x,y)
                        :scaler.screenMatchMode==CanvasScaler.ScreenMatchMode.Shrink?Mathf.Max(x,y)
                        :Mathf.Pow(2,Mathf.Lerp(Mathf.Log(x,2),Mathf.Log(y,2),scaler.matchWidthOrHeight));
                    Check(Mathf.Abs(c.scaleFactor-expected)<.015f,name+" adaptive scale "+size);
                }
            }
            var old=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);image.Apply();
            File.WriteAllBytes($"Docs/UI/Previews/Flow-{name}-{size.x}x{size.y}.png",image.EncodeToPNG());
            RenderTexture.active=old;UnityEngine.Object.Destroy(image);camera.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(rt);
        }
        foreach(var c in canvas) { c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null; }
        UnityEngine.Object.Destroy(cameraGo);
    }
    private static void Tick()
    {
        try { if(stack.Count==0){ Finish();return; }var e=stack.Peek();if(!e.MoveNext())stack.Pop();else if(e.Current is IEnumerator nested)stack.Push(nested); }
        catch(Exception e){report.AppendLine("FAIL "+e);File.WriteAllText("Docs/UI/Previews/LocalStartFlowChecks.txt",report.ToString());Finish();}
    }
    private static void Finish() { EditorApplication.update-=Tick;EditorApplication.isPlaying=false; }
}
