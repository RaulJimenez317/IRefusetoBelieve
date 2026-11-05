using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Additive authoring only. Does not rebuild the mansion or move existing objects.</summary>
public static class MansionRoundSetup
{
    public const string ThemePath="Assets/Images/UI/RoundUITheme.asset";
    [MenuItem("Tools/Local Match/6 Configure Mansion Round UI and Daily Anchors")]
    public static void Configure()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Preserve unsaved scenes before configuring.");
        var theme=AssetDatabase.LoadAssetAtPath<RoundUITheme>(ThemePath);
        if(theme==null){theme=ScriptableObject.CreateInstance<RoundUITheme>();AssetDatabase.CreateAsset(theme,ThemePath);}
        Sprite Load(string path)=>AssetDatabase.LoadAssetAtPath<Sprite>(path);
        Sprite UI(string path)=>Load("Assets/Images/UI/"+path+".png");
        theme.heading=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Images/UI/Fonts/Cinzel SDF.asset");
        theme.body=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Images/UI/Fonts/EBGaramond SDF.asset");
        theme.panel=UI("Panels/PanelRelicario");theme.smallPanel=UI("Panels/PanelHabilidad");theme.button=UI("Buttons/BotonVotivo");theme.slot=UI("Frames/MarcoOjivalPartida");theme.seal=UI("Symbols/SelloTresHojas");theme.divider=UI("Decorations/SeparadorTraceria");
        theme.items=new[]{UI("Icons/IconoLlave"),UI("Icons/IconoLlave"),UI("Icons/IconoLlave"),UI("Icons/IconoMartillo"),UI("Icons/IconoFusible"),UI("Icons/IconoNotaCodigo")};
        theme.abilities=new[]{UI("Icons/IconoParada"),UI("Icons/IconoEvasion"),UI("Icons/IconoPistola"),UI("Icons/IconoPortal"),UI("Icons/IconoTrampaOso")};
        string[] names={"Dia1","Dia2","Dia3","FallasteMonstruo","SupervivienteMuerto","MoristeSuperviviente","EscapasteSuperviviente"};
        var letters=new List<Sprite>();
        foreach(string name in names)
        {
            string path="Assets/Images/Processed/Round/"+name+".png";
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)throw new InvalidOperationException("Missing lettering "+path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.SaveAndReimport();
            letters.Add(Load(path));
        }
        theme.days=letters.Take(3).ToArray();theme.outcomes=letters.Skip(3).ToArray();
        if(!theme.Complete)throw new InvalidOperationException("Theme incomplete; scene unchanged.");
        EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
        var original=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MansionEscapeScene.unity",OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var roots=scene.GetRootGameObjects();var session=roots.SelectMany(r=>r.GetComponentsInChildren<LocalSeriesSession>(true)).Single();
            var ui=session.GetComponent<MansionRoundUI>()??session.gameObject.AddComponent<MansionRoundUI>();ui.theme=theme;
            var world=roots.SelectMany(r=>r.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
            var template=(GameObject)new SerializedObject(session).FindProperty("roundTemplate").objectReferenceValue;
            template.SetActive(true);Physics.SyncTransforms();
            var existing=world.GetComponent<RoundDaySpawns>();
            if(existing==null)
            {
                var capsule=world.player.GetComponent<CapsuleCollider>();
                var walk=new MansionWalkability(world.player.transform.position-Vector3.up,world.navigationBounds);
                var upper=template.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Upper rooms");
                var positions=new List<(string name,Vector3 floor)>();
                foreach(Transform room in upper)
                {
                    if(room.name=="Upper Landing")continue;
                    var deck=room.GetComponentsInChildren<BoxCollider>().FirstOrDefault(c=>c.name=="Deck collision");
                    if(deck==null)continue;
                    int count=0;
                    for(float x=deck.bounds.min.x+1.3f;x<deck.bounds.max.x-1.3f && count<2;x+=1.5f)
                    for(float z=deck.bounds.min.z+1.3f;z<deck.bounds.max.z-1.3f && count<2;z+=1.5f)
                    {
                        var hint=new Vector3(x,deck.bounds.max.y+.02f,z);
                        if(hint.y<3 || !walk.CanReach(hint) || !MonsterDestination.TryPosition(hint,capsule,out _)
                            || positions.Any(p=>Vector3.Distance(p.floor,hint)<3))continue;
                        positions.Add((room.name+" "+(++count),hint));
                    }
                }
                if(positions.Count<2)throw new InvalidOperationException("No two safe upper room anchors found. Nothing saved.");
                var group=new GameObject("Dedicated survivor daily spawns");group.transform.SetParent(world.transform,false);
                var points=positions.Select(p=>{var go=new GameObject(p.name);go.transform.SetParent(group.transform,false);go.transform.position=p.floor;return go.transform;}).ToArray();
                existing=world.gameObject.AddComponent<RoundDaySpawns>();existing.survivorPoints=points;
                File.WriteAllLines("Logs/DailySpawnAuthoring.txt",positions.Select(p=>p.name+" floor "+p.floor.ToString("F3")));
            }
            template.SetActive(false);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Mansion round UI configured. Dedicated daily anchors="+existing.survivorPoints.Length+"; existing furniture/architecture untouched.");
        }
        finally { EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(original); }
    }
}
