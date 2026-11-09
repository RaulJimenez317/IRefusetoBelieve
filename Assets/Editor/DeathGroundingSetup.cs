using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public static class DeathGroundingSetup
{
 public static void Audit(string label)
 {
  var report=new System.Text.StringBuilder();
  foreach(string name in new[]{"Duelista","YoungBoy","police"})
  {
   var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(name));
   var importer=(ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(set.death));var clips=importer.clipAnimations.Length>0?importer.clipAnimations:importer.defaultClipAnimations;
   report.AppendLine($"{name}: Y baked={clips[0].lockRootHeightY}, originalY={clips[0].keepOriginalPositionY}, feet={clips[0].heightFromFeet}, offset={clips[0].heightOffset}");
   var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/"+(name=="Duelista"?"Survivor":name=="police"?"PoliceSurvivor":"YoungBoySurvivor")+".prefab");
   var actor=UnityEngine.Object.Instantiate(prefab);actor.hideFlags=HideFlags.HideAndDontSave;actor.transform.position=new Vector3(0,1.06f,1000);
   var animator=actor.GetComponentInChildren<Animator>();animator.applyRootMotion=false;animator.runtimeAnimatorController=null;
   var graph=PlayableGraph.Create("Death grounding diagnostic");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
   try{var clip=AnimationClipPlayable.Create(graph,set.death);AnimationPlayableOutput.Create(graph,"Pose",animator).SetSourcePlayable(clip);graph.Play();
    foreach(float progress in new[]{0f,.5f,.99f}){clip.SetTime(set.death.length*progress);graph.Evaluate(0);float min=float.PositiveInfinity;
     foreach(var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>()){var mesh=new Mesh();skin.BakeMesh(mesh);foreach(var v in mesh.vertices)min=Mathf.Min(min,skin.transform.TransformPoint(v).y);UnityEngine.Object.DestroyImmediate(mesh);}
     report.AppendLine($"  t={progress}: meshMinY={min:F3}, hipsY={animator.GetBoneTransform(HumanBodyBones.Hips).position.y:F3}");}}
   finally{graph.Destroy();UnityEngine.Object.DestroyImmediate(actor);}
  }
  File.WriteAllText("Logs/DeathGrounding-"+label+".txt",report.ToString());Debug.Log(report.ToString());
 }
 public static void Bake(string character)
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode");
  var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(character));var importer=(ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(set.death));
  var clips=importer.clipAnimations.Length>0?importer.clipAnimations:importer.defaultClipAnimations;
  if(clips.Length!=1)throw new InvalidOperationException("Expected one Death clip");
  clips[0].lockRootHeightY=true;importer.clipAnimations=clips;importer.SaveAndReimport();
 }
}
