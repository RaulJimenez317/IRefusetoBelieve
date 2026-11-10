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

[InitializeOnLoad]
public static class CharacterPolishChecks
{
    const string Pending="CharacterPolishChecks.Pending";
    static readonly Stack<IEnumerator> stack=new();static readonly StringBuilder report=new();
    static Keyboard keyboard;static Rigidbody body;static MonsterMotor motor;static int errors;
    static CharacterPolishChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin;}if(s==PlayModeStateChange.ExitingPlayMode)Cleanup();};}
    [MenuItem("Tools/Character Polish/3 Run Mansion Monster Traversal Checks")]
    public static void Run(){if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save user scene edits first");EditorSceneManager.OpenScene("Assets/Scenes/MansionEscapeScene.unity");SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
    static void Begin(){report.Clear();report.AppendLine("Automated Play Mode: enlarged monster, actual Input System and Rigidbody through authored stairs, no manual play claim.");errors=0;Application.logMessageReceived+=Log;stack.Clear();stack.Push(Suite());EditorApplication.update+=Tick;EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();}
    static void Log(string text,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors++;}
    static void Check(bool ok,string label){report.AppendLine((ok?"PASS ":"FAIL ")+label);File.WriteAllText("Logs/CharacterPolish/MansionMonsterChecks.txt",report.ToString());if(!ok)throw new InvalidOperationException(label);}
    static IEnumerator Wait(float seconds){double until=Time.timeAsDouble+seconds;while(Time.timeAsDouble<until)yield return null;}
    static IEnumerator Suite()
    {
        var session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();Check(session.Advance()&&session.Advance()&&session.Advance(),"actual mansion round initializes with puzzle and daily spawn validation");yield return Wait(3.5f);
        motor=session.RoundInstance.GetComponentInChildren<MonsterMotor>();body=motor.GetComponent<Rigidbody>();
        Check(session.Observe(3-session.State.SurvivorPlayer),"existing local role control observes monster");
        var capsule=body.GetComponent<CapsuleCollider>();Check(Mathf.Abs(capsule.height-2.194495f)<.002f&&Mathf.Abs(capsule.radius-.5f)<.001f,"scene inherits enlarged prefab with original radius");
        var animator=motor.GetComponentInChildren<Animator>();Check(animator.avatar.isValid&&animator.avatar.isHuman&&!animator.applyRootMotion,"valid original Humanoid Avatar and Rigidbody motion");
        var follow=session.RoundInstance.GetComponentInChildren<FollowCamera>();follow.enabled=false;
        keyboard=InputSystem.AddDevice<Keyboard>("Monster traversal keys");var input=motor.GetComponent<MonsterInput>();var map=(InputActionMap)typeof(MonsterInput).GetField("map",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(input);map.devices=new InputDevice[]{keyboard};
        foreach(var route in new[]{("main stair",new Vector3(0,0,-20),new Vector3(0,5.6f,-38)),("west service stair",new Vector3(-21,0,16),new Vector3(-39,5.6f,16)),("chapel basement stair",new Vector3(-16,0,20),new Vector3(-16,-5.6f,40)),("greenhouse basement stair",new Vector3(16,0,19),new Vector3(16,-5.6f,40))})
        {yield return Traverse(route.Item1+" outward",route.Item2,route.Item3,capsule);yield return Traverse(route.Item1+" return",route.Item3,route.Item2,capsule);}
        foreach(var destination in session.RoundInstance.GetComponentsInChildren<MonsterDestination>())Check(destination.TryGetPosition(capsule,out var position),"actual enlarged capsule has valid portal destination "+destination.zone);
        Check(errors==0,"no runtime errors during enlarged monster traversal");
    }
    static IEnumerator Traverse(string name,Vector3 from,Vector3 to,CapsuleCollider capsule)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());body.position=from+Vector3.up*(capsule.height*.5f-capsule.center.y+.06f);body.linearVelocity=Vector3.zero;Physics.SyncTransforms();
        Vector3 direction=Vector3.ProjectOnPlane(to-from,Vector3.up).normalized;Camera.main.transform.rotation=Quaternion.LookRotation(direction);yield return Wait(.25f);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));double until=Time.timeAsDouble+Vector3.Distance(from,to)/3+3;bool reached=false;
        while(Time.timeAsDouble<until)
        {
            if(Vector3.ProjectOnPlane(body.position-to,Vector3.up).magnitude<.7f&&Mathf.Abs(body.position.y-(to.y+1))<.4f){reached=true;break;}
            yield return null;
        }
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());Check(reached,name+" actual motor reached "+body.position.ToString("F3"));yield return Wait(.12f);
    }
    static void Tick(){try{if(stack.Count==0){Finish();return;}var it=stack.Peek();if(!it.MoveNext())stack.Pop();else if(it.Current is IEnumerator nested)stack.Push(nested);}catch(Exception ex){report.AppendLine("EXCEPTION "+ex);Finish();}}
    static void Finish(){File.WriteAllText("Logs/CharacterPolish/MansionMonsterChecks.txt",report.ToString());Debug.Log(report);Cleanup();EditorApplication.isPlaying=false;}
    static void Cleanup(){EditorApplication.update-=Tick;Application.logMessageReceived-=Log;stack.Clear();if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);keyboard=null;}
}
