using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Actual existing Rigidbody motors in Play Mode; deterministic intentions, not manual play.</summary>
[InitializeOnLoad]
public static class CemeteryTraversalChecks
{
    private const string Pending="CemeteryTraversalChecks.Pending";
    private static readonly Stack<IEnumerator> stack=new();
    private static readonly StringBuilder report=new();
    private static CemeteryStructure map;private static GameObject player,monster;private static Rigidbody body;private static ActorControlFrame input;
    private static int passes;private static bool failed;
    static CemeteryTraversalChecks()
    {
        EditorApplication.playModeStateChanged+=mode=>{if(mode==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin;}if(mode==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;};
    }
    [MenuItem("Tools/Cemetery/6 Run Rigidbody Traversal Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty||SceneManager.GetActiveScene().path!=CemeteryStructureBuilder.ScenePath)throw new InvalidOperationException("Open saved CemeteryScene outside Play Mode");
        SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    private static void Begin()
    {
        report.Clear();passes=0;failed=false;report.AppendLine("Automated Play Mode with original Rigidbody motors and runtime fixtures; not manual gameplay or online verification.");
        map=UnityEngine.Object.FindAnyObjectByType<CemeteryStructure>();player=UnityEngine.Object.FindAnyObjectByType<LocalPlayerMovement>().gameObject;
        input=new ActorControlFrame{Forward=Vector3.forward};player.GetComponent<SurvivorInput>().ExternalControl=input;body=player.GetComponent<Rigidbody>();
        stack.Clear();stack.Push(Suite());EditorApplication.update+=Tick;Application.logMessageReceived+=Log;
    }
    private static void Log(string text,string trace,LogType type){if(type==LogType.Exception){failed=true;report.AppendLine("FAIL runtime exception: "+text+"\n"+trace);}}
    private static void Check(bool condition,string label)
    {report.AppendLine((condition?"PASS ":"FAIL ")+label);File.WriteAllText("Logs/Cemetery/TraversalChecks.txt",report.ToString());if(!condition)throw new InvalidOperationException(label);passes++;}
    private static IEnumerator Wait(float seconds){double end=Time.timeAsDouble+seconds;while(Time.timeAsDouble<end)yield return null;}
    private static void Place(Vector3 floor)
    {input.Move=Vector2.zero;body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.position=floor+Vector3.up*1.02f;Physics.SyncTransforms();}
    private static IEnumerator Drive(Vector3 floor,string label)
    {
        double end=Time.timeAsDouble+Vector3.Distance(body.position-Vector3.up*1.02f,floor)/1.5f+4;
        Vector3 previous=body.position;double sample=Time.timeAsDouble;bool stuck=false;
        while(Time.timeAsDouble<end)
        {
            Vector3 delta=floor-(body.position-Vector3.up*1.02f);var horizontal=new Vector2(delta.x,delta.z);
            if(horizontal.magnitude<.23f&&Mathf.Abs(delta.y)<.4f)break;
            input.Move=horizontal.normalized;input.Sprint=true;
            if(Time.timeAsDouble-sample>2){if((body.position-previous).sqrMagnitude<.01f){stuck=true;break;}previous=body.position;sample=Time.timeAsDouble;}
            if(body.position.y< -5.5f)break;yield return null;
        }
        input.Move=Vector2.zero;Vector3 actual=body.position-Vector3.up*1.02f;
        Check(!stuck&&Vector2.Distance(new Vector2(actual.x,actual.z),new Vector2(floor.x,floor.z))<.3f&&Mathf.Abs(actual.y-floor.y)<.4f,label+" reached "+actual.ToString("F2"));
    }
    private static IEnumerator Suite()
    {
        yield return Wait(.3f);var animator=player.GetComponentInChildren<Animator>();Check(animator!=null&&animator.isHuman&&!animator.applyRootMotion,"Existing Duelista Humanoid walkthrough visual and no root motion");
        foreach(bool isMonster in new[]{false,true})
        {
            string name=isMonster?"Monster":"Survivor";
            if(isMonster)
            {
                player.SetActive(false);monster=new GameObject("Temporary original monster motor test",typeof(Rigidbody),typeof(CapsuleCollider));
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Monster.prefab");var c=monster.GetComponent<CapsuleCollider>();var s=source.GetComponent<CapsuleCollider>();c.radius=s.radius;c.height=s.height;c.center=s.center;c.sharedMaterial=s.sharedMaterial;
                body=monster.GetComponent<Rigidbody>();body.constraints=RigidbodyConstraints.FreezeRotation;body.mass=source.GetComponent<Rigidbody>().mass;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                monster.AddComponent<MonsterInput>().ExternalControl=input;monster.AddComponent<LocalMonsterStatus>();monster.AddComponent<MonsterMotor>();
                // This fixture has the real motor/capsule, not an Animator or combat rig.
                // Its auto-added presentation adapters require the full character prefab.
                foreach(var component in monster.GetComponents<MonoBehaviour>())if(component is CharacterAudio||component is CharacterEquipment||component is TrapCharacterPresentation)component.enabled=false;
            }
            foreach(var route in map.routes.Where(r=>!r.crouchOnly))
            {
                Place(route.points[0].position);input.Crouch=false;yield return Wait(.15f);
                foreach(var target in route.points.Skip(1))yield return Drive(target.position,name+" / "+route.name+" / "+target.name);
            }
            foreach(var route in map.routes.Where(r=>r.crouchOnly))
            {
                Place(route.points[0].position);input.Crouch=!isMonster;yield return Wait(.15f);
                if(!isMonster)
                {foreach(var target in route.points.Skip(1))yield return Drive(target.position,"Crouched survivor / "+route.name+" / "+target.name);Check(player.GetComponent<LocalCrouch>().IsCrouched,"Crouch posture retained inside shortcut");}
                else
                {input.Move=Vector2.up;yield return Wait(1);input.Move=Vector2.zero;Check(body.position.z<route.points[1].position.z-.25f,"Monster capsule cannot bypass low roof / "+route.name);}
            }
        }
        input.Move=Vector2.zero;if(monster!=null)UnityEngine.Object.DestroyImmediate(monster);monster=null;player.SetActive(true);body=player.GetComponent<Rigidbody>();input.Crouch=false;Place(map.survivorStart.position);yield return Wait(.2f);
        Check(UnityEngine.Object.FindObjectsByType<LocalPlayerMovement>(FindObjectsSortMode.None).Length==1,"Only one walkthrough player remains; no duplicate actors");
        Check(!failed,"No runtime exceptions during traversal");
    }
    private static void Tick()
    {
        try{if(failed)throw new InvalidOperationException("Runtime exception");if(stack.Count==0){Finish();return;}var current=stack.Peek();if(!current.MoveNext())stack.Pop();else if(current.Current is IEnumerator nested)stack.Push(nested);}
        catch(Exception error){failed=true;report.AppendLine("FAIL "+error);Finish();}
    }
    private static void Finish()
    {
        EditorApplication.update-=Tick;Application.logMessageReceived-=Log;report.AppendLine($"TOTAL pass={passes} failed={failed}");File.WriteAllText("Logs/Cemetery/TraversalChecks.txt",report.ToString());
        stack.Clear();if(monster!=null)UnityEngine.Object.DestroyImmediate(monster);monster=null;EditorApplication.isPlaying=false;
    }
}
