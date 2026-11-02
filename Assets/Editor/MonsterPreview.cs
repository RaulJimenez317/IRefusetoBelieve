using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Local manual test role switching; runtime instances only, not a character-selection game system.</summary>
[InitializeOnLoad]
public static class MonsterPreview
{
    private static bool survivorControlled;
    private static int enterFrame = -1;
    static MonsterPreview() { EditorApplication.update += Tick; EditorApplication.playModeStateChanged += _ => survivorControlled = false; }
    [MenuItem("Tools/Monster/Manual Preview/Control Monster")]
    public static void Monster() => Select(null);
    [MenuItem("Tools/Monster/Manual Preview/Control Duelista")]
    public static void Duelista() => Select("Duelista");
    [MenuItem("Tools/Monster/Manual Preview/Control YoungBoy")]
    public static void YoungBoy() => Select("YoungBoy");
    [MenuItem("Tools/Monster/Manual Preview/Control Police")]
    public static void Police() => Select("police");
    private static void Select(string character)
    {
        if (!EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != MonsterSetup.Scene)
            throw new InvalidOperationException("Open MonsterTestScene and enter Play Mode first. No scene changes will be saved.");
        var monster = UnityEngine.Object.FindAnyObjectByType<MonsterMotor>(); var combat = monster.Combat;
        if (combat == null) throw new InvalidOperationException("Missing scene combat binding.");
        var survivor = combat.gameObject; var survivorInput = survivor.GetComponent<SurvivorInput>(); var monsterInput = monster.GetComponent<MonsterInput>();
        survivorInput.enabled = false; monsterInput.enabled = false;
        survivorControlled = character != null;
        if (survivorControlled) SurvivorCharacterSetup.ApplyVisual(survivor, character);
        var follow = Camera.main.GetComponent<FollowCamera>(); follow.enabled = false;
        var target = survivorControlled ? survivor.transform : monster.transform;
        MonsterSetup.Set(follow, "target", target);
        var pivot = survivorControlled ? new SerializedObject(survivor.GetComponent<LocalCrouch>()).FindProperty("cameraPivot").objectReferenceValue : monster.transform.Find("Camera pivot");
        MonsterSetup.Set(follow, "posturePivot", pivot); follow.enabled = true;
        monster.GetComponent<MonsterHUD>().enabled = !survivorControlled;
        survivor.GetComponent<SurvivorAbilityHUD>().enabled = survivorControlled;
        if (survivorControlled) survivorInput.enabled = true; else monsterInput.enabled = true;
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
        Debug.Log("Manual preview: " + (character ?? "Monster") + "; Enter requests the monster's timed attack when controlling a survivor. Play Mode changes are not saved.");
    }
    private static void Tick()
    {
        if (!survivorControlled || !EditorApplication.isPlaying || !Application.isFocused || Keyboard.current == null
            || !Keyboard.current.enterKey.wasPressedThisFrame || enterFrame == Time.frameCount) return;
        enterFrame = Time.frameCount;
        UnityEngine.Object.FindAnyObjectByType<MonsterAttack>()?.TryAttack();
    }
}
