using UnityEngine;

/// <summary>Single local stun status. Future monster motors must also consult IsStunned.</summary>
public sealed class LocalMonsterStatus : MonoBehaviour
{
    private double stunnedUntil;
    public bool IsStunned => Time.timeAsDouble < stunnedUntil;
    public float Remaining => (float)System.Math.Max(0, stunnedUntil - Time.timeAsDouble);
    public void Stun(float seconds) => stunnedUntil = System.Math.Max(stunnedUntil, Time.timeAsDouble + Mathf.Max(0, seconds));
}
