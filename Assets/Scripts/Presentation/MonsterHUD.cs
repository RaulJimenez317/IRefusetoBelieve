using UnityEngine;

public sealed class MonsterHUD : MonoBehaviour
{
    private void OnGUI()
    {
        var abilities = GetComponent<MonsterAbilities>(); var status = GetComponent<LocalMonsterStatus>();
        if (abilities == null || status == null) return;
        string[] zones = { "Piso 1", "Piso 2", "Jardín", "Sótano" };
        GUI.Box(new Rect(15, 15, 370, 145), "Monstruo — WASD / Shift / ratón\nClic izquierdo: ataque\n"
            + "1–4: destino " + zones[abilities.SelectedZone] + " | Q: Portal " + Available(abilities.PortalRemaining)
            + "\nF: Trampa " + Available(abilities.TrapRemaining) + " | " + abilities.ActiveTraps + "/" + abilities.TrapLimit
            + "\n" + (status.IsStunned ? "Aturdido: " + status.Remaining.ToString("0.0") + " s" : abilities.IsBusy ? "Canalizando" : "Disponible")
            + "\n" + abilities.Notice);
        var combat = GetComponent<MonsterMotor>().Combat;
        if (combat != null && combat.State != null)
            GUI.Box(new Rect(15, 165, 370, 55), "Día " + combat.State.Day + " | Heridas " + combat.State.HitsToday
                + " | Capturas " + combat.State.Captures + "/3\nResultado: " + combat.State.Winner);
    }
    private static string Available(float seconds) => seconds > 0 ? seconds.ToString("0.0") + " s" : "Lista";
}
