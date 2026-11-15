#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Explicit opt-in visual/layout check. No production boot or session side effects.</summary>
public sealed class OnlineMapLobbyProbe : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {if(OnlineDiagnostics.Argument("--mapLobbyProbe","")!="")new GameObject("Map lobby visual verification").AddComponent<OnlineMapLobbyProbe>();}
    IEnumerator DisplayModes()
    {
        var keys=new[]{"irtb.fullscreen","irtb.windowWidth","irtb.windowHeight"};
        var existed=keys.Select(PlayerPrefs.HasKey).ToArray();var values=keys.Select(k=>PlayerPrefs.GetInt(k)).ToArray();
        var mode=Screen.fullScreenMode;int width=Screen.width,height=Screen.height;string report="";
        yield return null;yield return null;
        FindObjectsByType<Button>().First(b=>b.name=="Opciones").onClick.Invoke();yield return null;yield return null;
        var button=FindObjectsByType<Button>().Single(b=>b.name=="Display mode");
        foreach(bool fullscreen in new[]{true,false})
        {
            if(LocalGamePreferences.Fullscreen!=fullscreen)button.onClick.Invoke();else LocalGamePreferences.SetFullscreen(fullscreen);
            yield return new WaitForSecondsRealtime(1.2f);
            bool ok=Screen.fullScreenMode==(fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed)&&Screen.fullScreen==fullscreen;
            report+=(ok?"PASS ":"FAIL ")+"Actual standalone display mode "+fullscreen+" observed="+Screen.fullScreenMode+" size="+Screen.width+"x"+Screen.height+"\n";
            report+=(LocalGamePreferences.Fullscreen==fullscreen?"PASS ":"FAIL ")+"Saved local display preference\n";
        }
        for(int i=0;i<keys.Length;i++)if(existed[i])PlayerPrefs.SetInt(keys[i],values[i]);else PlayerPrefs.DeleteKey(keys[i]);
        PlayerPrefs.Save();Screen.SetResolution(width,height,mode);Directory.CreateDirectory("Logs/MechanismRevision");File.WriteAllText("Logs/MechanismRevision/DisplayModes.txt",report);
        yield return new WaitForSecondsRealtime(.3f);Application.Quit(report.Contains("FAIL ")?2:0);
    }
    IEnumerator Start()
    {
        if(OnlineDiagnostics.Argument("--displayModeProbe","")=="1"){yield return DisplayModes();yield break;}
        OnlineSessionController.Open();yield return null;yield return null;yield return new WaitForSecondsRealtime(2);
        if(OnlineDiagnostics.Argument("--mapChooserProbe","")=="1"){FindObjectsByType<Button>().Single(b=>b.name=="CREAR SALA").onClick.Invoke();yield return null;yield return null;}
        var report="";
        foreach(var image in FindObjectsByType<Image>().Where(i=>i.name=="Map preview"))
            report+=(image.transform.parent.name=="Map 2"||image.sprite!=null?"PASS ":"FAIL ")+"Real preview "+image.transform.parent.name+"\n";
        foreach(var button in FindObjectsByType<Button>().Where(b=>b.isActiveAndEnabled))
        {
            var corners=new Vector3[4];button.GetComponent<RectTransform>().GetWorldCorners(corners);
            bool inside=corners.All(p=>p.x>=0&&p.y>=0&&p.x<=Screen.width&&p.y<=Screen.height);
            report+=(inside?"PASS ":"FAIL ")+"Visible button "+button.name+"\n";
        }
        Directory.CreateDirectory("Logs/TwoMaps");string name="Logs/TwoMaps/Lobby-"+Screen.width+"x"+Screen.height;
        // Render explicitly: hidden Windows test processes do not always present a backbuffer.
        var canvas=FindObjectsByType<Canvas>().Single(c=>c.name=="Online lobby and preparation");
        var camera=new GameObject("Isolated UI capture camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.orthographic=true;
        canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;Canvas.ForceUpdateCanvases();
        var previous=RenderTexture.active;var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
        var texture=new Texture2D(Screen.width,Screen.height,TextureFormat.RGBA32,false);texture.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);texture.Apply();File.WriteAllBytes(name+".png",texture.EncodeToPNG());
        RenderTexture.active=previous;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Destroy(texture);Destroy(camera.gameObject);
        File.WriteAllText(name+".txt",report);yield return null;Application.Quit(report.Contains("FAIL ")?2:0);
    }
}
#endif
