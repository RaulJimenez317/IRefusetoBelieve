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
        var session=OnlineSessionController.Open();yield return null;yield return null;
        var canvas=session.GetComponentsInChildren<Canvas>().Single(c=>c.name=="Online lobby and preparation");
        var lobby=session.GetComponent<OnlineLobbyView>();
        Check(!lobby.ChoosingMap&&session.Runner==null,"Initial form has no room or map choice");
        var cards=canvas.GetComponentsInChildren<Button>(true).Where(b=>b.name.StartsWith("Map ")).ToArray();
        Check(cards.Length==3&&cards.All(b=>!b.gameObject.activeInHierarchy),"Maps remain hidden until Create");
        canvas.GetComponentsInChildren<Button>().Single(b=>b.name=="CREAR SALA").onClick.Invoke();yield return null;yield return null;
        Check(lobby.ChoosingMap&&session.Runner==null,"Create opens chooser without connecting");
        Check(cards.All(b=>b.gameObject.activeInHierarchy&&b.interactable),"All three choices are available");
        foreach(var image in canvas.GetComponentsInChildren<Image>().Where(i=>i.name=="Map preview"))Check(image.transform.parent.name=="Map 2"||image.sprite!=null&&image.preserveAspect,"Actual Sprite with preserved aspect "+image.transform.parent.name);
        var camera=new GameObject("Temporary lobby render camera").AddComponent<Camera>();camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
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
            File.WriteAllBytes("Logs/TwoMaps/Lobby-"+pair.x+"x"+pair.y+".png",texture.EncodeToPNG());RenderTexture.active=previous;Object.Destroy(texture);camera.targetTexture=null;rt.Release();Object.Destroy(rt);
        }
        canvas.GetComponentsInChildren<Button>().Single(b=>b.name=="CANCELAR / ABANDONAR").onClick.Invoke();yield return null;yield return null;
        Check(!lobby.ChoosingMap&&cards.All(b=>!b.gameObject.activeInHierarchy),"Cancel returns to form and keeps maps hidden");
        Check(session.Runner==null,"Cancelling chooser leaves no Runner or room");Check(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject?.name=="CREAR SALA","Cancel restores keyboard focus to Create");report.AppendLine("TOTAL "+report.ToString().Split('\n').Count(s=>s.StartsWith("PASS "))+" PASS");File.WriteAllText("Logs/TwoMaps/LobbyLayouts.txt",report.ToString());
    }
    static void Tick()
    {
        try {if(routine.MoveNext())return;}
        catch(Exception e){report.AppendLine("FAIL "+e);File.WriteAllText("Logs/TwoMaps/LobbyLayouts.txt",report.ToString());}
        EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
    }
}
