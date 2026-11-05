/// <summary>Local match rules, independent of Unity input, UI and network libraries.</summary>
public sealed class LocalCombatState
{
    public enum Result { None, Monster, Survivor }
    public int Day { get; private set; } = 1;
    public int HitsToday { get; private set; }
    public int Captures { get; private set; }
    public bool Wounded { get; private set; }
    public bool Transitioning { get; private set; }
    public Result Winner { get; private set; }
    public bool CanAct => Winner == Result.None && !Transitioning;
    public float SpeedMultiplier => Wounded ? 0.8f : 1f;

    private double _nextAttack;
    private double _protectedUntil;
    private double _resumeAt;
    private bool advanceDay;
    public int PresentedDay => Day + (Transitioning && advanceDay ? 1 : 0);
    public double DayTransitionRemaining(double now) => Transitioning ? System.Math.Max(0,_resumeAt-now) : 0;
    public void PresentFirstDay(double now)
    {
        if(Day!=1 || Captures!=0 || Transitioning || Winner!=Result.None)return;
        Transitioning=true;advanceDay=false;_resumeAt=now+1.0;
    }

    public bool CanAttack(double now) => CanAct && now >= _nextAttack;
    public bool TryAttack(double now, bool targetReachable, bool defended = false)
    {
        if (!CanAct || now < _nextAttack) return false;
        _nextAttack = now + 1.0;
        if (!targetReachable || now < _protectedUntil || defended) return false;
        _protectedUntil = now + 1.25;
        Wounded = true;
        HitsToday++;
        if (HitsToday < 2) return true;

        Captures++;
        if (Captures == 3) Winner = Result.Monster;
        else
        {
            Transitioning = true; advanceDay=true;
            _resumeAt = now + 1.0;
        }
        return true;
    }

    // Returns true once, so the Unity adapter can reposition the survivor.
    public bool Advance(double now)
    {
        if (!Transitioning || Winner != Result.None || now < _resumeAt) return false;
        Transitioning = false;
        HitsToday = 0;
        if(advanceDay) Day++;
        advanceDay=false;
        return true;
    }

    public void FinishEscape()
    {
        if (CanAct) Winner = Result.Survivor;
    }
}
