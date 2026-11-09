using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MansionExitAntechamberSetup
{
 const string Folder="Assets/Scenes/Mansion/ExitAntechambers";
 public static void BindDoorHardware()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode||Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Save scene work first");
  var previous=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath(MansionEscapeSetup.ScenePath);bool opened=!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath,OpenSceneMode.Additive);
  var world=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
  var roots=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Select(t=>PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)).Where(g=>g!=null).Distinct()
   .Where(g=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g).EndsWith("/prf_lock_01.prefab",StringComparison.OrdinalIgnoreCase)).ToArray();
  var report=new System.Text.StringBuilder();
  foreach(var door in world.mechanisms.Where(m=>m.kind==MansionPuzzleTarget.Kind.Door))
  {
   var exit=world.mechanisms.Single(m=>m.kind==MansionPuzzleTarget.Kind.Exit&&m.index==door.index);
   var hardware=roots.Where(g=>Vector3.ProjectOnPlane(g.transform.position-exit.Point,Vector3.up).sqrMagnitude<2.56f&&Mathf.Abs(g.transform.position.y-exit.Point.y)<1.8f).ToArray();
   door.blockers=door.blockers.Concat(hardware).Distinct().ToArray();EditorUtility.SetDirty(door);
   report.AppendLine("Door "+door.index+" explicit lock prefabs bound to the same opening: "+string.Join(", ",hardware.Select(g=>g.name+" at "+g.transform.position.ToString("F3"))));
  }
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText("Logs/ExitDoorHardware.txt",report.ToString());if(opened)EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);
 }
 [MenuItem("Tools/Mansion Escape/9 Add Small Exterior Antechambers")]
 public static void Configure()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode||Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Save scenes and exit Play Mode first");
  var previous=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath(MansionEscapeSetup.ScenePath);bool opened=!scene.isLoaded;
  if(opened)scene=EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath,OpenSceneMode.Additive);
  SceneManager.SetActiveScene(scene);
  var world=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
  if(world.transform.Find("Escape exterior antechambers")!=null){if(opened)EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);return;}
  var original=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Select(t=>(t,t.localPosition,t.localRotation,t.localScale)).ToArray();
  var root=new GameObject("Escape exterior antechambers").transform;root.SetParent(world.transform,false);
  Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
  Material Copy(string name,string source,float factor)
  {
   string path=Folder+"/"+name+".mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(path);if(existing!=null)return existing;
   var originalMaterial=AssetDatabase.LoadAssetAtPath<Material>(source);if(originalMaterial==null)throw new InvalidOperationException("Missing original material "+source);
   var material=new Material(originalMaterial){name=name};if(material.HasProperty("_BaseColor")){var c=material.GetColor("_BaseColor");material.SetColor("_BaseColor",new Color(c.r*factor,c.g*factor,c.b*factor,c.a));}
   AssetDatabase.CreateAsset(material,path);return material;
  }
  var wall=Copy("Exit dark stone","Assets/Scenes/Mansion/StoneWall.mat",.38f);
  var floor=Copy("Exit worn paving","Assets/Scenes/MansionPrototype/Threshold_PavingStones111.mat",.55f);
  var report=new System.Text.StringBuilder();
  foreach(var exit in world.mechanisms.Where(m=>m.kind==MansionPuzzleTarget.Kind.Exit))
  {
   var room=new GameObject(exit.index==0?"Principal dark antechamber":"Basement dark antechamber").transform;room.SetParent(root,false);
   Vector3 outward=Vector3.ProjectOnPlane(exit.Point-exit.approach.position,Vector3.up).normalized;
   Vector3 origin=new(exit.Point.x,exit.approach.position.y,exit.Point.z);var rotation=Quaternion.LookRotation(outward);room.SetPositionAndRotation(origin,rotation);
   GameObject Box(string name,Vector3 pos,Vector3 size,Material material)
   {var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(room,false);obj.transform.localPosition=pos;obj.transform.localScale=size;obj.GetComponent<Renderer>().sharedMaterial=material;return obj;}
   Box("Continuous supported stone floor",new Vector3(0,-.15f,2.375f),new Vector3(4.5f,.3f,5.25f),floor);
   Box("West stone wall",new Vector3(-2.125f,1.6f,2.375f),new Vector3(.25f,3.2f,5.25f),wall);
   Box("East stone wall",new Vector3(2.125f,1.6f,2.375f),new Vector3(.25f,3.2f,5.25f),wall);
   Box("Dark end wall",new Vector3(0,1.6f,5.125f),new Vector3(4.5f,3.2f,.25f),wall);
   Box("Dark ceiling",new Vector3(0,3.325f,2.375f),new Vector3(4.5f,.25f,5.25f),wall);
   var lamp=new GameObject("Dim warm wall light",typeof(Light));lamp.transform.SetParent(room,false);lamp.transform.localPosition=new Vector3(.8f,2.35f,4.45f);
   var light=lamp.GetComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.67f,.36f);light.intensity=1.1f;light.range=5.5f;light.shadows=LightShadows.None;
   report.AppendLine($"Exit {exit.index}: origin={origin:F3}, direction={outward:F3}; clear width=4m depth=5m height=3.2m; 5 structural colliders, one dim unshadowed light");
  }
  if(original.Any(p=>p.t==null||p.t.localPosition!=p.localPosition||p.t.localRotation!=p.localRotation||p.t.localScale!=p.localScale))throw new InvalidOperationException("Existing transform changed; do not save");
  report.AppendLine(original.Length+" original local transforms unchanged");File.WriteAllText("Logs/ExitAntechamberAuthoring.txt",report.ToString());
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  if(opened)EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);Debug.Log(report.ToString());
 }
}
