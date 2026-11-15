using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

/// <summary>Render-target verification, including sizes larger than the physical monitor.</summary>
[InitializeOnLoad]
public static class OnlineMapLobbyChecks
{
    const string Pending="TwoMaps.Lobby.Pending";
    static IEnumerator routine;
    static readonly StringBuilder report=new();
    static OnlineMapLobbyChecks()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false))
            {SessionState.SetBool(Pending,false);EditorApplication.delayCall+=()=>{report.Clear();routine=Suite();EditorApplication.update+=Tick;};}
            if(state==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;
        };
    }
    [MenuItem("Tools/Online/9 Verify Map Lobby At Four Resolutions")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Save scene work first");
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenuScene.unity");SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    static void Check(bool ok,string message)
    {report.AppendLine((ok?"PASS ":"FAIL ")+message);File.WriteAllText("Logs/TwoMaps/LobbyLayouts.txt",report.ToString());if(!ok)throw new InvalidOperationException(message);}
    static IEnumerator Suite()
    {
        foreach(int rounds in new[]{2,3})foreach(int winner in new[]{1,2})foreach(int survivor in new[]{1,2})
        {
            var state=new SeriesState();state.Begin();state.AssignRoles(survivor);state.StartRound();
            Check(MansionRoundUI.SeriesWinnerMessage(state,seat=>seat==1?"Alicia":"Bruno")=="","No invented winner before series ends");
            state.CompleteRound(1,state.RoleOf(winner));state.Continue();state.Continue();state.StartRound();
            state.CompleteRound(2,state.RoleOf(rounds==2?winner:3-winner));
            if(rounds==3){state.Continue();state.AssignRoles(3-survivor);state.StartRound();state.CompleteRound(3,state.RoleOf(winner));}
            string expected="GANADOR DE LA SERIE\n"+(winner==1?"Alicia":"Bruno");
            Check(MansionRoundUI.SeriesWinnerMessage(state,seat=>seat==1?"Alicia":"Bruno")==expected,"Winner after "+rounds+" rounds uses identity, independent from role "+survivor);
            state.Continue();Check(state.Current==SeriesState.Phase.FinalResult&&MansionRoundUI.SeriesWinnerMessage(state,seat=>seat==1?"Alicia":"Bruno")==expected,"Final phase preserves winner message");
            state.Restart();Check(MansionRoundUI.SeriesWinnerMessage(state,seat=>"name")=="","Restart clears winner announcement");
        }
        var session=OnlineSessionController.Open();yield return null;yield return null;
        var canvas=session.GetComponentsInChildren<Canvas>().Single(c=>c.name=="Online lobby and preparation");
        var lobby=session.GetComponent<OnlineLobbyView>();
        Check(!lobby.ChoosingMap&&session.Runner==null,"Initial form has no room or map choice");
        var cards=canvas.GetComponentsInChildren<Button>(true).Where(b=>b.name.StartsWith("Map ")).ToArray();
        Check(cards.Length==3&&cards.All(b=>!b.gameObject.activeInHierarchy),"Maps remain hidden until Create");
        Directory.CreateDirectory("Logs/UIPolish");
        var mouse=InputSystem.AddDevice<Mouse>("Lobby pointer verification");var keyboard=InputSystem.AddDevice<Keyboard>("Lobby typing verification");
        try
        {
            foreach(var field in canvas.GetComponentsInChildren<TMP_InputField>())
            {
                string original=field.text;
                for(int click=0;click<2;click++)
                {
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                    var pos=(Vector2)field.GetComponent<RectTransform>().position;
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=pos});var wait=Delay(.08f);while(wait.MoveNext())yield return wait.Current;
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=pos}.WithButton(MouseButton.Left,true));wait=Delay(.08f);while(wait.MoveNext())yield return wait.Current;
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=pos});wait=Delay(.1f);while(wait.MoveNext())yield return wait.Current;
                    Check(field.isFocused,"Mouse click activates typing "+field.name+" repeat="+click);
                    Canvas.ForceUpdateCanvases();
                    Check(field.GetComponentsInChildren<CanvasRenderer>(true).Any(r=>r.name=="Caret"&&r.GetMesh()!=null&&r.GetMesh().vertexCount>0),"Visible real caret mesh "+field.name);
                    field.ProcessEvent(new Event{type=EventType.KeyDown,keyCode=KeyCode.Z,character='Z'});wait=Delay(.1f);while(wait.MoveNext())yield return wait.Current;
                    Check(field.text.Contains("Z"),"TMP keyboard event accepted "+field.name);field.text=original;
                }
            }
        }
        finally{InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keyboard);}
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        var camera=new GameObject("Temporary lobby render camera").AddComponent<Camera>();camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
        Check(canvas.transform.Find("Online preparation panel").GetComponent<RectTransform>().sizeDelta.y==560,"Initial form no longer reserves map gallery space");
        var initial=RenderStage(canvas,camera,"LobbyForm");while(initial.MoveNext())yield return initial.Current;
        canvas.GetComponentsInChildren<Button>().Single(b=>b.name=="CREAR SALA").onClick.Invoke();yield return null;yield return null;
        Check(lobby.ChoosingMap&&session.Runner==null,"Create opens chooser without connecting");
        Check(cards.All(b=>b.gameObject.activeInHierarchy&&b.interactable),"All three choices are available");
        foreach(var image in canvas.GetComponentsInChildren<Image>().Where(i=>i.name=="Map preview"))Check(image.transform.parent.name=="Map 2"||image.sprite!=null&&image.preserveAspect,"Actual Sprite with preserved aspect "+image.transform.parent.name);
        var chooser=RenderStage(canvas,camera,"MapChoice");while(chooser.MoveNext())yield return chooser.Current;
        canvas.GetComponentsInChildren<Button>().Single(b=>b.name=="CANCELAR / ABANDONAR").onClick.Invoke();yield return null;yield return null;
        Check(!lobby.ChoosingMap&&cards.All(b=>!b.gameObject.activeInHierarchy),"Cancel returns to form and keeps maps hidden");
        Check(session.Runner==null,"Cancelling chooser leaves no Runner or room");Check(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject?.name=="CREAR SALA","Cancel restores keyboard focus to Create");report.AppendLine("TOTAL "+report.ToString().Split('\n').Count(s=>s.StartsWith("PASS "))+" PASS");File.WriteAllText("Logs/TwoMaps/LobbyLayouts.txt",report.ToString());
    }
    static IEnumerator RenderStage(Canvas canvas,Camera camera,string stage)
    {
        foreach(var pair in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1440),new Vector2Int(3440,1440)})
        {
            var rt=new RenderTexture(pair.x,pair.y,24);camera.targetTexture=rt;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.001f;
            yield return null;Canvas.ForceUpdateCanvases();camera.Render();
            Check(Mathf.Abs(canvas.scaleFactor-Mathf.Min(pair.x/1280f,pair.y/720f))<.015f,"Canvas scales to actual target "+pair);
            foreach(var text in canvas.GetComponentsInChildren<TMP_Text>().Where(t=>t.isActiveAndEnabled))
            {text.ForceMeshUpdate();Check(!text.isTextOverflowing,"Legible text fits "+pair+" "+text.text);}
            foreach(var button in canvas.GetComponentsInChildren<Button>().Where(b=>b.isActiveAndEnabled))
            {
                var corners=new Vector3[4];button.GetComponent<RectTransform>().GetWorldCorners(corners);
                Check(corners.All(c=>{var p=RectTransformUtility.WorldToScreenPoint(camera,c);return p.x>=-1&&p.x<=pair.x+1&&p.y>=-1&&p.y<=pair.y+1;}),"Button inside target "+pair+" "+button.name);
            }
            var previous=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(pair.x,pair.y,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,pair.x,pair.y),0,0);texture.Apply();
            File.WriteAllBytes("Logs/UIPolish/"+stage+"-"+pair.x+"x"+pair.y+".png",texture.EncodeToPNG());RenderTexture.active=previous;Object.Destroy(texture);camera.targetTexture=null;rt.Release();Object.Destroy(rt);
        }
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;
    }
    static IEnumerator Delay(float seconds){double end=Time.unscaledTimeAsDouble+seconds;while(Time.unscaledTimeAsDouble<end)yield return null;}
    static void Tick()
    {
        try {if(routine.MoveNext())return;}
        catch(Exception e){report.AppendLine("FAIL "+e);File.WriteAllText("Logs/TwoMaps/LobbyLayouts.txt",report.ToString());}
        EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
    }
}
