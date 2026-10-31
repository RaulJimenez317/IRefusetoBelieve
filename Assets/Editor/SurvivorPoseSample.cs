using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>Samples final rendered-skeleton joint rotations, independent of root movement and Animator parameters.</summary>
public sealed class SurvivorPoseSample
{
    private readonly Transform[] bones;
    private Quaternion[] previous;
    public float AngularTravel { get; private set; }
    public int Samples { get; private set; }
    public int BoneCount => bones.Length;
    public bool Finite { get; private set; } = true;
    public SurvivorPoseSample(Animator animator)
    {
        var mapped = new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
            HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftHand, HumanBodyBones.RightHand };
        var skinned = animator.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(r => r.bones).ToArray();
        bones = mapped.Select(animator.GetBoneTransform).Where(b => b != null && skinned.Contains(b)).ToArray();
        previous = bones.Select(b => b.localRotation).ToArray();
    }
    public void Capture()
    {
        for (int i = 0; i < bones.Length; i++)
        {
            var current = bones[i].localRotation;
            float angle = Quaternion.Angle(previous[i], current);
            Finite &= float.IsFinite(angle);
            AngularTravel += angle; previous[i] = current;
        }
        Samples++;
    }
    public bool Moving => Finite && BoneCount >= 10 && Samples >= 2 && AngularTravel > 0.05f;

    // Resting clips may deliberately hold one pose. Compare against the clip itself,
    // rather than accepting an arbitrary frozen skeleton or demanding artificial motion.
    public static float ReferenceError(Animator actual, GameObject model, AnimationClip clip, float normalizedTime)
    {
        var reference = Object.Instantiate(model);
        var graph = PlayableGraph.Create("Independent source pose comparison");
        try
        {
            var target = reference.GetComponent<Animator>();
            target.runtimeAnimatorController = null; target.applyRootMotion = false;
            target.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var renderer in reference.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(false); playable.SetApplyPlayableIK(false);
            playable.SetTime(Mathf.Repeat(normalizedTime, 1f) * clip.length);
            AnimationPlayableOutput.Create(graph, "Reference", target).SetSourcePlayable(playable);
            graph.Play(); graph.Evaluate(0);
            float maximum = 0; int compared = 0;
            foreach (HumanBodyBones bone in new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Head,
                         HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
                         HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
                         HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
            {
                var a = actual.GetBoneTransform(bone); var b = target.GetBoneTransform(bone);
                if (a != null && b != null) { maximum = Mathf.Max(maximum, Quaternion.Angle(a.localRotation, b.localRotation)); compared++; }
            }
            return compared >= 10 && float.IsFinite(maximum) ? maximum : float.PositiveInfinity;
        }
        finally { if (graph.IsValid()) graph.Destroy(); Object.DestroyImmediate(reference); }
    }
}
