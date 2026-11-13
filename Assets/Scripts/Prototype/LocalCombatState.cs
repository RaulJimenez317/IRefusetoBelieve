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
    public bool NeedsHealing => CanAct && (Wounded || HitsToday > 0);
    public bool TryHeal()
    {
        if (!NeedsHealing) return false;
        Wounded = false;
        if (HitsToday > 0) HitsToday--;
        return true;
    }
    public float SpeedMultiplier => Wounded ? 0.8f : 1f;

    private double _nextAttack;
    private double _protectedUntil;
    private double _resumeAt;
    private bool advanceDay;
    public void ReadPresentation(int day,int hits,int captures,bool wounded,bool transitioning,Result winner,int presentedDay,double remaining,double now)
    {
        Day=day;HitsToday=hits;Captures=captures;Wounded=wounded;Transitioning=transitioning;Winner=winner;
        advanceDay=presentedDay>day;_resumeAt=now+remaining;
    }
    // Presentation uses this same authority deadline; no extra UI timer.
    public const double DayCardDuration = 3.0;
    public const double CapturePauseDuration = 1.2;
    public double DayCardRemaining(double now) => Transitioning ? System.Math.Min(DayCardDuration,DayTransitionRemaining(now)) : 0;
    public bool ShowingDayCard(double now) => Transitioning && DayTransitionRemaining(now) <= DayCardDuration;
    public double CaptureVisualRemaining(double now) => HitsToday>=2 && Captures>0
        ? System.Math.Max(0,_resumeAt-now-(Winner==Result.Monster?0:DayCardDuration)):0;
    public void ExtendCapturePresentation(double now,double seconds)
    {
        if(HitsToday<2 || Captures==0 || (!Transitioning && Winner!=Result.Monster))return;
        _resumeAt=System.Math.Max(_resumeAt,now+seconds+(Winner==Result.Monster?0:DayCardDuration));
    }
    public int PresentedDay => Day + (Transitioning && advanceDay ? 1 : 0);
    public double DayTransitionRemaining(double now) => Transitioning ? System.Math.Max(0,_resumeAt-now) : 0;
    public void PresentFirstDay(double now)
    {
        if(Day!=1 || Captures!=0 || Transitioning || Winner!=Result.None)return;
        Transitioning=true;advanceDay=false;_resumeAt=now+DayCardDuration;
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
        _resumeAt=now+CapturePauseDuration+(Captures<3?DayCardDuration:0);
        if (Captures == 3) Winner = Result.Monster;
        else
        {
            Transitioning = true; advanceDay=true;

        }
        return true;
    }

    // Returns true once, so the Unity adapter can reposition the survivor.
    public bool Advance(double now)
    {
        if (!Transitioning || Winner != Result.None || now < _resumeAt) return false;
        Transitioning = false;
        HitsToday = 0;
        if(advanceDay)
        {
            Day++;
            if (Day == 2) Wounded = false;
        }
        advanceDay=false;
        return true;
    }

    public void FinishEscape()
    {
        if (CanAct) Winner = Result.Survivor;
    }
}
