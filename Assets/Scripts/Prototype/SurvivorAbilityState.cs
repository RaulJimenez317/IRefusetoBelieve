using System;

/// <summary>Local ability rules with an explicit clock; no input, physics, UI or network dependency.</summary>
public sealed class SurvivorAbilityState
{
    public enum Kind { Parry, Dodge, Pistol }
    public Kind Ability { get; }
    public double Cooldown { get; }
    public double Duration { get; }
    public bool UnlimitedAmmo { get; }
    public int Ammo { get; private set; }
    public double ReadyAt { get; private set; }
    public double ActiveUntil { get; private set; }
    public double DefenseUntil { get; private set; }
    public bool ParrySucceeded { get; private set; }
    public int Uses { get; private set; }

    public SurvivorAbilityState(Kind ability, double cooldown, double duration, int ammo, bool unlimitedAmmo = false)
    { UnlimitedAmmo=unlimitedAmmo; Ability = ability; Cooldown = Math.Max(0, cooldown); Duration = Math.Max(0, duration); Ammo = Math.Max(0, ammo); }

    public double Remaining(double now) => Math.Max(0, ReadyAt - now);
    public bool Active(double now) => now < ActiveUntil;
    public bool Defending(double now) => Ability != Kind.Pistol && Uses > 0 && now < DefenseUntil;
    public bool TryActivate(double now, bool allowed, double? defenseDuration = null)
    {
        if (!allowed || now < ReadyAt || Active(now) || (Ability == Kind.Pistol && !UnlimitedAmmo && Ammo == 0)) return false;
        if (Ability == Kind.Pistol && !UnlimitedAmmo) Ammo--;
        Uses++; ParrySucceeded = false; ReadyAt = now + Cooldown; ActiveUntil = now + Duration;
        DefenseUntil = now + Math.Max(0, defenseDuration ?? Duration);
        return true;
    }
    public bool TryParry(double now, bool blockable)
    {
        if (Ability != Kind.Parry || !blockable || !Defending(now) || ParrySucceeded) return false;
        ParrySucceeded = true; ActiveUntil = now;
        return true;
    }
    public void CancelActive() { ActiveUntil = DefenseUntil = double.NegativeInfinity; }
    public void BeginDayCooldown(double now,double seconds)
    { CancelActive(); ReadyAt=now+Math.Max(0,seconds); }
}
