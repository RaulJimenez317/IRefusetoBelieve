using System;
using UnityEditor;
using UnityEngine;

/// <summary>Editor-only survivor profiles for two simulated player identities. Never saves assets or scenes.</summary>
[InitializeOnLoad]
public static class LocalSeriesPreview
{
    private static bool enabled;
    private static string player1 = "Duelista", player2 = "Duelista", applied;
    private static GameObject lastRound;
    static LocalSeriesPreview()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += _ => { enabled = false; lastRound = null; applied = null; player1 = player2 = "Duelista"; };
    }
    [MenuItem("Tools/Local Match/Observed Player Survivor/Duelista")]
    public static void Duelista() => Select("Duelista");
    [MenuItem("Tools/Local Match/Observed Player Survivor/YoungBoy")]
    public static void YoungBoy() => Select("YoungBoy");
    [MenuItem("Tools/Local Match/Observed Player Survivor/Police")]
    public static void Police() => Select("police");
    [MenuItem("Tools/Local Match/Observe Player 1")]
    public static void ObservePlayer1() => Observe(1);
    [MenuItem("Tools/Local Match/Observe Player 2")]
    public static void ObservePlayer2() => Observe(2);
    private static void Observe(int player)
    {
        var session = UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        if (!EditorApplication.isPlaying || session == null || !session.Observe(player))
            throw new InvalidOperationException("Start a round in LocalSeriesTestScene first.");
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
    }
    private static void Select(string character)
    {
        var session = UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        if (!EditorApplication.isPlaying || session == null) throw new InvalidOperationException("Enter Play Mode in LocalSeriesTestScene first.");
        if (session.ObservedPlayer == 1) player1 = character; else player2 = character;
        enabled = true; Tick(); Debug.Log("Local test survivor profile for player " + session.ObservedPlayer + ": " + character + ". Runtime only; changing profile resets that ability configuration.");
    }
    private static void Tick()
    {
        if (!enabled || !EditorApplication.isPlaying) return;
        var session = UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        if (session == null || session.State.Current != SeriesState.Phase.Playing || session.Combat == null) return;
        string profile = session.State.SurvivorPlayer == 1 ? player1 : player2;
        if (session.RoundInstance == lastRound && applied == profile) return;
        var follow = session.RoundInstance.GetComponentInChildren<FollowCamera>(); follow.enabled = false;
        SurvivorCharacterSetup.ApplyVisual(session.Combat.gameObject, profile);
        follow.enabled = true; lastRound = session.RoundInstance; applied = profile;
    }
}
