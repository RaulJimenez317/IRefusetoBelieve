using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Explicit icon setup and read-only physical audit; never saves scenes.</summary>
public static class GameIconSceneAudit
{
    [MenuItem("Tools/Quality/Apply Game Icon And Audit Edited Maps")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save your scene changes and exit Play Mode before auditing.");
        Directory.CreateDirectory("Logs/IconSceneAudit");
        var report=new StringBuilder();int checks=0;
        void Check(bool ok,string message)
        {
            report.AppendLine((ok?"PASS ":"FAIL ")+message);
            File.WriteAllText("Logs/IconSceneAudit/Report.txt",report.ToString());
            if(!ok)throw new InvalidOperationException(message);
            checks++;
        }
        string original=SceneManager.GetActiveScene().path;
        var paths=new[]{GameMaps.Path(0),GameMaps.Path(1)};
        var hashes=paths.Select(File.ReadAllBytes).ToArray();
        try
        {
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Images/Icon.jpg");
            Check(icon!=null && icon.width==icon.height && icon.width>=512,"Original square icon imported: "+(icon==null?"missing":icon.width+"x"+icon.height));
            foreach(var target in new[]{NamedBuildTarget.Unknown,NamedBuildTarget.Standalone})
            {
                var sizes=PlayerSettings.GetIconSizes(target,IconKind.Any);
                Check(sizes.Length>0,"Supported icon slots "+target.TargetName+": "+string.Join(",",sizes));
                PlayerSettings.SetIcons(target,Enumerable.Repeat(icon,sizes.Length).ToArray(),IconKind.Any);
                Check(PlayerSettings.GetIcons(target,IconKind.Any).All(t=>t==icon),"Original icon assigned to every slot "+target.TargetName);
            }
            AssetDatabase.SaveAssets();
            foreach(int map in new[]{0,1})
            {
                var scene=EditorSceneManager.OpenScene(paths[map]);
                var session=Object.FindAnyObjectByType<LocalSeriesSession>();
                Check(session!=null && session.RoundTemplate!=null,"Existing round template "+map);
                var root=session.RoundTemplate;root.SetActive(true);Physics.SyncTransforms();
                var world=root.GetComponentInChildren<MansionPuzzleWorld>();
                var monster=root.GetComponentInChildren<MonsterMotor>();
                var walk=new MansionWalkability(monster.transform.position-Vector3.up,world.navigationBounds);
                Check(world.points.Length==(map==0?52:26) && world.mechanisms.Length==11,"Original spawn and mechanism counts "+map);
                foreach(var p in world.points)
                {
                    Check(p.IsValid(),"Object support and clearance "+map+" "+p.room+"/"+p.name);
                    Check(p.approach!=null && walk.CanReach(p.approach.position),"Connected object approach "+map+" "+p.room+"/"+p.name);
                }
                foreach(var t in world.mechanisms)
                {
                    Check(t!=null && t.approach!=null && walk.CanReach(t.approach.position),"Connected mechanism "+map+" "+t.label);
                    if(t.kind is MansionPuzzleTarget.Kind.CodeLock or MansionPuzzleTarget.Kind.Generator)
                    {
                        var previous=world.player.transform.position;var capsule=world.player.GetComponent<CapsuleCollider>();
                        try
                        {
                            world.player.transform.position=t.approach.position+Vector3.up*(capsule.height*.5f+.06f)-capsule.center;Physics.SyncTransforms();
                            Check(world.Reach(t),"Real interaction ray and distance "+map+" "+t.label);
                        }
                        finally{world.player.transform.position=previous;Physics.SyncTransforms();}
                    }
                }
                foreach(var p in root.GetComponentInChildren<RoundDaySpawns>().survivorPoints)
                    Check(walk.CanReach(p.position)&&MonsterDestination.TryPosition(p.position,world.player.GetComponent<CapsuleCollider>(),out _),"Safe daily survivor spawn "+map+" "+p.name);
                var monsterWalk=new MansionWalkability(monster.transform.position-Vector3.up,world.navigationBounds,monster.GetComponent<CapsuleCollider>());
                foreach(var p in world.points)Check(monsterWalk.CanReach(p.approach.position),"Real monster capsule reaches object area "+map+" "+p.room+"/"+p.name);
                foreach(var p in root.GetComponentsInChildren<MonsterDestination>())
                    Check(monsterWalk.CanReach(p.transform.position)&&p.TryGetPosition(monster.GetComponent<CapsuleCollider>(),out _),"Safe portal arrival "+map+" "+p.zone);
                foreach(var go in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)))
                    Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go.gameObject)==0,"No missing script "+map+" "+go.name);
                string movedGuid=map==0?"2cf8072ebed1149479d25d30c324125c":"71fdd91998f308442bbdb1ebdf631f87";
                foreach(var tr in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)&&AssetDatabase.AssetPathToGUID(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject))==movedGuid))
                {
                    var bounds=tr.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).Select(r=>r.bounds).ToArray();
                    report.AppendLine("INSPECT "+map+" "+tr.name+" position="+tr.position.ToString("F3")+" solidColliders="+tr.GetComponentsInChildren<Collider>().Count(c=>c.enabled&&!c.isTrigger)+" visibleBounds="+string.Join(";",bounds.Select(b=>b.ToString("F3"))));
                }
                root.SetActive(false);
            }
        }
        finally
        {
            if(!string.IsNullOrEmpty(original))EditorSceneManager.OpenScene(original);
            for(int i=0;i<paths.Length;i++)Check(File.ReadAllBytes(paths[i]).SequenceEqual(hashes[i]),"Scene bytes preserved exactly "+paths[i]);
            File.WriteAllText("Logs/IconSceneAudit/Report.txt",report.ToString());
        }
        report.AppendLine("TOTAL "+checks+" PASS");File.WriteAllText("Logs/IconSceneAudit/Report.txt",report.ToString());
    }
}
