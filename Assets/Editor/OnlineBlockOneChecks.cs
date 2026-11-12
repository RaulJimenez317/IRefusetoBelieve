using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Preparation rules and an isolated development player for two-process transport tests.</summary>
public static class OnlineBlockOneChecks
{
    private const string Folder = "Logs/OnlineBlock1";
    [MenuItem("Tools/Online/3 Inspect Last Build Warnings")]
    public static void Warnings()
    {
        var report=BuildReport.GetLatestReport();
        if(report==null)return;
        File.WriteAllText(Folder+"/BuildWarnings.txt",string.Join("\n",report.steps.SelectMany(s=>s.messages).Where(m=>m.type==LogType.Warning||m.type==LogType.Error).Select(m=>m.content)));
    }
    [MenuItem("Tools/Online/1 Check Preparation Rules")]
    public static void Rules()
    {
        Directory.CreateDirectory(Folder);
        int count=0;
        using var report=new StreamWriter(Folder+"/Rules.txt",false);
        void Check(bool ok,string label){report.WriteLine((ok?"PASS ":"FAIL ")+label);report.Flush();count++;if(!ok)throw new InvalidOperationException(label);}
        for(int survivor=1;survivor<=2;survivor++)
        {
            int draws=0;int Draw(){draws++;return survivor;}
            var model=new OnlinePreparationState();var identity=model.Series;
            Check(model.Join(1,"Ana",Draw),"Host joins as identity A");
            Check(model.Current==OnlinePreparationState.Stage.Lobby && draws==0,"One player cannot assign roles");
            Check(model.Join(2,"Bruno",Draw),"Client joins as identity B");
            Check(draws==1 && identity.SurvivorPlayer==survivor,"Host can receive either role, exactly one draw");
            Check(!model.Join(2,"Impostor",Draw) && model.Name(2)=="Bruno","Identity cannot be replaced by repeated hello");
            Check(!model.Acknowledge(1,model.Epoch-1),"Reject stale ceremony");
            Check(model.Acknowledge(1,model.Epoch) && model.Current==OnlinePreparationState.Stage.Ceremony,"Wait for second ceremony confirmation");
            Check(!model.Confirm(1,model.Epoch,0,0),"Reject early readiness");
            Check(model.Acknowledge(2,model.Epoch) && model.Current==OnlinePreparationState.Stage.Choosing,"Both confirm ceremony");
            Check(!model.Confirm(survivor,model.Epoch,-1,0),"Explicit survivor selection required");
            Check(model.Confirm(3-survivor,model.Epoch,-1,0),"Monster ready");
            Check(model.Current==OnlinePreparationState.Stage.Choosing,"One ready cannot start countdown");
            Check(model.Confirm(survivor,model.Epoch,2,10),"Survivor confirms Police");
            Check(!model.Confirm(survivor,model.Epoch,0,10),"Duplicate readiness rejected");
            Check(!model.Advance(12.99) && model.Advance(13),"Single authoritative three-second countdown");
            Check(identity.Current==SeriesState.Phase.PreparingRound,"Boundary does not start offline gameplay");
            Check(ReferenceEquals(identity,model.Series),"Same series instance");
            identity.StartRound();identity.CompleteRound(1,SeriesState.Role.Survivor);
            Check(model.PrepareFollowingRound(Draw) && identity.SurvivorPlayer==3-survivor && draws==1,"Mandatory round two swap without redraw");
            Check(!model.Ready(1)&&!model.Ready(2)&&model.Name(1)=="Ana"&&model.Name(2)=="Bruno","Readiness resets, names remain attached");
            identity.StartRound();identity.CompleteRound(2,SeriesState.Role.Survivor);
            Check(model.PrepareFollowingRound(Draw) && draws==2 && identity.Round==3,"Split wins trigger decisive draw through SeriesState");
            identity.StartRound();identity.CompleteRound(3,SeriesState.Role.Monster);
            Check(!model.PrepareFollowingRound(Draw) && identity.Current==SeriesState.Phase.FinalResult,"Final result uses original series rules");
        }
        for(int profile=0;profile<3;profile++)
        {
            var model=new OnlinePreparationState();model.Join(1,"A",()=>2);model.Join(2,"B",()=>2);
            model.Acknowledge(1,model.Epoch);model.Acknowledge(2,model.Epoch);
            Check(model.Confirm(2,model.Epoch,profile,0)&&model.Profile(2)==profile,"Accept survivor profile "+profile);
        }
        report.WriteLine("TOTAL "+count+" PASS");Debug.Log("Online preparation rules: "+count+" PASS");
    }
    [MenuItem("Tools/Online/2 Build Two Process Test Player")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0,UnityEngine.SceneManagement.SceneManager.sceneCount).Any(i=>UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Exit Play Mode and preserve unsaved scene work before building.");
        Rules();Directory.CreateDirectory(Folder+"/Player");
        const string themePath="Assets/Resources/OnlinePreparationTheme.asset";
        if(AssetDatabase.LoadAssetAtPath<RoundUITheme>(themePath)==null)
        {
            var original=AssetDatabase.LoadAssetAtPath<RoundUITheme>("Assets/Images/UI/RoundUITheme.asset");
            if(original==null)throw new InvalidOperationException("Missing approved UI theme");
            var copy=UnityEngine.Object.Instantiate(original);copy.name="OnlinePreparationTheme";
            AssetDatabase.CreateAsset(copy,themePath);AssetDatabase.SaveAssets();
        }
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
            locationPathName=Folder+"/Player/IRTBOnline.exe",target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.Development
        });
        File.WriteAllText(Folder+"/Build.txt",result.summary.result+" errors="+result.summary.totalErrors+" warnings="+result.summary.totalWarnings);
        if(result.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Online test player build failed");
    }
}
