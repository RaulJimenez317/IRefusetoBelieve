using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Small local series overlay; role switching is a test tool, not two simultaneous clients.</summary>
public sealed class SeriesHUD : MonoBehaviour
{
    private LocalSeriesSession session;
    private GUIStyle title, body, panel, actionButton;
    private void Awake() => session = GetComponent<LocalSeriesSession>();
    private void Update()
    {
        if (Keyboard.current == null || session == null || InGameMenu.BlocksGameplay) return;
        if(session.Puzzles!=null && (session.Puzzles.CodeTarget!=null || session.Puzzles.ReplacementTarget!=null))return;
        if (Keyboard.current.f2Key.wasPressedThisFrame) session.Observe(1);
        if (Keyboard.current.f3Key.wasPressedThisFrame) session.Observe(2);
        if (Keyboard.current.enterKey.wasPressedThisFrame) session.RequestOpponentAttack();
    }
    private void OnGUI()
    {
        if(MansionRoundUI.OwnsPresentation)return;
        if (session == null) return;
        if (session.HasCharacterSelection)
        {
            DrawMansionSeries();
            return;
        }
        var state = session.State;
        float width = Mathf.Min(380, Screen.width * 0.43f);
        float x = Screen.width - width - 10;
        string role = state.SurvivorPlayer == 0 ? "Sin asignar" : state.RoleOf(session.ObservedPlayer) == SeriesState.Role.Survivor ? "Superviviente" : "Monstruo";
        GUI.Box(new Rect(x, 10, width, 80), $"Prueba local de dos jugadores — ronda {state.Round}/3\nJugador {session.ObservedPlayer}: {role} | F2/F3: alternar control\nVictorias: J1 {state.Wins(1)} — J2 {state.Wins(2)}");
        if (state.Current == SeriesState.Phase.Playing)
        {
            if (session.RoundInstance != null && session.RoundInstance.GetComponentInChildren<MansionPuzzleWorld>() != null) return;
            if (state.RoleOf(session.ObservedPlayer) == SeriesState.Role.Survivor && session.Combat != null)
            {
                var exploration = session.Combat.GetComponent<LocalExploration>();
                string objective = exploration.DoorOpened ? "Busca la salida verde" : exploration.HasKey ? "Llave obtenida: abre la puerta azul" : "Busca la llave dorada";
                string prompt = exploration.GetTarget() switch
                {
                    LocalExploration.Target.Key => "E: recoger",
                    LocalExploration.Target.Door => exploration.HasKey ? "Clic izquierdo: abrir" : "Necesitas la llave",
                    LocalExploration.Target.Exit => "Clic izquierdo: escapar",
                    _ => ""
                };
                GUI.Box(new Rect(x, 100, width, 70), objective + "\n" + prompt + "\n" + (session.Combat.State.Wounded ? "Herido" : "Sin heridas"));
            }
            return;
        }
        string message = state.Current == SeriesState.Phase.Start ? "Inicio de partida"
            : state.Current == SeriesState.Phase.AssigningRoles ? "Asignación aleatoria de roles"
            : state.Current == SeriesState.Phase.PreparingRound ? "Preparar ronda " + state.Round
            : state.Current == SeriesState.Phase.SwitchingRoles ? "Intercambio: ambos jugadores cambian de rol"
            : state.Current == SeriesState.Phase.PreparingDecider ? "Ronda decisiva: roles aleatorios"
            : state.Current == SeriesState.Phase.FinalResult ? "Ganador de la partida: Jugador " + state.Winner
            : "Resultado de ronda";
        foreach (var result in state.Results) message += $"\nRonda {result.Round}: ganó Jugador {result.Winner}";
        if (!string.IsNullOrEmpty(session.Notice)) message += "\n" + session.Notice;
        GUI.Box(new Rect(x, 100, width, 155), message);
        if (GUI.Button(new Rect(x + 10, 265, width - 20, 35), state.Current == SeriesState.Phase.FinalResult ? "Nueva partida" : "Continuar"))
        { if (LocalStartFlow.Instance != null) LocalStartFlow.Instance.ContinueSeries(session);
            else if (state.Current == SeriesState.Phase.FinalResult) session.NewMatch(); else session.Advance(); }
    }

    private void DrawMansionSeries()
    {
        var state = session.State;
        var gold = new Color(.92f, .79f, .56f);
        title ??= new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        title.normal.textColor = gold;
        body ??= new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        body.normal.textColor = new Color(.92f, .89f, .84f);
        panel ??= new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10) };
        actionButton ??= new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold, wordWrap = true };
        string score = $"{PlayerName(1)}  {state.Wins(1)}   \u00b7   {state.Wins(2)}  {PlayerName(2)}";
        if (state.Current == SeriesState.Phase.Playing)
        {
            float width = Mathf.Min(315, Screen.width - 20);
            string role = state.SurvivorPlayer == session.ObservedPlayer ? ProfileName(session.ProfileOf(session.ObservedPlayer)) : "Monstruo";
            GUILayout.BeginArea(new Rect(Screen.width - width - 10, 10, width, 125), panel);
            GUILayout.Label($"Ronda {state.Round} \u00b7 {PlayerName(session.ObservedPlayer)} \u00b7 {role}", body);
            GUILayout.Label(score, body);
            if (Cursor.lockState == CursorLockMode.Locked)
                GUILayout.Label("Esc · liberar cursor para cambiar de jugador", body);
            else if (session.Puzzles == null || session.Puzzles.CodeTarget == null)
            {
                if (GUILayout.Button($"Controlar {PlayerName(3 - session.ObservedPlayer)}", actionButton, GUILayout.Height(26)))
                    session.Observe(3 - session.ObservedPlayer);
                GUILayout.Label("F1 · recuperar el control", body);
            }
            GUILayout.EndArea();
            return;
        }

        float menuWidth = Mathf.Min(510, Screen.width - 20);
        float left = (Screen.width - menuWidth) / 2;
        float top = Mathf.Max(10, (Screen.height - 300) / 3f);
        var previousColor = GUI.color;
        GUI.color = gold;
        GUI.DrawTexture(new Rect(left, top, menuWidth, 2), Texture2D.whiteTexture);
        GUI.color = previousColor;
        GUILayout.BeginArea(new Rect(left, top + 6, menuWidth, Screen.height - top - 16));
        GUILayout.Label("I REFUSE TO BELIEVE", title);
        GUILayout.Label(score, body);
        GUILayout.Space(6);
        string heading = state.Current switch
        {
            SeriesState.Phase.Start => "Serie local · controles compartidos",
            SeriesState.Phase.AssigningRoles => "Sorteo de roles",
            SeriesState.Phase.PreparingRound => $"Preparación · ronda {state.Round}",
            SeriesState.Phase.SwitchingRoles => "Intercambio de roles",
            SeriesState.Phase.PreparingDecider => "Ronda decisiva",
            SeriesState.Phase.FinalResult => $"{PlayerName(state.Winner)} gana la serie",
            _ => "Resultado de ronda"
        };
        GUILayout.Label(heading, title);
        if (state.Current == SeriesState.Phase.PreparingRound)
        {
            int player = state.SurvivorPlayer;
            GUILayout.Label($"Superviviente · Jugador {player}   |   Monstruo · Jugador {3 - player}", body);
            GUILayout.BeginHorizontal();
            foreach (LocalSeriesSession.Profile profile in Profiles)
            {
                string name = ProfileName(profile);
                if (profile == session.ProfileOf(player)) name = "✓ " + name;
                if (GUILayout.Button(name, actionButton, GUILayout.Height(32))) session.SelectProfile(player, profile);
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("Q · " + AbilityName(session.ProfileOf(player)), body);
        }
        foreach (var result in state.Results)
        {
            string outcome = result.Winner == result.SurvivorPlayer ? "Escape" : "Tres capturas";
            GUILayout.Label($"Ronda {result.Round} \u00b7 {PlayerName(result.Winner)} \u00b7 {outcome}", body);
        }
        if (!string.IsNullOrEmpty(session.Notice)) GUILayout.Label(session.Notice, body);
        string action = state.Current switch
        {
            SeriesState.Phase.Start => "Comenzar serie",
            SeriesState.Phase.AssigningRoles or SeriesState.Phase.PreparingDecider => "Sortear roles",
            SeriesState.Phase.PreparingRound => "Entrar en la mansión",
            SeriesState.Phase.SwitchingRoles => "Intercambiar roles",
            SeriesState.Phase.FinalResult => "Nueva serie",
            _ => "Continuar"
        };
        GUILayout.Space(10);
        if (GUILayout.Button(action, actionButton, GUILayout.Height(36)))
        {
            if (LocalStartFlow.Instance != null) LocalStartFlow.Instance.ContinueSeries(session);
            else if (state.Current == SeriesState.Phase.FinalResult) session.NewMatch();
            else session.Advance();
        }
        GUILayout.EndArea();
    }

    private static string PlayerName(int player) => LocalStartFlow.Instance != null
        ? LocalStartFlow.Instance.PlayerName(player) : "Jugador " + player;

    private static readonly LocalSeriesSession.Profile[] Profiles =
        { LocalSeriesSession.Profile.Duelista, LocalSeriesSession.Profile.YoungBoy, LocalSeriesSession.Profile.Police };

    private static string ProfileName(LocalSeriesSession.Profile profile) => profile switch
    {
        LocalSeriesSession.Profile.YoungBoy => "YoungBoy",
        LocalSeriesSession.Profile.Police => "Police",
        _ => "Duelista"
    };

    private static string AbilityName(LocalSeriesSession.Profile profile) => profile switch
    {
        LocalSeriesSession.Profile.YoungBoy => "Evasión",
        LocalSeriesSession.Profile.Police => "Pistola",
        _ => "Parry"
    };
}
