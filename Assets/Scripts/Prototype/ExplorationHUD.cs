using UnityEngine;

/// <summary>Temporary screen-space prompts; no gameplay state is changed here.</summary>
public sealed class ExplorationHUD : MonoBehaviour
{
    [SerializeField] private LocalExploration exploration;
    private GUIStyle _style;

    private void OnGUI()
    {
        if (exploration == null || !exploration.enabled || exploration.InteractionBlocked) return;
        _style ??= new GUIStyle(GUI.skin.box)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        float width = Mathf.Min(640f, Screen.width - 24f);
        string objective = exploration.Completed ? "¡Recorrido completado! Has alcanzado la salida."
            : exploration.DoorOpened ? "Puerta desbloqueada. Cruza y busca la salida verde."
            : exploration.HasKey ? "Llave recogida. Busca la puerta azul al norte."
            : "Acércate a la llave dorada. WASD: moverse · E: recoger � Clic izquierdo: interactuar";
        GUI.Box(new Rect((Screen.width - width) / 2f, 12f, width, 64f), objective, _style);

        string prompt = exploration.GetTarget() switch
        {
            LocalExploration.Target.Key => "E — Recoger llave",
            LocalExploration.Target.Door => exploration.HasKey
                ? "E — Desbloquear puerta" : "Puerta cerrada: necesitas la llave.",
            LocalExploration.Target.Exit => "E — Completar recorrido",
            _ => ""
        };
        if (Time.unscaledTime < exploration.NoticeUntil)
            prompt = exploration.LastNotice switch
            {
                LocalExploration.Notice.KeyCollected => "Llave recogida.",
                LocalExploration.Notice.KeyRequired => "Puerta cerrada: necesitas la llave.",
                LocalExploration.Notice.DoorOpened => "Puerta desbloqueada. Puedes pasar.",
                _ => prompt
            };
        if (exploration.Completed) prompt = "¡Recorrido completado!";
        if (prompt.Length > 0)
            GUI.Box(new Rect((Screen.width - width) / 2f, Screen.height - 76f, width, 64f), prompt, _style);
    }
}
