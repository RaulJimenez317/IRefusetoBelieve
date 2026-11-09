using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Real Rigidbody walking through each existing exit; no direct Exit TryUse call.</summary>
[InitializeOnLoad]
public static class MansionExitWalkChecks
{
 const string Pending="MansionExitWalkChecks.Pending";
 static readonly Stack<IEnumerator> stack=new();static readonly StringBuilder report=new();static Keyboard keys;
 static MansionExitWalkChecks(){EditorApplication.playModeStateChanged+=mode=>{if(mode==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin;}if(mode==PlayModeStateChange.ExitingPlayMode)Cleanup();};}
 [MenuItem("Tools/Mansion Escape/8 Test Walking Through Both Exits")]
 public static void Run(){if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save scene and exit Play first");EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath);SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
 static void Begin(){stack.Clear();report.Clear();keys=InputSystem.AddDevice<Keyboard>("Exit walking test");EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();stack.Push(Suite());EditorApplication.update+=Tick;}
 static void Check(bool ok,string name){report.AppendLine((ok?"PASS ":"FAIL ")+name);File.WriteAllText("Logs/MansionExitWalkChecks.txt",report.ToString());if(!ok)throw new Exception(name);}
 static IEnumerator Wait(double seconds){double end=Time.timeAsDouble+seconds;while(Time.timeAsDouble<end)yield return null;}
 static IEnumerator Suite(){
 var session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
 for(int profile=0;profile<3;profile++)for(int route=0;route<2;route++){
 session.NewMatch();int advances=0;while(session.State.Current!=SeriesState.Phase.PreparingRound&&advances++<8){if(session.State.Current==SeriesState.Phase.FinalResult)session.NewMatch();else session.Advance();}Check(session.SelectProfile(session.State.SurvivorPlayer,(LocalSeriesSession.Profile)profile)&&session.Advance(),$"profile {profile} route {route} starts");
 int priorResults=session.State.Results.Count;var world=session.Puzzles;yield return Wait(3.3);session.Observe(session.State.SurvivorPlayer);
 var rb=world.player.GetComponent<Rigidbody>();var cap=rb.GetComponent<CapsuleCollider>();var exit=world.mechanisms.Single(m=>m.kind==MansionPuzzleTarget.Kind.Exit&&m.index==route);var door=world.mechanisms.Single(m=>m.kind==MansionPuzzleTarget.Kind.Door&&m.index==route);
 var outward=Vector3.ProjectOnPlane(exit.Point-exit.approach.position,Vector3.up).normalized;
 rb.position=exit.approach.position+Vector3.up*(cap.height/2-cap.center.y+.06f);rb.linearVelocity=Vector3.zero;Physics.SyncTransforms();
 var camera=Camera.main;camera.GetComponent<FollowCamera>().enabled=false;camera.transform.rotation=Quaternion.LookRotation(outward+Vector3.down*.2f);
 yield return Wait(.2);InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W));yield return Wait(.7);InputSystem.QueueStateEvent(keys,new KeyboardState());yield return Wait(.1);
 Check(!world.State.Escaped&&session.State.Results.Count==priorResults,$"closed route {route} cannot win by walking");
 rb.position=exit.approach.position+Vector3.up*(cap.height/2-cap.center.y+.06f);rb.linearVelocity=Vector3.zero;Physics.SyncTransforms();
 var state=world.State;Check(state.Collect(MansionPuzzleState.Item.Key1)&&state.OpenSafe(0)&&state.Collect(MansionPuzzleState.Item.Key2)&&state.OpenSafe(1),"original two-safe progression");
 state.Collect(MansionPuzzleState.Item.Fuse);state.InsertFuse();state.Collect(MansionPuzzleState.Item.CodeNote);state.Collect(MansionPuzzleState.Item.Hammer);state.BreakBoards(route);
 // Remove only the real authorized boards through the same visual blocker state used by TryUse.
 foreach(var block in world.mechanisms.Single(m=>m.kind==MansionPuzzleTarget.Kind.Boards&&m.index==route).blockers)block.SetActive(false);
 state.Replace(1,MansionPuzzleState.Item.Key3); // slot 1 is Hammer after Fuse consumption; keep note and final key.
 if(!state.Has(MansionPuzzleState.Item.Key3))state.Collect(MansionPuzzleState.Item.Key3);
 state.SubmitCode(route,state.Code);yield return Wait(.2);Check(world.TryUse(door),"real door interaction opens selected route");
 Check(!state.DoorOpened(1-route)&&!state.CodeAccepted(1-route),"other exit remains independent");
 InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W));double timeout=Time.timeAsDouble+2;
 while(session.State.Current==SeriesState.Phase.Playing&&Time.timeAsDouble<timeout)yield return null;
 InputSystem.QueueStateEvent(keys,new KeyboardState());
 Check(state.Escaped&&world.combat.State.Winner==LocalCombatState.Result.Survivor,$"profile {profile} route {route} W crosses real threshold without extra click");
 Check(session.State.Results.Count==priorResults+1&&session.State.Results.Last().Winner==session.State.SurvivorPlayer,"single correct series winner");
 float floor=exit.approach.position.y;yield return Wait(.5);Check(rb.position.y>floor+.2f,"survivor stays supported instead of falling into void");
 }
 }
 static void Tick(){try{if(stack.Count==0){Cleanup();EditorApplication.isPlaying=false;return;}var e=stack.Peek();if(!e.MoveNext())stack.Pop();else if(e.Current is IEnumerator nested)stack.Push(nested);}catch(Exception e){report.AppendLine("FAIL "+e);File.WriteAllText("Logs/MansionExitWalkChecks.txt",report.ToString());Cleanup();EditorApplication.isPlaying=false;}}
 static void Cleanup(){EditorApplication.update-=Tick;if(keys!=null&&keys.added)InputSystem.RemoveDevice(keys);keys=null;}
}
