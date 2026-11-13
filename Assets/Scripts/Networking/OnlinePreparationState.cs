using System;

/// <summary>Host-owned preparation only. SeriesState remains the sole series rules engine.</summary>
public sealed class OnlinePreparationState
{
    public enum Stage { Lobby, Ceremony, Choosing, Countdown, Prepared }
    public SeriesState Series { get; } = new();
    public Stage Current { get; private set; }
    public int Epoch { get; private set; }
    public double StartsAt { get; private set; }
    private readonly string[] names = new string[2];
    private readonly bool[] acknowledged = new bool[2], ready = new bool[2];
    private readonly int[] profiles = { -1, -1 };
    public string Name(int seat) => names[seat - 1];
    public bool Connected(int seat) => !string.IsNullOrEmpty(Name(seat));
    public bool Acknowledged(int seat) => acknowledged[seat - 1];
    public bool Ready(int seat) => ready[seat - 1];
    public int Profile(int seat) => profiles[seat - 1];
    public bool Join(int seat, string name, Func<int> draw)
    {
        if (seat < 1 || seat > 2 || Current != Stage.Lobby || Connected(seat)) return false;
        names[seat - 1] = CleanName(name, seat);
        if (Connected(1) && Connected(2))
        {
            Series.Begin(); Series.AssignRoles(draw()); MoveTo(Stage.Ceremony);
        }
        return true;
    }
    public bool Acknowledge(int seat, int epoch)
    {
        if (!Valid(seat, epoch) || Current != Stage.Ceremony || acknowledged[seat - 1]) return false;
        acknowledged[seat - 1] = true;
        if (acknowledged[0] && acknowledged[1]) MoveTo(Stage.Choosing);
        return true;
    }
    public bool Confirm(int seat, int epoch, int profile, double now)
    {
        if (!Valid(seat, epoch) || Current != Stage.Choosing || ready[seat - 1]) return false;
        if (Series.RoleOf(seat) == SeriesState.Role.Survivor)
        {
            if (profile < 0 || profile > 2) return false;
            profiles[seat - 1] = profile;
        }
        ready[seat - 1] = true;
        if (ready[0] && ready[1]) { StartsAt = now + 3; MoveTo(Stage.Countdown); }
        return true;
    }
    public bool Advance(double now)
    {
        if (Current != Stage.Countdown || now < StartsAt) return false;
        MoveTo(Stage.Prepared); return true;
    }
    // Called only by the authoritative round adapter after both continuation votes.
    public bool PrepareFollowingRound(Func<int> draw)
    {
        if (Series.Current != SeriesState.Phase.RoundResult) return false;
        Series.Continue();
        if (Series.Current == SeriesState.Phase.FinalResult) return false;
        if (Series.Current == SeriesState.Phase.SwitchingRoles) Series.Continue();
        else if (Series.Current == SeriesState.Phase.PreparingDecider) Series.AssignRoles(draw());
        Array.Clear(acknowledged, 0, 2); Array.Clear(ready, 0, 2);
        profiles[0] = profiles[1] = -1; MoveTo(Stage.Ceremony); return true;
    }
    public bool PrepareNewSeries(Func<int> draw)
    {
        if(!Series.Restart())return false;
        Series.Begin();Series.AssignRoles(draw());
        Array.Clear(acknowledged,0,2);Array.Clear(ready,0,2);profiles[0]=profiles[1]=-1;
        MoveTo(Stage.Ceremony);return true;
    }
    private bool Valid(int seat, int epoch) => seat >= 1 && seat <= 2 && epoch == Epoch && Connected(1) && Connected(2);
    private void MoveTo(Stage stage) { Current = stage; Epoch++; }
    public static string CleanName(string name, int seat)
    {
        name = (name ?? "").Trim();
        name = System.Text.RegularExpressions.Regex.Replace(name, @"[\p{C}<>]", "");
        return name.Length == 0 ? (seat == 1 ? "Jugador A" : "Jugador B") : name.Substring(0, Math.Min(24, name.Length));
    }
}
