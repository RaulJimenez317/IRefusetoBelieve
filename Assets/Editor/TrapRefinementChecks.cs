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

/// <summary>Opt-in physics, rig and radial UI checks. Never saves a scene.</summary>
[InitializeOnLoad]
public static class TrapRefinementChecks
{
    const string Pending="TrapRefinementChecks.Pending";
    static readonly Stack<IEnumerator> stack=new();
    static readonly StringBuilder report=new();
    static GameObject survivor,monster,floor;
    static Rigidbody body;static Mouse mouse;static Keyboard keyboard;
    static readonly Vector3 start=new(0,1.06f,1000);
    static TrapRefinementChecks()
    {
        EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin;}if(s==PlayModeStateChange.ExitingPlayMode)Cleanup();};
        AssemblyReloadEvents.beforeAssemblyReload+=Cleanup;
    }
    [MenuItem("Tools/Trap Refinement/3 Run Play Mode Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve scene edits first");
        EditorSceneManager.OpenScene(MonsterSetup.Scene);SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    static void Begin()
    {
        report.Clear();report.AppendLine("Automated Unity Play Mode: actual soles, physics, rigs, virtual mouse, radial UI; not human playtesting.");
        monster=UnityEngine.Object.FindAnyObjectByType<MonsterMotor>().gameObject;
        survivor=monster.GetComponent<MonsterMotor>().Combat.gameObject;body=survivor.GetComponent<Rigidbody>();
        floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(0,-.1f,1000);floor.transform.localScale=new Vector3(40,.2f,40);
        keyboard=InputSystem.AddDevice<Keyboard>("Trap keys");mouse=InputSystem.AddDevice<Mouse>("Trap mouse");
        foreach(var pair in new[]{(component:(MonoBehaviour)monster.GetComponent<MonsterInput>(),field:"map"),(component:(MonoBehaviour)survivor.GetComponent<SurvivorInput>(),field:"controls")})
        {var map=(InputActionMap)pair.component.GetType().GetField(pair.field,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(pair.component);map.devices=new InputDevice[]{keyboard,mouse};}
        monster.GetComponent<MonsterInput>().enabled=false;survivor.GetComponent<SurvivorInput>().enabled=true;
        monster.GetComponent<Rigidbody>().position=start+Vector3.right*10;body.position=start;Physics.SyncTransforms();
        Camera.main.GetComponent<FollowCamera>().enabled=false;Camera.main.transform.SetPositionAndRotation(start+new Vector3(2,1,-3),Quaternion.LookRotation(new Vector3(-2,-1,3)));
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
        Hold(false);stack.Push(Suite());EditorApplication.update+=Tick;
    }
    static void Check(bool ok,string label){report.AppendLine((ok?"PASS ":"FAIL ")+label);File.WriteAllText("Logs/TrapRefinementChecks.txt",report.ToString());if(!ok)throw new InvalidOperationException(label);}
    static IEnumerator Wait(float seconds){double end=Time.timeAsDouble+seconds;while(Time.timeAsDouble<end)yield return null;}
    static void Hold(bool held)=>InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left,held));
    static BearTrap TrapAt(Vector3 position)=>UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MonsterSetup.Trap),position,Quaternion.identity).GetComponent<BearTrap>();
    static IEnumerator Suite()
    {
        bool Touch(Vector3 a,Vector3 b)=>TrapFootContact.Touches(a,b,Vector3.zero,new Vector2(.095f,.16f),.055f,.045f,.08f);
        Check(Touch(Vector3.zero,Vector3.zero),"central pressure contact accepted");
        Check(!Touch(Vector3.right*.3f,Vector3.right*.3f),"outer jaw/chain proximity cannot capture");
        Check(!Touch(new Vector3(.14f,0,.2f),new Vector3(.14f,0,.2f)),"rounded outside corner rejected");
        Check(!Touch(Vector3.up*.3f,Vector3.up*.3f),"airborne sole rejected");
        Check(Touch(Vector3.left*.2f,Vector3.right*.2f),"short physical step across plate detected");
        Check(!Touch(Vector3.left*2,Vector3.right*2),"teleport across trap is not a footstep");
        Check(Touch(new Vector3(-.18f,.25f,0),new Vector3(.18f,0,0)),"landing sweep checks valid contact-height portion instead of only nearest centre");
        var library=Resources.Load<CombatEquipmentLibrary>("CombatEquipment");
        Check(library.trap!=null&&library.trap.GetComponent<TrapVisualAnimator>()!=null,"catalog retains actual articulated visual reference");
        Check(library.trap.GetComponentsInChildren<MeshFilter>().Sum(m=>m.sharedMesh.triangles.Length/3)==50004,"all original visual triangles retained in three mesh subsets");
        Check(library.trap.GetComponentsInChildren<Collider>().Length==0,"placement preview has no gameplay collider");
        Check(Vector3.Distance(library.trap.transform.localScale,Vector3.one*1.15f)<.001f,"trap visual enlarged uniformly by fifteen percent");
        yield return RunningContacts();
        foreach(string profile in new[]{"Duelista","YoungBoy","police"})
        {
            Hold(false);SurvivorCharacterSetup.ApplyVisual(survivor,profile);body.position=start;body.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return Wait(.4f);
            var actor=survivor.GetComponentInChildren<Animator>();var feet=TrapFootContact.Read(survivor);
            if(profile=="police")Check(survivor.GetComponent<SurvivorAbilities>().TryActivate(),"Police can aim before stepping on trap");
            var trap=TrapAt(new Vector3(feet.left.x-.175f, .03f,feet.left.z+.002f));
            // Start beside the pressure plate while the broad phase trigger still overlaps the body capsule.
            body.position+=Vector3.right*.48f;body.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return Wait(.18f);
            Check(!trap.HasCaptive&&!survivor.GetComponent<LocalPlayerMovement>().IsRestrained,profile+" passing beside the model does not capture the body capsule");
            body.position-=Vector3.right*.48f;body.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return Wait(.25f);
            var restraint=survivor.GetComponent<SurvivorRestraint>();
            var diagnosticFeet=TrapFootContact.Read(survivor);
            Check(restraint!=null&&restraint.IsTrapped&&trap.HasCaptive,profile+" actual foot pressure captures through trigger enter/stay soles="+diagnosticFeet.left.ToString("F3")+" / "+diagnosticFeet.right.ToString("F3")+" plate="+trap.PressurePosition.ToString("F3")+" body="+body.position.ToString("F3")+" ankle="+actor.GetBoneTransform(HumanBodyBones.LeftFoot).position.ToString("F3")+" toes="+actor.GetBoneTransform(HumanBodyBones.LeftToes).position.ToString("F3")+" bottom="+actor.leftFeetBottomHeight+" scale="+actor.transform.lossyScale);
            Check(survivor.GetComponent<LocalCombat>().State.HitsToday==0&&!survivor.GetComponent<SurvivorAbilities>().Aiming,profile+" trap does not deal wounds and cancels aim safely");
            var visual=trap.GetComponentInChildren<TrapVisualAnimator>();var pose=survivor.GetComponent<TrapCharacterPresentation>();var hud=survivor.GetComponent<TrapEscapeHUD>();
            Check(visual!=null&&visual.ClosedFraction>.95f,profile+" jaws visibly close after capture");
            Check(pose!=null&&pose.PoseWeight>.9f&&!actor.applyRootMotion,profile+" procedural recoil active without root motion");
            Check(hud.Visible&&hud.DisplayedFraction<.01f,profile+" radial escape HUD shown with zero progress");
            var anchor=body.position;Vector3 left=actor.GetBoneTransform(HumanBodyBones.LeftFoot).position,right=actor.GetBoneTransform(HumanBodyBones.RightFoot).position;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift,Key.Q,Key.C));yield return Wait(.2f);
            Check(Vector3.Distance(anchor,body.position)<.03f&&!survivor.GetComponent<SurvivorAbilities>().TryActivate(),profile+" movement/crouch/ability remain blocked");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());Hold(true);
            var hips=actor.GetBoneTransform(HumanBodyBones.Hips);Vector3 lastHips=hips.position;float maxStep=0;double until=Time.timeAsDouble+1.1f;
            while(Time.timeAsDouble<until){maxStep=Mathf.Max(maxStep,Vector3.Distance(lastHips,hips.position));lastHips=hips.position;yield return null;}
            Check(maxStep<.14f,profile+" escape effort blends without a sudden crouch jump: "+maxStep);
            Check(restraint.Progress>1&&Mathf.Abs(hud.DisplayedFraction-restraint.Progress/5)<.025f,profile+" ring follows actual five-second progress");
            Check(Vector3.Distance(left,actor.GetBoneTransform(HumanBodyBones.LeftFoot).position)<.12f&&Vector3.Distance(right,actor.GetBoneTransform(HumanBodyBones.RightFoot).position)<.12f,profile+" feet remain grounded during escape pose");
            Check(actor.GetComponentsInChildren<Transform>().All(t=>!float.IsNaN(t.position.x)&&!float.IsNaN(t.rotation.x)),profile+" pose has no invalid transforms");
            if(profile=="Duelista"){yield return Snapshot("Survivor-escape");yield return CheckHUD(hud);}
            Hold(false);yield return Wait(.16f);Check(restraint.Progress==0&&hud.DisplayedFraction==0&&visual.ClosedFraction>.95f,profile+" release resets ring and recloses jaws");
            Hold(true);yield return Wait(4.3f);Check(visual.ClosedFraction<.9f&&restraint.IsTrapped,profile+" jaws progressively open only during final escape effort");
            yield return Wait(.85f);Hold(false);yield return Wait(.25f);
            Check(trap==null&&!restraint.IsTrapped&&!hud.Visible&&pose.PoseWeight==0,profile+" five seconds frees player, removes trap and clears UI/pose");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));yield return Wait(.3f);
            Check(body.linearVelocity.z>.1f&&survivor.GetComponent<SurvivorAbilities>().Allowed,profile+" locomotion and skills recover after release");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Wait(.15f);
        }
        body.position=start+Vector3.left*8;var mob=monster.GetComponent<Rigidbody>();mob.position=start;mob.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return Wait(.3f);
        var abilities=monster.GetComponent<MonsterAbilities>();var presentation=monster.GetComponent<TrapCharacterPresentation>();
        Check(abilities.TryPlaceTrap(),"placement interruption setup");yield return Wait(.4f);
        Check(presentation.PreviewVisible,"visual-only trap visible during placement");monster.GetComponent<LocalMonsterStatus>().Stun(1);yield return Wait(.15f);
        Check(!abilities.IsTrapPlacing&&!presentation.PreviewVisible&&presentation.PoseWeight==0&&abilities.ActiveTraps==0&&abilities.TrapRemaining==0,"stun cancels pose and preview without spawning or spending cooldown");
        yield return Wait(monster.GetComponent<LocalMonsterStatus>().Remaining+.15f);
        Check(abilities.TryPlaceTrap(),"monster starts existing 1.5s placement cast");yield return Wait(.65f);
        Check(abilities.IsTrapPlacing&&abilities.ActiveTraps==0&&presentation.PoseWeight>.9f&&presentation.PreviewVisible,"placement kneel and visual preview precede activation");
        Camera.main.transform.SetPositionAndRotation(start+new Vector3(2,.5f,-3),Quaternion.LookRotation(new Vector3(-2,-.7f,4)));
        yield return Snapshot("Monster-placement");yield return Wait(.9f);
        Check(!abilities.IsTrapPlacing&&abilities.ActiveTraps==1&&abilities.TrapRemaining>17.6f,"actual trap activates after cast with unchanged cooldown");
        yield return Wait(.25f);Check(presentation.PoseWeight==0&&!presentation.PreviewVisible,"monster returns from placement pose and removes preview");
    }
    static IEnumerator RunningContacts()
    {
        foreach(string profile in new[]{"Duelista","YoungBoy","police"})
        {
            SurvivorCharacterSetup.ApplyVisual(survivor,profile);
            for(int side=0;side<4;side++)for(int phase=0;phase<3;phase++)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());Hold(false);var savedConstraints=body.constraints;
                var rotation=Quaternion.Euler(0,side*90,0);var direction=rotation*Vector3.forward;
                Camera.main.transform.rotation=rotation;
                body.position=start-direction*(1.5f+phase*.13f);body.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return Wait(.12f);
                var trapRotation=Quaternion.Euler(0,phase==2?45:0,0);
                var trap=TrapAt(new Vector3(0,.07025f,1000)-trapRotation*new Vector3(.20125f,.04025f,-.0023f));trap.transform.rotation=trapRotation;Physics.SyncTransforms();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));double until=Time.timeAsDouble+1.2;float fastest=0;
                while(Time.timeAsDouble<until&&!trap.HasCaptive){fastest=Mathf.Max(fastest,Vector3.ProjectOnPlane(body.linearVelocity,Vector3.up).magnitude);yield return null;}
                Check(trap.HasCaptive&&fastest>3,profile+" actual sprint approach="+side*90+" trapYaw="+(phase==2?45:0)+" stride="+phase+" speed="+fastest);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Wait(.35f);
                var grounded=TrapFootContact.Read(survivor);
                Check(Mathf.Abs(grounded.left.y)<.025f&&Mathf.Abs(grounded.right.y)<.025f,profile+" both running-stride soles settle on floor side="+side+" phase="+phase+" soles="+grounded.left.y+"/"+grounded.right.y);
                Check((body.constraints&RigidbodyConstraints.FreezePosition)==RigidbodyConstraints.FreezePosition,profile+" restraint physically anchors all position axes");
                if(side==0&&phase==0)
                {
                    var at=body.position;var pusher=GameObject.CreatePrimitive(PrimitiveType.Cube);pusher.transform.position=at-Vector3.forward*1.4f;pusher.transform.localScale=new Vector3(.8f,1.6f,.8f);
                    var pushBody=pusher.AddComponent<Rigidbody>();pushBody.useGravity=false;pushBody.mass=100;pushBody.constraints=RigidbodyConstraints.FreezeRotation;pushBody.linearVelocity=Vector3.forward*5;Physics.SyncTransforms();
                    body.AddForce(Vector3.right*200,ForceMode.Impulse);yield return Wait(.4f);
                    Check(Vector3.Distance(at,body.position)<.005f,profile+" collision and impulse cannot drag trapped root away from grounded feet");UnityEngine.Object.Destroy(pusher);
                    yield return Snapshot(profile+"-running-catch-grounded");
                }
                survivor.GetComponent<SurvivorRestraint>().Release();yield return Wait(.2f);
                Check(body.constraints==savedConstraints,profile+" release restores exact previous Rigidbody constraints");
            }
            // Parallel pass within the broad body trigger, but outside the jaws and shoe allowance.
            Camera.main.transform.rotation=Quaternion.identity;body.position=start+Vector3.right*.7f-Vector3.forward*1.5f;body.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return Wait(.12f);
            var beside=TrapAt(new Vector3(-.20125f,.03f,1000.0023f));InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));yield return Wait(.8f);
            Check(!beside.HasCaptive,profile+" sprint alongside the trap remains safe");InputSystem.QueueStateEvent(keyboard,new KeyboardState());UnityEngine.Object.Destroy(beside.gameObject);yield return Wait(.1f);
        }
        Camera.main.transform.rotation=Quaternion.identity;
    }
    static IEnumerator CheckHUD(TrapEscapeHUD hud)
    {
        var canvas=hud.GetComponentInChildren<Canvas>();var camera=Camera.main;var original=camera.targetTexture;
        foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1440),new Vector2Int(3440,1440)})
        {
            var rt=RenderTexture.GetTemporary(size.x,size.y,24);camera.targetTexture=rt;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.01f;
            try
            {
                yield return null;Canvas.ForceUpdateCanvases();camera.Render();
                bool inside=true;foreach(var text in canvas.GetComponentsInChildren<TMPro.TMP_Text>()){var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);inside&=corners.All(v=>{var p=camera.WorldToViewportPoint(v);return p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1;});inside&=!text.isTextOverflowing;}
                Check(inside&&canvas.GetComponentsInChildren<UnityEngine.UI.Graphic>().All(g=>!g.raycastTarget),"radial UI readable within "+size+" and cannot consume gameplay clicks");
                if(size.x==1920){var active=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,size.x,size.y),0,0);texture.Apply();File.WriteAllBytes("Logs/TrapRefinement/EscapeHUD.png",texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);RenderTexture.active=active;}
            }
            finally{camera.targetTexture=original;canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;RenderTexture.ReleaseTemporary(rt);}
        }
    }
    static IEnumerator Snapshot(string name)
    {
        // Only two focused evidence frames, outside the user's Previews folder.
        yield return Wait(.05f);var camera=Camera.main;var originalPosition=camera.transform.position;var originalRotation=camera.transform.rotation;
        if(name.EndsWith("-running-catch-grounded")){camera.transform.position=body.position+new Vector3(-1.8f,.25f,-2.3f);camera.transform.LookAt(body.position-Vector3.up*.35f);}
        var rt=RenderTexture.GetTemporary(1280,720,24);var previous=camera.targetTexture;var active=RenderTexture.active;
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();Directory.CreateDirectory("Logs/TrapRefinement");File.WriteAllBytes("Logs/TrapRefinement/"+name+".png",texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);}
        finally{camera.targetTexture=previous;camera.transform.SetPositionAndRotation(originalPosition,originalRotation);RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
    }
    static void Tick(){if(!EditorApplication.isPlaying)return;try{if(stack.Count==0){Finish();return;}var current=stack.Peek();if(!current.MoveNext())stack.Pop();else if(current.Current is IEnumerator nested)stack.Push(nested);}catch(Exception ex){report.AppendLine("EXCEPTION "+ex);Finish();}}
    static void Finish(){File.WriteAllText("Logs/TrapRefinementChecks.txt",report.ToString());Debug.Log("Trap refinement checks finished\n"+report);Cleanup();EditorApplication.isPlaying=false;}
    static void Cleanup(){EditorApplication.update-=Tick;stack.Clear();if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);keyboard=null;mouse=null;}
}
