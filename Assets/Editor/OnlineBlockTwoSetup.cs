using System;
using System.IO;
using System.Linq;
using Fusion;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class OnlineBlockTwoSetup
{
    [MenuItem("Tools/Online/4 Prepare Network Actors")]
    public static void Prepare()
    {
        const string folder="Assets/Prefabs/Networking";Directory.CreateDirectory(folder);
        const string catalogPath="Assets/Resources/OnlineActorCatalog.asset";
        var catalog=AssetDatabase.LoadAssetAtPath<OnlineActorCatalog>(catalogPath);
        if(catalog==null){catalog=ScriptableObject.CreateInstance<OnlineActorCatalog>();AssetDatabase.CreateAsset(catalog,catalogPath);}
        string[] names={"Survivor","YoungBoySurvivor","PoliceSurvivor","Monster","BearTrap"};
        var actors=new NetworkObject[4];var ids=new string[4];
        for(int i=0;i<names.Length;i++)
        {
            string path=folder+"/Online"+names[i]+".prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path)==null)
            {
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/"+names[i]+".prefab");
                var copy=PrefabUtility.LoadPrefabContents("Assets/Prefabs/Characters/"+names[i]+".prefab");copy.SetActive(false);copy.name="Online"+names[i];
                copy.AddComponent<NetworkObject>();copy.AddComponent<NetworkTransform>();
                if(i==4)copy.AddComponent<OnlineTrap>();
                else
                {
                    copy.AddComponent<OnlineActor>().IsMonster=i==3;
                    if(i<3)
                    {
                        var combat=copy.AddComponent<LocalCombat>();var serialized=new SerializedObject(combat);serialized.FindProperty("externalBinding").boolValue=true;serialized.ApplyModifiedPropertiesWithoutUndo();
                        copy.AddComponent<SurvivorRestraint>();
                    }
                }
                copy.SetActive(true);new Fusion.Editor.NetworkObjectBakerEditTime().Bake(copy);
                PrefabUtility.SaveAsPrefabAsset(copy,path);PrefabUtility.UnloadPrefabContents(copy);
                AssetDatabase.SetLabels(AssetDatabase.LoadAssetAtPath<GameObject>(path),new[]{"FusionPrefab"});
            }
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(existing.GetComponent<OnlinePhysicsTransform>()==null)
            {
                var copy=PrefabUtility.LoadPrefabContents(path);
                UnityEngine.Object.DestroyImmediate(copy.GetComponent<NetworkTransform>());
                copy.AddComponent<OnlinePhysicsTransform>();
                new Fusion.Editor.NetworkObjectBakerEditTime().Bake(copy);
                PrefabUtility.SaveAsPrefabAsset(copy,path);PrefabUtility.UnloadPrefabContents(copy);
            }
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<NetworkObject>();
            if(i<4){actors[i]=prefab;ids[i]=AssetDatabase.AssetPathToGUID(path);}else{catalog.trap=prefab;catalog.trapGuid=AssetDatabase.AssetPathToGUID(path);}
        }
        const string roundPath=folder+"/OnlineRound.prefab";
        if(AssetDatabase.LoadAssetAtPath<GameObject>(roundPath)==null)
        {
            var preview=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var root=new GameObject("Online round authority");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,preview);
            root.AddComponent<NetworkObject>();root.AddComponent<OnlineRound>();
            new Fusion.Editor.NetworkObjectBakerEditTime().Bake(root);PrefabUtility.SaveAsPrefabAsset(root,roundPath);UnityEngine.Object.DestroyImmediate(root);
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);
            AssetDatabase.SetLabels(AssetDatabase.LoadAssetAtPath<GameObject>(roundPath),new[]{"FusionPrefab"});
        }
        catalog.round=AssetDatabase.LoadAssetAtPath<GameObject>(roundPath).GetComponent<NetworkObject>();catalog.roundGuid=AssetDatabase.AssetPathToGUID(roundPath);
        catalog.actors=actors;catalog.actorGuids=ids;EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();AssetDatabase.Refresh();
    }
    [MenuItem("Tools/Online/5 Build Network Combat Player")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0,UnityEngine.SceneManagement.SceneManager.sceneCount).Any(i=>UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Preserve unsaved scenes and exit Play Mode");
        Prepare();Directory.CreateDirectory("Logs/OnlineBlock2/Player");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),locationPathName="Logs/OnlineBlock2/Player/IRTBOnline.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
        File.WriteAllText("Logs/OnlineBlock2/Build.txt",report.summary.result+" errors="+report.summary.totalErrors+" warnings="+report.summary.totalWarnings+"\n"+string.Join("\n",report.steps.SelectMany(s=>s.messages).Where(m=>m.type==UnityEngine.LogType.Warning||m.type==UnityEngine.LogType.Error).Select(m=>m.content)));
    }
}
