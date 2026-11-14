#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Explicit development command-line probe; absent from release players.</summary>
public sealed class OnlineBlockOneProbe : MonoBehaviour
{
    private string mode, folder;
    private int checks;
    private OnlineSessionController session;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        string mode=Environment.GetCommandLineArgs().FirstOrDefault(a=>a.StartsWith("--onlineProbe="));
        if(mode==null)return;
        var probe=new GameObject("Explicit online integration probe").AddComponent<OnlineBlockOneProbe>();
        DontDestroyOnLoad(probe.gameObject);probe.mode=mode.Split('=')[1];probe.StartCoroutine(probe.Run());
    }
    private void Check(bool ok,string text)
    {
        File.AppendAllText(folder+"/"+mode+".txt",(ok?"PASS ":"FAIL ")+text+"\n");checks++;
        if(!ok){Application.Quit(2);throw new InvalidOperationException(text);}
    }
    private IEnumerator Wait(Func<bool> predicate,string label,float seconds=50)
    {
        double until=Time.realtimeSinceStartupAsDouble+seconds;
        while(!predicate()&&Time.realtimeSinceStartupAsDouble<until)yield return null;
        Check(predicate(),label);
    }
    private IEnumerator Run()
    {
        string arg=Environment.GetCommandLineArgs().First(a=>a.StartsWith("--probeFolder="));
        folder=arg.Substring("--probeFolder=".Length);Directory.CreateDirectory(folder);File.WriteAllText(folder+"/"+mode+".txt","");
        yield return null;yield return null;
        if(mode=="local") { yield return LocalFlow();Application.Quit();yield break; }
        session=OnlineSessionController.Open();session.PreparationOnlyForTests=true;
        bool host=mode=="host";
        string code="ZZZZZZ";
        if(!host && mode!="missing" && mode!="cancel")
        {
            yield return Wait(()=>File.Exists(folder+"/room.txt"),"Host published actual room code");code=File.ReadAllText(folder+"/room.txt").Trim();
        }
        var connecting=session.Connect(host,code,host?"Ana":"Bruno","sa");
        if(mode=="cancel")
        {
            var closing=session.Leave();yield return Wait(()=>closing.IsCompleted,"Cancel connection completes");
            Check(session.Runner==null,"Cancellation leaves no runner");Application.Quit();yield break;
        }
        yield return Wait(()=>connecting.IsCompleted,"StartGame completes",65);
        if(mode is "missing" or "full")
        {
            Check(session.Runner==null,"Missing or full room cannot create another room");
            Check(session.Notice.Contains(mode=="full"?"GameIsFull":"GameNotFound"),"Specific room rejection reason");
            File.AppendAllText(folder+"/"+mode+".txt",session.Notice+"\n");Application.Quit();yield break;
        }
        Check(session.Runner!=null&&session.Runner.IsRunning,"Real Fusion transport running");
        Check(FindObjectsByType<Fusion.NetworkRunner>().Length==1,"Exactly one runner");
        if(host)File.WriteAllText(folder+"/room.txt",session.RoomCode);
        yield return Wait(()=>session.Snapshot?.stage==OnlinePreparationState.Stage.Ceremony,"Both identified and roles assigned");
        Check(session.Snapshot.nameA=="Ana"&&session.Snapshot.nameB=="Bruno","Same identities on peer");
        Check(session.Snapshot.seat==(host?1:2),"Correct local seat");
        File.AppendAllText(folder+"/"+mode+".txt","SURVIVOR_SEAT "+session.Snapshot.survivor+"\n");
        yield return Wait(()=>FindObjectsByType<Button>().Any(b=>b.GetComponentInChildren<TMP_Text>()?.text=="CONTINUAR") && FindAnyObjectByType<RoleAssignmentView>()?.RevealedSurvivorSeat==session.Snapshot.survivor && !FindAnyObjectByType<RoleAssignmentView>().IsAnimating,"Ceremony finishes with authoritative roles");
        var ceremonyButton=FindObjectsByType<Button>().First(b=>b.GetComponentInChildren<TMP_Text>()?.text=="CONTINUAR");
        Check(ceremonyButton.interactable,"Ceremony confirmation enabled after animation");ceremonyButton.onClick.Invoke();
        yield return Wait(()=>session.Snapshot.stage==OnlinePreparationState.Stage.Choosing,"Both peers confirmed ceremony");
        bool survivor=session.Snapshot.seat==session.Snapshot.survivor;
        yield return Wait(()=>survivor?FindAnyObjectByType<SurvivorSelectionView>()!=null:FindAnyObjectByType<MonsterBriefingView>()!=null,"Own role screen loaded");
        yield return null;yield return null;
        ScreenCapture.CaptureScreenshot(folder+"/"+mode+"-role.png");yield return null;yield return null;
        if(!host)yield return new WaitForSecondsRealtime(4);
        else
        {
            Check(!session.Snapshot.readyA&&!session.Snapshot.readyB,"No readiness inferred from connection");
            session.ConfirmReady(-1);
            if(survivor)Check(!session.Snapshot.readyA,"Missing character rejected");
        }
        if(survivor)
        {
            var confirm=FindObjectsByType<Button>().First(b=>b.GetComponentInChildren<TMP_Text>()?.text=="CONFIRMAR SELECCIÓN");
            Check(!confirm.interactable,"Cannot confirm default character without choosing");
            int profile=int.Parse(Environment.GetCommandLineArgs().FirstOrDefault(a=>a.StartsWith("--probeProfile="))?.Split('=')[1]??"0");
            FindObjectsByType<Button>().First(b=>b.name=="Superviviente "+(profile+1)).onClick.Invoke();
            Check(confirm.interactable,"Choosing character enables confirmation");confirm.onClick.Invoke();
        }
        else FindObjectsByType<Button>().First(b=>b.name=="ESTOY LISTO").onClick.Invoke();
        if(host)
        {
            yield return new WaitForSecondsRealtime(.5f);
            Check(session.Snapshot.stage==OnlinePreparationState.Stage.Choosing,"Host cannot advance before client ready");
        }
        yield return Wait(()=>session.Snapshot.stage==OnlinePreparationState.Stage.Prepared,"Coordinated countdown reaches preparation boundary");
        Check(session.Snapshot.readyA&&session.Snapshot.readyB,"Both readiness flags persisted");
        Check(FindAnyObjectByType<LocalSeriesSession>()==null,"No offline mansion or gameplay started");
        File.WriteAllText(folder+"/"+mode+"-prepared.txt","ready");
        ScreenCapture.CaptureScreenshot(folder+"/"+mode+"-prepared.png");
        yield return Wait(()=>File.Exists(folder+"/host-prepared.txt")&&File.Exists(folder+"/client-prepared.txt"),"Both independent processes reached boundary");
        if(host)
        {
            float hold=float.Parse(Environment.GetCommandLineArgs().FirstOrDefault(a=>a.StartsWith("--holdPrepared="))?.Split('=')[1]??"7");
            yield return new WaitForSecondsRealtime(hold);
            var leaving=session.Leave();yield return Wait(()=>leaving.IsCompleted,"Host leaves cleanly");
            Check(session.Runner==null,"No runner after leaving");
            var again=session.Connect(true,"","Ana","sa");yield return Wait(()=>again.IsCompleted,"Can create a new room after closing");
            Check(session.Runner!=null&&session.Runner.IsRunning,"Replacement runner running");
            Check(FindObjectsByType<Fusion.NetworkRunner>().Length==1,"No duplicate runner after restart");
            var cleanup=session.Leave();yield return Wait(()=>cleanup.IsCompleted,"Final cleanup");
        }
        else yield return Wait(()=>session.Runner==null,"Host disconnect closes client without a result",100);
        File.AppendAllText(folder+"/"+mode+".txt","TOTAL "+checks+" PASS\n");Application.Quit();
    }
    private IEnumerator LocalFlow()
    {
        var training=FindObjectsByType<Button>().First(b=>b.name=="Modo entrenamiento");
        Check(training.GetComponent<Image>().sprite!=null,"Training uses approved votive sprite");
        Check(training.GetComponentsInChildren<TMP_Text>().Any(t=>t.text=="PRÁCTICA SIN CONEXIÓN"),"Training is clearly identified as offline");
        Check(training.navigation.selectOnDown!=null&&training.navigation.selectOnUp!=null,"Training remains keyboard accessible");
        if(OnlineDiagnostics.Argument("--menuCapture")=="1")
        {ScreenCapture.CaptureScreenshot(folder+"/training-menu.png");yield return null;yield return null;}
        training.onClick.Invoke();
        yield return Wait(()=>LocalStartFlow.Instance!=null,"Existing local coordinator starts");
        var identity=LocalStartFlow.Instance.State;
        yield return Wait(()=>FindObjectsByType<Button>().Any(b=>b.GetComponentInChildren<TMP_Text>()?.text=="CONTINUAR") && FindAnyObjectByType<RoleAssignmentView>()?.RevealedSurvivorSeat>0 && !FindAnyObjectByType<RoleAssignmentView>().IsAnimating,"Local ceremony works");
        FindObjectsByType<Button>().First(b=>b.GetComponentInChildren<TMP_Text>()?.text=="CONTINUAR").onClick.Invoke();
        yield return Wait(()=>FindAnyObjectByType<MonsterBriefingView>()!=null,"Local monster screen");yield return null;yield return null;
        FindObjectsByType<Button>().First(b=>b.name=="ESTOY LISTO").onClick.Invoke();yield return null;
        FindObjectsByType<Button>().First(b=>b.GetComponentInChildren<TMP_Text>()?.text=="CONTINUAR").onClick.Invoke();
        yield return Wait(()=>FindAnyObjectByType<SurvivorSelectionView>()!=null,"Local survivor screen");yield return null;yield return null;
        FindObjectsByType<Button>().First(b=>b.name=="Superviviente 1").onClick.Invoke();
        FindObjectsByType<Button>().First(b=>b.GetComponentInChildren<TMP_Text>()?.text=="CONFIRMAR SELECCIÓN").onClick.Invoke();
        yield return Wait(()=>FindAnyObjectByType<LocalSeriesSession>()?.State.Current==SeriesState.Phase.Playing,"Local countdown reaches playable mansion",90);
        var local=FindAnyObjectByType<LocalSeriesSession>();
        Check(ReferenceEquals(identity,local.State),"Local flow preserves original SeriesState");
        Check(local.Puzzles.Ready&&local.Puzzles.points.Length==52,"Local puzzle initialization and 52 supports preserved");
        Check(FindObjectsByType<Fusion.NetworkRunner>().Length==0,"Local play creates no network runner");
        File.AppendAllText(folder+"/local.txt","TOTAL "+checks+" PASS\n");
    }
}
#endif

