using UnityEngine;

public sealed class CombatHUD : MonoBehaviour
{
    [SerializeField] private LocalCombat combat;
    private GUIStyle _style;

    private void OnGUI()
    {
        if (combat == null || !combat.enabled || combat.State == null) return;
        LocalCombatState state = combat.State;
        _style ??= new GUIStyle(GUI.skin.box) { fontSize = 16, wordWrap = true, alignment = TextAnchor.MiddleCenter };
        string status = state.Winner == LocalCombatState.Result.Monster ? "VICTORIA DEL MONSTRUO — 3 capturas. Partida terminada."
            : state.Winner == LocalCombatState.Result.Survivor ? "VICTORIA DEL SUPERVIVIENTE — Partida terminada."
            : state.Transitioning ? "Capturado. Nuevo día en 1 segundo…"
            : state.Wounded ? "Herido — velocidad al 80 %" : "Sin heridas — velocidad al 100 %";
        float width = Mathf.Min(640f, Screen.width - 24f);
        GUI.Box(new Rect((Screen.width - width) / 2f, 82f, width, 100f),
            $"Día {state.Day} · Impactos {state.HitsToday}/2 · Capturas {state.Captures}/3\n{status}\nEnter: ataque del monstruo inmóvil (alcance 1,8 m)", _style);
    }
}
