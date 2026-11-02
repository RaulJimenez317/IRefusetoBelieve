using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>Adds only the shared hit reaction and its three clip overrides. No scenes, rigs or locomotion states are rebuilt.</summary>
public static class SurvivorHitSetup
{
    [MenuItem("Tools/Survivor Animation/Configure Valid Hit Reaction")]
    public static void Configure()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(SurvivorAnimationSetup.ControllerPath);
        var layer=controller.layers.First(l=>l.name=="Abilities");
        if(!controller.parameters.Any(p=>p.name=="HitReacting"))controller.AddParameter("HitReacting",AnimatorControllerParameterType.Bool);
        var machine=layer.stateMachine;
        var state=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name=="Hit");
        if(state==null)state=machine.AddState("Hit",new Vector3(500,360));
        var hit=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath("Duelista")).hit;
        state.motion=hit;state.writeDefaultValues=false;
        foreach(var transition in machine.anyStateTransitions)
            if(transition.destinationState!=state && !transition.conditions.Any(c=>c.parameter=="HitReacting"))
                transition.AddCondition(AnimatorConditionMode.IfNot,0,"HitReacting");
        if(!machine.anyStateTransitions.Any(t=>t.destinationState==state))
        {
            var transition=machine.AddAnyStateTransition(state);transition.hasExitTime=false;transition.duration=0;
            transition.canTransitionToSelf=false;transition.AddCondition(AnimatorConditionMode.If,0,"HitReacting");
        }
        EditorUtility.SetDirty(controller);AssetDatabase.SaveAssetIfDirty(controller);
        foreach(string character in new[]{"Duelista","YoungBoy","police"})
        {
            var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(character));
            var overrides=new List<KeyValuePair<AnimationClip,AnimationClip>>();set.locomotion.GetOverrides(overrides);
            int index=overrides.FindIndex(pair=>pair.Key==hit);if(index<0)throw new InvalidOperationException("Missing hit slot: "+character);
            overrides[index]=new KeyValuePair<AnimationClip,AnimationClip>(hit,set.hit);
            set.locomotion.ApplyOverrides(overrides);EditorUtility.SetDirty(set.locomotion);AssetDatabase.SaveAssetIfDirty(set.locomotion);
        }
        Debug.Log("Hit reaction configured in shared Abilities layer and three own clip overrides. Locomotion, WalkNew, FBX and scenes preserved.");
    }
}
