using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Small local series overlay; role switching is a test tool, not two simultaneous clients.</summary>
public sealed class SeriesHUD : MonoBehaviour
{
    private LocalSeriesSession session;
    private void Awake() => session = GetComponent<LocalSeriesSession>();
    private void Update()
    {
        if (Keyboard.current == null || session == null) return;
        if (Keyboard.current.f1Key.wasPressedThisFrame) session.Observe(1);
        if (Keyboard.current.f2Key.wasPressedThisFrame) session.Observe(2);
        if (Keyboard.current.enterKey.wasPressedThisFrame) session.RequestOpponentAttack();
    }
    private void OnGUI()
    {
        if (session == null) return;
        var state = session.State;
        float width = Mathf.Min(380, Screen.width * 0.43f);
        float x = Screen.width - width - 10;
        string role = state.SurvivorPlayer == 0 ? "Sin asignar" : state.RoleOf(session.ObservedPlayer) == SeriesState.Role.Survivor ? "Superviviente" : "Monstruo";
        GUI.Box(new Rect(x, 10, width, 80), $"Prueba local de dos jugadores — ronda {state.Round}/3\nJugador {session.ObservedPlayer}: {role} | F1/F2: alternar control\nVictorias: J1 {state.Wins(1)} — J2 {state.Wins(2)}");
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
        { if (state.Current == SeriesState.Phase.FinalResult) session.NewMatch(); else session.Advance(); }
    }
}
