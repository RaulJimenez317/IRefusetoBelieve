using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>Additive capture/death state. Keeps every existing state, clip and rig.</summary>
public static class SurvivorDeathSetup
{
 [MenuItem("Tools/Survivor Animation/Configure Capture Death")]
 public static void Configure()
 {
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first");
  var sets=new[]{"Duelista","YoungBoy","police"}.Select(c=>AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(c))).ToArray();
  if(sets.Any(s=>s==null||s.death==null||s.locomotion==null||s.death.isLooping))throw new InvalidOperationException("Missing or looping Death clip; no controller edits applied");
  var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(SurvivorAnimationSetup.ControllerPath);
  var machine=controller.layers.Single(l=>l.name=="Abilities").stateMachine;
  if(!controller.parameters.Any(p=>p.name=="Captured"))controller.AddParameter("Captured",AnimatorControllerParameterType.Bool);
  var state=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name=="Death")??machine.AddState("Death",new Vector3(750,360));
  state.motion=sets[0].death;state.writeDefaultValues=false;
  foreach(var transition in machine.anyStateTransitions.Where(t=>t.destinationState!=state))
   if(!transition.conditions.Any(c=>c.parameter=="Captured"))transition.AddCondition(AnimatorConditionMode.IfNot,0,"Captured");
  if(!machine.anyStateTransitions.Any(t=>t.destinationState==state))
  {var transition=machine.AddAnyStateTransition(state);transition.hasExitTime=false;transition.duration=.05f;transition.canTransitionToSelf=false;transition.AddCondition(AnimatorConditionMode.If,0,"Captured");}
  EditorUtility.SetDirty(controller);AssetDatabase.SaveAssetIfDirty(controller);
  foreach(var set in sets){var overrides=new List<KeyValuePair<AnimationClip,AnimationClip>>();set.locomotion.GetOverrides(overrides);int index=overrides.FindIndex(p=>p.Key==sets[0].death);if(index<0)throw new InvalidOperationException("Missing new Death slot");overrides[index]=new KeyValuePair<AnimationClip,AnimationClip>(sets[0].death,set.death);set.locomotion.ApplyOverrides(overrides);EditorUtility.SetDirty(set.locomotion);AssetDatabase.SaveAssetIfDirty(set.locomotion);}
  Debug.Log("Death capture configured additively for three survivors; locomotion, WalkNew, FBX and scenes preserved. "+string.Join(", ",sets.Select(s=>s.name+" Death="+s.death.length.ToString("0.00")+"s")));
 }
}
