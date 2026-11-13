using System;
using System.Collections.Generic;

/// <summary>Single-authority series rules. No Unity, input, networking or round gameplay state.</summary>
public sealed class SeriesState
{
    public enum Phase { Start, AssigningRoles, PreparingRound, Playing, RoundResult, SwitchingRoles, PreparingDecider, FinalResult }
    public enum Role { Survivor, Monster }
    public readonly struct RoundResult
    {
        public readonly int Round, SurvivorPlayer, Winner;
        public RoundResult(int round, int survivor, int winner) { Round = round; SurvivorPlayer = survivor; Winner = winner; }
    }
    private readonly List<RoundResult> results = new();
    public IReadOnlyList<RoundResult> Results => results.AsReadOnly();
    public Phase Current { get; private set; } = Phase.Start;
    public int Round { get; private set; }
    public int SurvivorPlayer { get; private set; }
    public int Winner { get; private set; }
    // Presentation replica, never used to execute series rules on a Client.
    public void ReadPresentation(Phase phase,int round,int survivor,int winner,int[] packedResults)
    {
        Current=phase;Round=round;SurvivorPlayer=survivor;Winner=winner;results.Clear();
        for(int i=0;i<packedResults.Length&&i<3;i++)if(packedResults[i]!=0)results.Add(new RoundResult(i+1,packedResults[i]/10,packedResults[i]%10));
    }
    public Role RoleOf(int player) { ValidatePlayer(player); return player == SurvivorPlayer ? Role.Survivor : Role.Monster; }
    public int Wins(int player) { ValidatePlayer(player); int count = 0; foreach (var result in results) if (result.Winner == player) count++; return count; }
    public bool Begin()
    {
        if (Current != Phase.Start) return false;
        Round = 1; Current = Phase.AssigningRoles; return true;
    }
    // The authority supplies one random draw; clients must not draw their own roles.
    public bool AssignRoles(int survivor)
    {
        ValidatePlayer(survivor);
        if (Current != Phase.AssigningRoles && Current != Phase.PreparingDecider) return false;
        SurvivorPlayer = survivor; Current = Phase.PreparingRound; return true;
    }
    public bool StartRound()
    { if (Current != Phase.PreparingRound) return false; Current = Phase.Playing; return true; }
    public bool CompleteRound(int round, Role winningRole)
    {
        if (Current != Phase.Playing || round != Round) return false;
        if (winningRole != Role.Survivor && winningRole != Role.Monster) throw new ArgumentOutOfRangeException(nameof(winningRole));
        int winner = winningRole == Role.Survivor ? SurvivorPlayer : 3 - SurvivorPlayer;
        results.Add(new RoundResult(Round, SurvivorPlayer, winner));
        if (Round == 3 || (results.Count == 2 && results[0].Winner == winner)) Winner = winner;
        Current = Phase.RoundResult; return true;
    }
    public bool Continue()
    {
        if (Current == Phase.RoundResult)
        {
            if (Winner != 0) Current = Phase.FinalResult;
            else Current = Round == 1 ? Phase.SwitchingRoles : Phase.PreparingDecider;
            if (Winner == 0) Round++;
            return true;
        }
        if (Current == Phase.SwitchingRoles)
        { SurvivorPlayer = 3 - SurvivorPlayer; Current = Phase.PreparingRound; return true; }
        return false;
    }
    public bool Restart()
    {
        if (Current != Phase.FinalResult) return false;
        results.Clear(); Round = SurvivorPlayer = Winner = 0; Current = Phase.Start; return true;
    }
    private static void ValidatePlayer(int player) { if (player != 1 && player != 2) throw new ArgumentOutOfRangeException(nameof(player)); }
}
