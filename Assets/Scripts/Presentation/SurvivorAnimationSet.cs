using UnityEngine;

/// <summary>Character presentation references. Special clips are reserved, not activated here.</summary>
public sealed class SurvivorAnimationSet : ScriptableObject
{
    public GameObject model;
    public AnimatorOverrideController locomotion;
    public Material bodyMaterial;
    [Header("Optional non-destructive face alignment")]
    public Mesh faceMesh;
    public Material faceMaterial;
    public Material PresentationMaterial => faceMesh != null && faceMaterial != null ? faceMaterial : bodyMaterial;

    public void ApplyFace(Animator animator)
    {
        if (animator == null || faceMesh == null || faceMaterial == null) return;
        foreach (var renderer in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (renderer.sharedMesh == null || renderer.sharedMesh.vertexCount != faceMesh.vertexCount
                || renderer.bones.Length != faceMesh.bindposes.Length) continue;
            renderer.sharedMesh = faceMesh;
            renderer.sharedMaterials = new[] { faceMaterial };
        }
    }

    public AnimationClip hit;
    public AnimationClip death;
    public AnimationClip special;
    public AnimationClip specialRun;
}
