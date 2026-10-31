using UnityEngine;

/// <summary>Character presentation references. Special clips are reserved, not activated here.</summary>
public sealed class SurvivorAnimationSet : ScriptableObject
{
    public GameObject model;
    public AnimatorOverrideController locomotion;
    public Material bodyMaterial;
    public AnimationClip hit;
    public AnimationClip death;
    public AnimationClip special;
    public AnimationClip specialRun;
}
