using UnityEngine;

/// <summary>Local authority adapter. Round roots are disposable; only SeriesState survives between rounds.</summary>
public sealed class LocalSeriesSession : MonoBehaviour
{
    [SerializeField] private GameObject roundTemplate;
    [SerializeField] private Camera menuCamera;
    private GameObject roundInstance;
    private LocalCombat combat;
    private LocalPlayerMovement survivor;
    private MonsterMotor monster;
    private FollowCamera follow;
    private string previousPuzzleLayout = "";
    private string previousPuzzleCode = "";
    public SeriesState State { get; private set; } = new();
    public int ObservedPlayer { get; private set; } = 1;
    public LocalCombat Combat => combat;
    public GameObject RoundInstance => roundInstance;
    public string Notice { get; private set; } = "";
    private void Update()
    {
        if (State.Current != SeriesState.Phase.Playing || combat == null || combat.State.Winner == LocalCombatState.Result.None) return;
        State.CompleteRound(State.Round, combat.State.Winner == LocalCombatState.Result.Survivor ? SeriesState.Role.Survivor : SeriesState.Role.Monster);
        SetControl(false); Notice = "Ronda terminada";
    }
    public bool Advance()
    {
        switch (State.Current)
        {
            case SeriesState.Phase.Start: return State.Begin();
            case SeriesState.Phase.AssigningRoles:
            case SeriesState.Phase.PreparingDecider: return State.AssignRoles(Random.Range(1, 3));
            case SeriesState.Phase.PreparingRound: return PrepareRound();
            case SeriesState.Phase.SwitchingRoles:
            case SeriesState.Phase.RoundResult: return State.Continue();
            default: return false;
        }
    }
    private bool PrepareRound()
    {
        if (roundTemplate == null || roundTemplate.activeSelf) { Notice = "Falta una plantilla de ronda inactiva"; return false; }
        if (menuCamera != null) menuCamera.gameObject.SetActive(false);
        if (roundInstance != null) { roundInstance.SetActive(false); Destroy(roundInstance); }
        roundInstance = Instantiate(roundTemplate); roundInstance.name = "Round " + State.Round;
        combat = roundInstance.GetComponentInChildren<LocalCombat>(true);
        survivor = roundInstance.GetComponentInChildren<LocalPlayerMovement>(true);
        monster = roundInstance.GetComponentInChildren<MonsterMotor>(true);
        follow = roundInstance.GetComponentInChildren<FollowCamera>(true);
        if (combat == null || survivor == null || monster == null || follow == null)
        { Notice = "Plantilla incompleta"; roundInstance.SetActive(false); return false; }
        roundInstance.SetActive(true);
        monster.Combat = combat;
        var puzzles = roundInstance.GetComponentInChildren<MansionPuzzleWorld>();
        if (puzzles != null)
        {
            if (!puzzles.Initialize(previousPuzzleLayout, previousPuzzleCode))
            {
                Notice = puzzles.Notice; roundInstance.SetActive(false);
                if (menuCamera != null) menuCamera.gameObject.SetActive(true);
                return false;
            }
            previousPuzzleLayout = puzzles.Layout;
            previousPuzzleCode = puzzles.State.Code;
        }
        State.StartRound(); SetControl(true); Notice = "Ronda en curso"; return true;
    }
    public bool Observe(int player)
    {
        if ((player != 1 && player != 2) || State.Current != SeriesState.Phase.Playing) return false;
        ObservedPlayer = player; SetControl(true); return true;
    }
    // Local test command only; there is no AI or second simultaneous input stream.
    public bool RequestOpponentAttack() => State.Current == SeriesState.Phase.Playing && monster != null
        && State.RoleOf(ObservedPlayer) == SeriesState.Role.Survivor && monster.GetComponent<MonsterAttack>().TryAttack();
    private void SetControl(bool playing)
    {
        if (survivor == null || monster == null) return;
        var survivorInput = survivor.GetComponent<SurvivorInput>(); var monsterInput = monster.GetComponent<MonsterInput>();
        survivorInput.enabled = false; monsterInput.enabled = false;
        survivor.MovementLocked = !playing || !combat.CanSurvivorAct;
        monster.SessionLocked = !playing;
        if (!playing) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; return; }
        bool controlsSurvivor = State.RoleOf(ObservedPlayer) == SeriesState.Role.Survivor;
        var puzzles = roundInstance.GetComponentInChildren<MansionPuzzleWorld>();
        if (puzzles != null && puzzles.CodeTarget != null) puzzles.CloseCode();
        follow.Bind(controlsSurvivor ? survivor.transform : monster.transform,
            controlsSurvivor ? survivor.GetComponent<LocalCrouch>().CameraPivot : monster.transform.Find("Camera pivot"));
        monster.GetComponent<MonsterHUD>().enabled = !controlsSurvivor;
        survivor.GetComponent<SurvivorAbilityHUD>().enabled = controlsSurvivor;
        if (controlsSurvivor) survivorInput.enabled = true; else monsterInput.enabled = true;
    }
    public bool NewMatch()
    {
        if (!State.Restart()) return false;
        if (roundInstance != null) { roundInstance.SetActive(false); Destroy(roundInstance); }
        roundInstance = null; combat = null; survivor = null; monster = null; follow = null;
        if (menuCamera != null) menuCamera.gameObject.SetActive(true);
        ObservedPlayer = 1; Notice = "Nueva partida preparada"; return true;
    }
}
