using UnityEngine;

public sealed class MonsterHUD : MonoBehaviour
{
    private static readonly string[] Zones = { "Piso 1", "Piso 2", "Jardín", "Sótano" };
    private GUIStyle panel;
    private void OnGUI()
    {
        if(MansionRoundUI.OwnsPresentation)return;
        var abilities = GetComponent<MonsterAbilities>(); var status = GetComponent<LocalMonsterStatus>();
        if (abilities == null || status == null) return;
        panel ??= new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleCenter };
        float width = Mathf.Min(360, Screen.width * .46f);
        GUI.Box(new Rect(10, 10, width, 150), "MONSTRUO\nClic izquierdo · atacar\n"
            + "1–4 · " + Zones[abilities.SelectedZone] + "\nQ · Portal " + Available(abilities.PortalRemaining)
            + "\nF · Trampa " + Available(abilities.TrapRemaining) + "  " + abilities.ActiveTraps + "/" + abilities.TrapLimit
            + "\n" + (status.IsStunned ? "Aturdido: " + status.Remaining.ToString("0.0") + " s" : abilities.IsBusy ? "Canalizando" : "Disponible")
            + "\n" + abilities.Notice, panel);
        var combat = GetComponent<MonsterMotor>().Combat;
        if (combat != null && combat.State != null)
            GUI.Box(new Rect(10, 165, width, 48), $"Día {combat.State.Day} · Capturas {combat.State.Captures}/3", panel);
    }
    private static string Available(float seconds) => seconds > 0 ? seconds.ToString("0.0") + " s" : "Lista";
}
