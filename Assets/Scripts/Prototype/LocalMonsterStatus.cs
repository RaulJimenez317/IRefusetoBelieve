using UnityEngine;

/// <summary>Single local stun status. Future monster motors must also consult IsStunned.</summary>
public sealed class LocalMonsterStatus : MonoBehaviour
{
    [SerializeField, Min(0)] private float stunDurationOverride;
    [SerializeField] private bool ignoreRepeatedStuns;
    private double stunnedUntil;
    public event System.Action StunStarted;
    public bool IsStunned => Time.timeAsDouble < stunnedUntil;
    public float Remaining => (float)System.Math.Max(0, stunnedUntil - Time.timeAsDouble);
    public void Stun(float seconds)
    {
        if (ignoreRepeatedStuns && IsStunned) return;
        bool wasStunned=IsStunned;
        stunnedUntil = System.Math.Max(stunnedUntil, Time.timeAsDouble + (stunDurationOverride > 0 ? stunDurationOverride : Mathf.Max(0, seconds)));
        if(!wasStunned && IsStunned)StunStarted?.Invoke();
    }
}
