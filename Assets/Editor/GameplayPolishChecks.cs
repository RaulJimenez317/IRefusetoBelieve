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
using TMPro;
using UnityEngine.UI;

/// <summary>Focused opt-in Play Mode checks; no saved scene changes or bulk image export.</summary>
[InitializeOnLoad]
public static class GameplayPolishChecks
{
    private const string Pending="GameplayPolishChecks.Pending";
    private static readonly Stack<IEnumerator> stack=new();
    private static readonly StringBuilder report=new();
    private static LocalSeriesSession session;
    private static MansionPuzzleWorld world;
    private static Keyboard keys;private static Mouse mouse;
    private static GameObject fixture,wall;
    static GameplayPolishChecks()
    {
        EditorApplication.playModeStateChanged+=mode=>{if(mode==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin;}if(mode==PlayModeStateChange.ExitingPlayMode)Cleanup();};
        AssemblyReloadEvents.beforeAssemblyReload+=Cleanup;
    }
    [MenuItem("Tools/Gameplay Polish/3 Run Focused Play Mode Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve scene edits before checks");
        EditorSceneManager.OpenScene("Assets/Scenes/MansionEscapeScene.unity");SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    private static void Begin()
    {
        report.Clear();report.AppendLine("Automated Unity Play Mode: actual input, physics, safe hinges, inventory and rendered UI; not a human walkthrough.");
        session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();keys=InputSystem.AddDevice<Keyboard>("Polish keys");mouse=InputSystem.AddDevice<Mouse>("Polish mouse");
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();stack.Push(Suite());EditorApplication.update+=Tick;
    }
    private static void Check(bool ok,string label)
    {report.AppendLine((ok?"PASS ":"FAIL ")+label);File.WriteAllText("Logs/GameplayPolishChecks.txt",report.ToString());if(!ok)throw new InvalidOperationException(label);}
    private static IEnumerator Wait(float seconds){double end=Time.timeAsDouble+seconds;while(Time.timeAsDouble<end)yield return null;}
    private static void Right(bool held)=>InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right,held));
    private static IEnumerator CameraChecks()
    {
        var body=world.player.GetComponent<Rigidbody>();Vector3 original=body.position;
        var camera=Camera.main;var follow=camera.GetComponent<FollowCamera>();var input=world.player.GetComponent<SurvivorInput>();
        var controls=(InputActionMap)typeof(SurvivorInput).GetField("controls",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(input);controls.devices=new InputDevice[]{keys,mouse};
        var pivot=(Transform)new SerializedObject(follow).FindProperty("posturePivot").objectReferenceValue;
        fixture=GameObject.CreatePrimitive(PrimitiveType.Cube);fixture.transform.position=new Vector3(0,-.1f,1000);fixture.transform.localScale=new Vector3(40,.2f,40);
        foreach(string character in new[]{"Duelista","YoungBoy","police"})
        {
            SurvivorCharacterSetup.ApplyVisual(world.player.gameObject,character);body.position=new Vector3(0,1.06f,1000);body.linearVelocity=Vector3.zero;Physics.SyncTransforms();
            follow.enabled=false;camera.transform.rotation=Quaternion.identity;follow.enabled=true;Right(false);yield return Wait(.3f);
            float normal=camera.fieldOfView;var ability=world.player.GetComponent<SurvivorAbilities>();
            Right(true);yield return Wait(.4f);
            Check(input.ShoulderHeld && follow.ShoulderActive && !ability.Aiming && ability.State.Uses==0,character+" right hold inspects without activating ability");
            Check(camera.fieldOfView<normal-.5f && Vector3.Distance(camera.transform.position,pivot.position)<2.8f,character+" closer shoulder camera without distortion");
            Right(false);yield return Wait(.55f);
            Check(!follow.ShoulderActive && Mathf.Abs(camera.fieldOfView-normal)<.25f,character+" right release restores camera");
            if(character=="police")
            {
                Right(true);yield return Wait(.15f);Check(ability.TryActivate(),"Police Q draws during inspection");Right(false);yield return Wait(.4f);
                Check(ability.Aiming && follow.ShoulderActive && Mathf.Abs(camera.fieldOfView-55)<.3f,"right release cannot cancel Police Q aim");
                Right(true);yield return Wait(.1f);Check(ability.TryActivate(),"Police Q cancels while right held");yield return Wait(.35f);
                Check(!ability.Aiming && follow.ShoulderActive && camera.fieldOfView>57.5f,"right hold remains inspection after Q cancel");
                Right(false);yield return Wait(.5f);Check(!follow.ShoulderActive && ability.State.Uses==0 && ability.State.Remaining(Time.timeAsDouble)==0,"inspection and aim cancellation do not fire or consume cooldown");
            }
            Right(true);yield return Wait(.2f);input.enabled=false;yield return Wait(.3f);Check(!follow.ShoulderActive,character+" modal input disable clears inspection");Right(false);input.enabled=true;yield return Wait(.1f);
        }
        wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(0,2,998.7f);wall.transform.localScale=new Vector3(5,4,.1f);Physics.SyncTransforms();Right(true);yield return Wait(.3f);
        Check(camera.transform.position.z>wall.transform.position.z+.1f && !Physics.CheckSphere(camera.transform.position,.15f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"right shoulder sweep cannot cross an obstruction");
        Right(false);UnityEngine.Object.DestroyImmediate(wall);wall=null;UnityEngine.Object.DestroyImmediate(fixture);fixture=null;
        SurvivorCharacterSetup.ApplyVisual(world.player.gameObject,"Duelista");body.position=original;body.linearVelocity=Vector3.zero;Physics.SyncTransforms();follow.Bind(world.player.transform,pivot);yield return Wait(.3f);
    }
    private static MansionPuzzleTarget Item(MansionPuzzleState.Item item)=>world.Pickups.Single(p=>p.item==item);
    private static IEnumerator Approach(MansionPuzzleTarget target,Vector3 offset=default)
    {
        var point=world.points.FirstOrDefault(p=>p.Occupant==target);
        Transform approach=point!=null?point.approach:target.approach!=null?target.approach:target.GetComponentInParent<MansionSafePresentation>()?.GetComponent<MansionPuzzleTarget>().approach;
        if(approach==null)throw new InvalidOperationException("Missing approach: "+target.label);
        var body=world.player.GetComponent<Rigidbody>();var capsule=world.player.GetComponent<CapsuleCollider>();
        body.position=approach.position+offset+Vector3.up*(capsule.height*.5f-capsule.center.y+.06f);body.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return Wait(.1f);
    }
    private static IEnumerator Suite()
    {
        Check(session.Advance()&&session.Advance()&&session.Advance(),"local roles and first round initialize");world=session.Puzzles;
        Check(world!=null&&world.Ready&&world.points.Length==52,"all 52 real spawn points pass initialization");
        while(!world.combat.CanSurvivorAct)yield return null;
        session.Observe(session.State.SurvivorPlayer);yield return Wait(.1f);
        yield return CameraChecks();
        yield return Approach(Item(MansionPuzzleState.Item.Key1));Check(world.TryUse(Item(MansionPuzzleState.Item.Key1)),"collect first key normally");
        foreach(var safe in world.mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.Safe).OrderBy(t=>t.index))
        {
            var presentation=safe.GetComponent<MansionSafePresentation>();var reward=safe.content.GetComponent<MansionPuzzleTarget>();
            Check(presentation!=null&&presentation.rewardShelf!=null&&presentation.doorParts.All(t=>t.parent==presentation.hinge),"safe "+safe.index+" actual door, handle and rivets bind to the physical hinge");
            yield return Approach(safe);Vector3 playerBefore=world.player.GetComponent<Rigidbody>().position;Vector3 pivot=presentation.hinge.position;var closed=presentation.hinge.localRotation;
            Check(!reward.gameObject.activeInHierarchy && world.TryUse(safe),"safe "+safe.index+" unlocks once and starts opening");
            Check(!world.State.Has(safe.index==0?MansionPuzzleState.Item.Key1:MansionPuzzleState.Item.Key2)&&!world.TryUse(safe),"safe key consumed once without duplicating reward");
            yield return Wait(.25f);
            Check(presentation.IsOpening&&presentation.OpenFraction>0&&presentation.OpenFraction<1&&Vector3.Distance(pivot,presentation.hinge.position)<.001f&&Quaternion.Angle(closed,presentation.hinge.localRotation)>1,"safe opens progressively around stationary side hinge");
            yield return Wait(.6f);Physics.SyncTransforms();
            Check(!presentation.IsOpening&&presentation.OpenFraction==1&&reward.gameObject.activeInHierarchy,"reward becomes available after full opening");
            var playerAfter=world.player.GetComponent<Rigidbody>().position;
            Check(Mathf.Abs(playerAfter.y-playerBefore.y)<.2f&&Vector3.ProjectOnPlane(playerAfter-playerBefore,Vector3.up).magnitude<.65f,"opening safe does not launch or trap the player; displacement="+(playerAfter-playerBefore));
            Check(MansionWalkability.Clear(safe.approach.position),"open safe door does not block existing approach");
            Check(Physics.Raycast(reward.transform.position+Vector3.up*.02f,Vector3.down,out var support,.15f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&support.collider==presentation.rewardShelf,"key rests on real interior shelf");
            foreach(var offset in new[]{Vector3.zero,Vector3.left*.25f,Vector3.right*.25f,Vector3.forward*.3f})
            {
                yield return Approach(reward,offset);
                if(!world.Reach(reward))
                {
                    var capsule=world.player.GetComponent<CapsuleCollider>();
                    foreach(var sampleOrigin in new[]{world.player.transform.position+Vector3.up*.25f,world.player.transform.TransformPoint(capsule.center+Vector3.up*(capsule.height*.5f-.15f))})
                        report.AppendLine("DIAG player="+world.player.transform.position.ToString("F3")+" origin="+sampleOrigin.ToString("F3")+" point="+reward.Point.ToString("F3")+" distance="+Vector3.Distance(sampleOrigin,reward.Point)+" hits="+string.Join(",",Physics.RaycastAll(sampleOrigin,(reward.Point-sampleOrigin).normalized,Vector3.Distance(sampleOrigin,reward.Point),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Select(h=>h.collider.name+" "+h.point.ToString("F3"))));
                }
                Check(world.Reach(reward),"safe "+safe.index+" key reachable from offset "+offset);
            }
            yield return Approach(reward);
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.C));yield return Wait(.15f);
            Check(world.player.GetComponent<LocalCrouch>().IsCrouched&&world.Reach(reward),"safe key remains reachable from actual crouched eye height");
            InputSystem.QueueStateEvent(keys,new KeyboardState());yield return Wait(.15f);
            Vector3 origin=world.player.transform.position+Vector3.up*.25f;
            wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=(origin+reward.Point)*.5f;wall.transform.localScale=new Vector3(2,3,.15f);Physics.SyncTransforms();
            Check(!world.Reach(reward),"reward cannot be collected through external wall");UnityEngine.Object.DestroyImmediate(wall);wall=null;
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.E));yield return Wait(.1f);InputSystem.QueueStateEvent(keys,new KeyboardState());yield return Wait(.05f);
            Check(world.State.Has(reward.item)&&!reward.gameObject.activeSelf,"one E press collects safe "+safe.index+" key from front");
        }
        var note=Item(MansionPuzzleState.Item.CodeNote);yield return Approach(note);Check(world.TryUse(note),"collect code note");yield return Wait(.1f);
        var details=GameObject.Find("Selected item details").GetComponent<TMP_Text>();var context=GameObject.Find("Context").GetComponent<TMP_Text>();
        Check(details.text.Contains(world.State.Code)&&details.color==Color.white&&!context.text.Contains(world.State.Code),"white code and purpose above inventory, not central prompt");
        var frames=GameObject.Find("Inventory slot 0").GetComponent<RectTransform>();
        Check(details.rectTransform.anchorMin==new Vector2(1,0)&&details.rectTransform.anchoredPosition.y-details.rectTransform.sizeDelta.y*.5f>frames.anchoredPosition.y+frames.sizeDelta.y*.5f,"details sit immediately above lower-right inventory");
        var color=note.GetComponentInChildren<Renderer>(true).sharedMaterial.GetColor("_BaseColor");Check(color.r>color.g*1.5f&&color.r>color.b*1.5f,"code paper has distinct muted red tint");
        yield return ResponsiveChecks();
        int keySlot=Enumerable.Range(0,3).First(i=>world.State.Slot(i)==MansionPuzzleState.Item.Key3);world.SelectSlot(keySlot);yield return null;
        Check(!details.text.Contains(world.State.Code)&&details.text.Contains("Desbloquea"),"selected final key displays its purpose without leaking note code");
        Check(world.State.SafeOpened(0)&&world.State.SafeOpened(1)&&world.State.Has(MansionPuzzleState.Item.Key3)&&world.State.Count<=3,"original two-safe progression and three-slot inventory preserved");
    }
    private static IEnumerator ResponsiveChecks()
    {
        var canvas=MansionRoundUI.Instance.GetComponentInChildren<Canvas>();var camera=Camera.main;
        var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;float plane=canvas.planeDistance;var original=camera.targetTexture;
        foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1440),new Vector2Int(3440,1440)})
        {
            var rt=new RenderTexture(size.x,size.y,24);camera.targetTexture=rt;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.001f;
            yield return null;Canvas.ForceUpdateCanvases();camera.Render();
            var labels=canvas.GetComponentsInChildren<TMP_Text>().Where(t=>t.gameObject.activeInHierarchy).ToArray();foreach(var t in labels)t.ForceMeshUpdate();
            Check(labels.All(t=>!t.isTextOverflowing),"HUD text fits "+size);
            Check(labels.All(t=>{var corners=new Vector3[4];t.rectTransform.GetWorldCorners(corners);return corners.All(c=>{var p=RectTransformUtility.WorldToScreenPoint(camera,c);return p.x>=-1&&p.x<=size.x+1&&p.y>=-1&&p.y<=size.y+1;});}),"HUD labels inside viewport "+size);
            camera.targetTexture=original;rt.Release();UnityEngine.Object.Destroy(rt);
        }
        canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=plane;
    }
    private static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{if(stack.Count==0){Finish();return;}var e=stack.Peek();if(!e.MoveNext())stack.Pop();else if(e.Current is IEnumerator child)stack.Push(child);}
        catch(Exception error){report.AppendLine("EXCEPTION "+error);File.WriteAllText("Logs/GameplayPolishChecks.txt",report.ToString());Finish();}
    }
    private static void Finish(){File.WriteAllText("Logs/GameplayPolishChecks.txt",report.ToString());Cleanup();EditorApplication.isPlaying=false;}
    private static void Cleanup()
    {
        EditorApplication.update-=Tick;stack.Clear();if(keys!=null&&keys.added)InputSystem.RemoveDevice(keys);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);keys=null;mouse=null;
        if(fixture!=null)UnityEngine.Object.DestroyImmediate(fixture);if(wall!=null)UnityEngine.Object.DestroyImmediate(wall);fixture=wall=null;
    }
}
