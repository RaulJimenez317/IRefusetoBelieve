using UnityEngine;

public static class LocalGamePreferences
{
    public static float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat("irtb.volume", 1f));
    public static float LookMultiplier => Mathf.Clamp(PlayerPrefs.GetFloat("irtb.look", 1f), .5f, 2f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyVolume() => AudioListener.volume = Volume;

    public static void SetVolume(float value)
    {
        PlayerPrefs.SetFloat("irtb.volume", Mathf.Clamp01(value));
        ApplyVolume();
    }

    public static void SetLookMultiplier(float value) =>
        PlayerPrefs.SetFloat("irtb.look", Mathf.Clamp(value, .5f, 2f));
}
