using UnityEditor;

/// <summary>Verification still renders and measures UI; bulk image exports are explicitly opt-in.</summary>
public static class GameplayVerificationMedia
{
    public static bool SaveScreenshots => SessionState.GetBool("IRefuse.SaveVerificationScreenshots",false);
    [MenuItem("Tools/Verification Media/Enable Image Exports")]
    private static void Enable()=>SessionState.SetBool("IRefuse.SaveVerificationScreenshots",true);
    [MenuItem("Tools/Verification Media/Disable Image Exports")]
    private static void Disable()=>SessionState.SetBool("IRefuse.SaveVerificationScreenshots",false);
}
