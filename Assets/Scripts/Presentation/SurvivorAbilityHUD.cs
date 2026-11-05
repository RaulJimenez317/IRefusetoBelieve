using UnityEngine;

/// <summary>Small prototype indicator consistent with the existing IMGUI HUD.</summary>
[RequireComponent(typeof(SurvivorAbilities))]
public sealed class SurvivorAbilityHUD : MonoBehaviour
{
    private SurvivorAbilities ability;
    private GUIStyle style;
    private void Awake() => ability = GetComponent<SurvivorAbilities>();
    private void OnGUI()
    {
        if(MansionRoundUI.OwnsPresentation)return;
        if (ability.State == null) return;
        style ??= new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        var state = ability.State;
        double remaining = state.Remaining(Time.timeAsDouble);
        string name = state.Ability == SurvivorAbilityState.Kind.Parry ? "Parry" : state.Ability == SurvivorAbilityState.Kind.Dodge ? "Evasión" : "Pistola";
        string status = !ability.Allowed ? "No disponible" : state.Ability == SurvivorAbilityState.Kind.Pistol && state.Ammo == 0 ? "Sin munición" : remaining > 0 ? $"Recarga {remaining:0.0}s" : "Disponible";
        string ammo = state.Ability == SurvivorAbilityState.Kind.Pistol ? $" · Munición {state.Ammo}" : "";
        GUI.Box(new Rect(12, Screen.height - 90, Mathf.Min(480, Screen.width - 24), 78), $"Q · {name} · {status}{ammo}\n{ability.Notice}", style);
        if (state.Ability == SurvivorAbilityState.Kind.Pistol) GUI.Label(new Rect(Screen.width / 2 - 6, Screen.height / 2 - 12, 24, 24), "+");
        var combat = GetComponent<LocalCombat>();
        if (combat != null && combat.MonsterStatus != null && combat.MonsterStatus.IsStunned)
            GUI.Box(new Rect(12, Screen.height - 122, 260, 28), $"Monstruo aturdido: {combat.MonsterStatus.Remaining:0.0}s");
    }
}
