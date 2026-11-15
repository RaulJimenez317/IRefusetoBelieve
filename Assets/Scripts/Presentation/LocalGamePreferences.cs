using UnityEngine;

public static class LocalGamePreferences
{
    public static float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat("irtb.volume", 1f));
    public static float LookMultiplier => Mathf.Clamp(PlayerPrefs.GetFloat("irtb.look", 1f), .5f, 2f);
    public static bool Fullscreen => PlayerPrefs.GetInt("irtb.fullscreen",Screen.fullScreen?1:0)!=0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyVolume()
    {
        AudioListener.volume = Volume;
        if(PlayerPrefs.HasKey("irtb.fullscreen"))ApplyDisplay(Fullscreen);
    }

    public static void SetFullscreen(bool value)
    {
        if(!Screen.fullScreen && !Application.isEditor)
        {PlayerPrefs.SetInt("irtb.windowWidth",Screen.width);PlayerPrefs.SetInt("irtb.windowHeight",Screen.height);}
        PlayerPrefs.SetInt("irtb.fullscreen",value?1:0);PlayerPrefs.Save();ApplyDisplay(value);
    }
    private static void ApplyDisplay(bool fullscreen)
    {
        if(Application.isEditor)return; // Display mode belongs to each standalone player, never the Editor window.
        var display=Screen.currentResolution;
        int width=fullscreen?display.width:Mathf.Clamp(PlayerPrefs.GetInt("irtb.windowWidth",1280),640,Mathf.Max(640,display.width-64));
        int height=fullscreen?display.height:Mathf.Clamp(PlayerPrefs.GetInt("irtb.windowHeight",720),360,Mathf.Max(360,display.height-96));
        Screen.SetResolution(width,height,fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
    }

    public static void SetVolume(float value)
    {
        PlayerPrefs.SetFloat("irtb.volume", Mathf.Clamp01(value));
        ApplyVolume();
    }

    public static void SetLookMultiplier(float value) =>
        PlayerPrefs.SetFloat("irtb.look", Mathf.Clamp(value, .5f, 2f));
}
