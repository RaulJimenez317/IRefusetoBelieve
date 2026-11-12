using System.IO;
using UnityEditor;
using UnityEditor.Compilation;

/// <summary>Project-local automation commands for this block; never included in players.</summary>
[InitializeOnLoad]
public static class OnlineBlockOneEditorBridge
{
    static OnlineBlockOneEditorBridge() { EditorApplication.update += Poll; }
    private static void Poll()
    {
        const string commandPath="Logs/OnlineBlock1/EditorCommand.txt";
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(commandPath))return;
        string command=File.ReadAllText(commandPath).Trim();File.Delete(commandPath);
        if(command=="refresh")
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            CompilationPipeline.RequestScriptCompilation();
        }
        else if(command=="warnings")OnlineBlockOneChecks.Warnings();
        else if(command=="menu" && UnityEngine.SceneManagement.SceneManager.GetActiveScene().path=="Assets/Scenes/MainMenuScene.unity")UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenuScene.unity");
        else if(command=="rules")OnlineBlockOneChecks.Rules();
    }
}
