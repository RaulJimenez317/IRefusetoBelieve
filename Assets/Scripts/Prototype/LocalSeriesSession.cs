using UnityEngine;

/// <summary>Local authority adapter. Round roots are disposable; only SeriesState survives between rounds.</summary>
public sealed class LocalSeriesSession : MonoBehaviour
{
    [SerializeField] private GameObject roundTemplate;
    [SerializeField] private Camera menuCamera;
    [SerializeField] private GameObject youngBoyPrefab;
    [SerializeField] private GameObject policePrefab;
    public enum Profile { Duelista, YoungBoy, Police }
    private readonly Profile[] profiles = new Profile[2];
    public bool HasCharacterSelection => youngBoyPrefab != null && policePrefab != null;
    public Profile ProfileOf(int player) => profiles[player - 1];
    public bool SelectProfile(int player, Profile profile)
    {
        if (State.Current != SeriesState.Phase.PreparingRound || player != State.SurvivorPlayer
            || !HasCharacterSelection || profile < Profile.Duelista || profile > Profile.Police) return false;
        profiles[player - 1] = profile;
        return true;
    }
    public GameObject RoundTemplate => roundTemplate;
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
    public MansionPuzzleWorld Puzzles { get; private set; }
    public GameObject RoundInstance => roundInstance;
    public string Notice { get; private set; } = "";
    // Read-only facade for the existing HUD. This MonoBehaviour stays disabled online;
    // OnlineRound owns updates and only the Host holds the real SeriesState instance.
    public void BindOnlinePresentation(SeriesState state,LocalCombat roundCombat,MansionPuzzleWorld puzzles,GameObject root,int seat)
    { State=state;combat=roundCombat;Puzzles=puzzles;roundInstance=root;ObservedPlayer=seat;enabled=false; }
    private void Awake()
    {
        if(OnlineSessionController.Instance!=null && OnlineSessionController.Instance.GameplayRequested)
        { foreach(var component in GetComponents<MonoBehaviour>())component.enabled=false;return; }
        if (LocalStartFlow.Instance != null && LocalStartFlow.Instance.Current == LocalStartFlow.Step.Gameplay)
        {
            State = LocalStartFlow.Instance.State;
            previousPuzzleLayout = LocalStartFlow.Instance.PreviousLayout;
            previousPuzzleCode = LocalStartFlow.Instance.PreviousCode;
        }
    }
    private void Update()
    {
        if (State.Current != SeriesState.Phase.Playing || combat == null || combat.State.Winner == LocalCombatState.Result.None) return;
        State.CompleteRound(State.Round, combat.State.Winner == LocalCombatState.Result.Survivor ? SeriesState.Role.Survivor : SeriesState.Role.Monster);
        SetControl(false); Notice = "Ronda terminada";
    }
    public bool Advance()
    {
        if(OnlineRound.Instance!=null)return OnlineRound.Instance.Request("continue");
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
        if (roundInstance != null) { roundInstance.SetActive(false); Destroy(roundInstance); }
        roundInstance = Instantiate(roundTemplate); roundInstance.name = "Round " + State.Round;
        combat = roundInstance.GetComponentInChildren<LocalCombat>(true);
        survivor = roundInstance.GetComponentInChildren<LocalPlayerMovement>(true);
        monster = roundInstance.GetComponentInChildren<MonsterMotor>(true);
        follow = roundInstance.GetComponentInChildren<FollowCamera>(true);
        if (combat == null || survivor == null || monster == null || follow == null)
        { Notice = "Plantilla incompleta"; roundInstance.SetActive(false); return false; }
        if (!ApplyProfile())
        {
            Notice = "El personaje elegido no está configurado.";
            return false;
        }
        if (menuCamera != null) menuCamera.gameObject.SetActive(false);
        roundInstance.SetActive(true);
        GameAudio.RefreshListener();
        monster.Combat = combat;
        var puzzles = roundInstance.GetComponentInChildren<MansionPuzzleWorld>();
        Puzzles = puzzles;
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
        var dailySpawns=roundInstance.GetComponentInChildren<RoundDaySpawns>();
        if(dailySpawns!=null && !dailySpawns.Prepare(combat,survivor,monster))
        { Notice=dailySpawns.Notice;roundInstance.SetActive(false);if(menuCamera!=null)menuCamera.gameObject.SetActive(true);return false; }
        State.StartRound();
        if(dailySpawns!=null)combat.State.PresentFirstDay(Time.timeAsDouble);
        SetControl(true); Notice = "Ronda en curso"; return true;
    }
    private bool ApplyProfile()
    {
        var profile = ProfileOf(State.SurvivorPlayer);
        if (profile == Profile.Duelista) return true;
        var prefab = profile == Profile.YoungBoy ? youngBoyPrefab : policePrefab;
        if (prefab == null) return false;
        var sourceDriver = prefab.GetComponent<SurvivorAnimationDriver>();
        var driver = survivor.GetComponent<SurvivorAnimationDriver>();
        var original = driver != null ? driver.VisualAnimator : null;
        var source = sourceDriver != null ? sourceDriver.VisualAnimator : null;
        var sourceAbility = prefab.GetComponent<SurvivorAbilities>();
        var ability = survivor.GetComponent<SurvivorAbilities>();
        if (original == null || source == null || sourceAbility == null || sourceAbility.AnimationSet == null || ability == null)
            return false;
        var visual = Instantiate(source, original.transform.parent, false);
        original.gameObject.SetActive(false);
        driver.BindVisual(visual);
        ability.Configure(profile == Profile.YoungBoy ? SurvivorAbilityState.Kind.Dodge : SurvivorAbilityState.Kind.Pistol,
            sourceAbility.AnimationSet);
        Destroy(original.gameObject);
        return true;
    }
    public bool Observe(int player)
    {
        if(OnlineRound.Instance!=null)return false;
        if ((player != 1 && player != 2) || State.Current != SeriesState.Phase.Playing) return false;
        ObservedPlayer = player; SetControl(true); return true;
    }
    // Local test command only; there is no AI or second simultaneous input stream.
    public bool RequestOpponentAttack() => State.Current == SeriesState.Phase.Playing && monster != null
        && State.RoleOf(ObservedPlayer) == SeriesState.Role.Survivor && monster.GetComponent<MonsterAttack>().TryAttack();
    private void SetControl(bool playing)
    {
        if (survivor == null || monster == null) return;
        if(Puzzles!=null && Puzzles.ReplacementTarget!=null)Puzzles.CancelReplacement();
        var survivorInput = survivor.GetComponent<SurvivorInput>(); var monsterInput = monster.GetComponent<MonsterInput>();
        survivorInput.enabled = false; monsterInput.enabled = false;
        survivor.MovementLocked = !playing || !combat.CanSurvivorAct;
        monster.SessionLocked = !playing;
        if (!playing) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; return; }
        bool controlsSurvivor = State.RoleOf(ObservedPlayer) == SeriesState.Role.Survivor;
        var puzzles = Puzzles;
        if (puzzles != null && puzzles.CodeTarget != null) puzzles.CloseCode();
        follow.Bind(controlsSurvivor ? survivor.transform : monster.transform,
            controlsSurvivor ? survivor.GetComponent<LocalCrouch>().CameraPivot : monster.transform.Find("Camera pivot"));
        monster.GetComponent<MonsterHUD>().enabled = !controlsSurvivor;
        survivor.GetComponent<SurvivorAbilityHUD>().enabled = controlsSurvivor;
        if (controlsSurvivor) survivorInput.enabled = true; else monsterInput.enabled = true;
    }
    public bool NewMatch()
    {
        if(OnlineRound.Instance!=null)return OnlineRound.Instance.Request("continue");
        if (!State.Restart()) return false;
        if (roundInstance != null) { roundInstance.SetActive(false); Destroy(roundInstance); }
        roundInstance = null; combat = null; survivor = null; monster = null; follow = null; Puzzles = null;
        profiles[0] = profiles[1] = Profile.Duelista;
        if (menuCamera != null) menuCamera.gameObject.SetActive(true);
        ObservedPlayer = 1; Notice = "Nueva partida preparada"; return true;
    }
}
