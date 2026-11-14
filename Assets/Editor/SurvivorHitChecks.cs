using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Valid attacks, actual Animator state/clip and final skeleton pose, using temporary runtime actors.</summary>
[InitializeOnLoad]
public static class SurvivorHitChecks
{
    private const string Pending="SurvivorHitChecks.Pending";
    private static readonly Stack<IEnumerator> stack=new();
    private static readonly StringBuilder report=new();
    private static GameObject template,player,floor;
    private static Transform monster;
    private static Vector3 oldMonster;
    private static LocalCombat combat;
    private static Animator animator;
    private static SurvivorAbilities ability;
    private static int events;
    static SurvivorHitChecks()
    {
        EditorApplication.playModeStateChanged+=mode=>
        {
            if(mode==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false)) { SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin; }
            if(mode==PlayModeStateChange.ExitingPlayMode)Cleanup();
        };
    }
    [MenuItem("Tools/Survivor Animation/Run Valid Hit Reaction Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve scene work and exit Play Mode");
        EditorSceneManager.OpenScene("Assets/Scenes/SurvivorAbilitiesTestScene.unity");SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    private static void Check(bool ok,string label)
    {report.AppendLine((ok?"PASS ":"FAIL ")+label);File.WriteAllText("Logs/SurvivorHitChecks.txt",report.ToString());if(!ok)throw new InvalidOperationException(label);}
    private static IEnumerator Wait(float seconds){double end=Time.timeAsDouble+seconds;while(Time.timeAsDouble<end)yield return null;}
    private static void Begin()
    {
        report.Clear();report.AppendLine("Automated Play Mode; real combat, Animator transitions and rendered bones. Not manual gameplay.");
        template=UnityEngine.Object.FindAnyObjectByType<LocalPlayerMovement>().gameObject;
        monster=(Transform)new SerializedObject(template.GetComponent<LocalCombat>()).FindProperty("monster").objectReferenceValue;oldMonster=monster.position;
        template.SetActive(false);floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(0,-.1f,1000);floor.transform.localScale=new Vector3(30,.2f,30);
        stack.Push(Suite());EditorApplication.update+=Tick;
    }
    private static IEnumerator SampleHit(string label)
    {
        yield return Wait(.06f);int layer=animator.GetLayerIndex("Abilities");
        var pose=new SurvivorPoseSample(animator);float time=animator.GetCurrentAnimatorStateInfo(layer).normalizedTime;
        Check(animator.GetCurrentAnimatorStateInfo(layer).IsName("Hit") && animator.GetCurrentAnimatorClipInfo(layer).Any(c=>c.clip==ability.AnimationSet.hit)
            && animator.GetLayerWeight(layer)>.99f,label+" actual Hit state, own clip and override weight");
        double end=Time.timeAsDouble+Mathf.Min(.25f,ability.AnimationSet.hit.length*.3f);
        while(Time.timeAsDouble<end){pose.Capture();yield return null;}
        Check(pose.Moving && animator.GetCurrentAnimatorStateInfo(layer).normalizedTime>time && !animator.applyRootMotion,label+" final skeleton moves and clip advances without root motion");
    }
    private static IEnumerator SampleDeath(string label)
    {
        yield return Wait(.08f);int layer=animator.GetLayerIndex("Abilities");
        Check(animator.GetCurrentAnimatorStateInfo(layer).IsName("Death")&&animator.GetCurrentAnimatorClipInfo(layer).Any(c=>c.clip==ability.AnimationSet.death)&&animator.GetLayerWeight(layer)>.99f,label+" actual own Death clip overrides hit and abilities");
        Check(!combat.State.ShowingDayCard(Time.timeAsDouble)&&combat.State.CaptureVisualRemaining(Time.timeAsDouble)>=ability.AnimationSet.death.length-.2,label+" death has enough authority time before day card");
        var pose=new SurvivorPoseSample(animator);var start=player.GetComponent<Rigidbody>().position;bool stayed=true;
        while(combat.State.CaptureVisualRemaining(Time.timeAsDouble)>.04)
        {stayed&=animator.GetCurrentAnimatorStateInfo(layer).IsName("Death")&&!combat.State.ShowingDayCard(Time.timeAsDouble);pose.Capture();yield return null;}
        Check(stayed&&pose.Moving&&pose.Finite&&animator.GetCurrentAnimatorStateInfo(layer).normalizedTime>=.95f,label+" rendered joints move and full death completes before card");
        var capsule=player.GetComponent<CapsuleCollider>();float floorY=player.GetComponent<Rigidbody>().position.y+capsule.center.y-capsule.height*.5f;
        float hipsY=animator.GetBoneTransform(HumanBodyBones.Hips).position.y;
        Check(hipsY-floorY<.5f&&hipsY-floorY>.05f,label+" fallen hips stay near actual floor instead of floating at standing height: "+(hipsY-floorY).ToString("0.000"));
        yield return SnapshotGroundedDeath(label);
        Check(!animator.applyRootMotion&&Vector3.ProjectOnPlane(player.GetComponent<Rigidbody>().position-start,Vector3.up).magnitude<.03f&&player.GetComponent<LocalPlayerMovement>().MovementLocked,label+" death cannot move physics or restore controls");
        while(!combat.State.ShowingDayCard(Time.timeAsDouble))yield return null;
        Check(combat.State.Day==1&&combat.State.Transitioning&&animator.GetCurrentAnimatorStateInfo(layer).IsName("Death"),label+" card holds final death pose without resetting day early");
        while(combat.State.Transitioning)yield return null;yield return Wait(.15f);
    }
    private static IEnumerator SnapshotGroundedDeath(string label)
    {
        if(!GameplayVerificationMedia.SaveScreenshots)yield break;
        Directory.CreateDirectory("Docs/UI/Previews");
        float scale=Time.timeScale;Time.timeScale=0;var camera=Camera.main;var follow=camera.GetComponent<FollowCamera>();bool enabled=follow!=null&&follow.enabled;if(follow!=null)follow.enabled=false;
        var position=camera.transform.position;var rotation=camera.transform.rotation;var target=camera.targetTexture;
        var focus=player.GetComponent<Rigidbody>().position-Vector3.up*.7f;camera.transform.position=focus+new Vector3(3,1.6f,-3.4f);camera.transform.LookAt(focus);
        var rt=new RenderTexture(1920,1080,24);camera.targetTexture=rt;yield return null;camera.Render();var active=RenderTexture.active;RenderTexture.active=rt;
        var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();
        File.WriteAllBytes("Docs/UI/Previews/GroundedDeath-"+label.Split(' ')[0]+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff")+".png",image.EncodeToPNG());
        RenderTexture.active=active;camera.targetTexture=target;rt.Release();UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(rt);camera.transform.SetPositionAndRotation(position,rotation);if(follow!=null)follow.enabled=enabled;Time.timeScale=scale;
    }
    private static IEnumerator Suite()
    {
        foreach(string name in new[]{"Duelista","YoungBoy","police"})
        {
            player=UnityEngine.Object.Instantiate(template);if(name!="Duelista")SurvivorCharacterSetup.ApplyVisual(player,name);
            var body=player.GetComponent<Rigidbody>();body.position=new Vector3(0,1.06f,1000);player.SetActive(true);
            combat=player.GetComponent<LocalCombat>();animator=player.GetComponentInChildren<Animator>();ability=player.GetComponent<SurvivorAbilities>();events=0;
            combat.HitReceived+=()=>events++;yield return Wait(.2f);
            monster.position=body.position+Vector3.forward*10;Physics.SyncTransforms();combat.TryAttack(false);
            Check(events==0,name+" miss produces no hit presentation");yield return Wait(1.1f);
            Check(ability.TryActivate(),name+" ability starts before valid hit");
            monster.position=body.position+Vector3.forward*1.2f;Physics.SyncTransforms();combat.TryAttack(false);
            if(name=="YoungBoy")
            {
                Check(events==0&&combat.State.HitsToday==0,"Dodge prevents damage and Hit reaction during the authorized defense animation");
                while(ability.Presenting)yield return null;
                yield return Wait(1.1f);
                monster.position=body.position+Vector3.forward*1.2f;Physics.SyncTransforms();combat.TryAttack(false);
            }
            Check(events==1 && combat.State.HitsToday==1 && combat.State.Wounded && player.GetComponent<LocalPlayerMovement>().SpeedMultiplier==.8f,name+" valid hit recorded immediately with existing 80 percent speed");
            yield return SampleHit(name+" first impact");
            combat.TryAttack(false);Check(events==1,name+" repeated attack cannot restart reaction");
            double limit=Time.timeAsDouble+ability.AnimationSet.hit.length+1;
            while(player.GetComponent<SurvivorAbilityPresentation>().ReactingToHit && Time.timeAsDouble<limit)yield return null;
            yield return Wait(.15f);
            Check(animator.GetLayerWeight(animator.GetLayerIndex("Abilities"))<.001f && animator.GetCurrentAnimatorStateInfo(0).IsName("Injured Idle"),name+" hit releases layer and returns to injured locomotion without resuming old ability");
            yield return Wait(1.4f);monster.position=body.position+Vector3.forward*1.2f;Physics.SyncTransforms();combat.TryAttack(false);
            Check(events==2 && combat.State.Captures==1 && combat.State.Transitioning,name+" second valid hit preserves immediate capture rules");
            yield return SampleDeath(name+" capture");
            Check(combat.State.Day==2 && combat.State.HitsToday==0 && !combat.State.Wounded && !player.GetComponent<SurvivorAbilityPresentation>().ReactingToHit
                && animator.GetLayerWeight(animator.GetLayerIndex("Abilities"))<.001f,name+" Day 2 cancels old hit and restores normal mobility");
            if(name=="Duelista")
            {
                ability.Configure(SurvivorAbilityState.Kind.Parry,ability.AnimationSet);Check(ability.TryActivate(),"Parry activation after capture");
                yield return Wait(.06f);
                Check(animator.GetCurrentAnimatorStateInfo(animator.GetLayerIndex("Abilities")).IsName("Parry"),"Fresh ability presentation is not suppressed by previous hit/configuration");
                monster.position=body.position+Vector3.forward*1.2f;Physics.SyncTransforms();combat.TryAttack(true);
                Check(events==2 && combat.State.HitsToday==0 && combat.MonsterStatus.IsStunned,"Successful parry emits no valid hit notification and still stuns monster");
            }
            UnityEngine.Object.DestroyImmediate(player);player=null;yield return null;
        }
    }
    private static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{if(stack.Count==0){Finish();return;}var current=stack.Peek();if(!current.MoveNext())stack.Pop();else if(current.Current is IEnumerator nested)stack.Push(nested);}
        catch(Exception error){report.AppendLine("EXCEPTION "+error);Finish();}
    }
    private static void Finish(){File.WriteAllText("Logs/SurvivorHitChecks.txt",report.ToString());Debug.Log(report);Cleanup();EditorApplication.isPlaying=false;}
    private static void Cleanup()
    {
        EditorApplication.update-=Tick;stack.Clear();if(player!=null)UnityEngine.Object.DestroyImmediate(player);if(floor!=null)UnityEngine.Object.DestroyImmediate(floor);
        if(monster!=null)monster.position=oldMonster;if(template!=null)template.SetActive(true);player=null;floor=null;
    }
}
