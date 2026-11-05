using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Single-screen local preparation. SeriesState alone decides roles and results.</summary>
public sealed class LocalStartFlow : MonoBehaviour
{
    public enum Step { Ceremony, Monster, Handoff, Survivor, Countdown, Gameplay }
    public static LocalStartFlow Instance { get; private set; }
    public SeriesState State { get; private set; } = new();
    public Step Current { get; private set; }
    public string NameA { get; private set; } = "Jugador A";
    public string NameB { get; private set; } = "Jugador B";
    public bool MonsterReady { get; private set; }
    public bool SurvivorReady { get; private set; }
    private readonly LocalSeriesSession.Profile[] profiles = new LocalSeriesSession.Profile[2];
    public string PreviousLayout { get; private set; } = "";
    public string PreviousCode { get; private set; } = "";
    private bool loading;
    private int previousSurvivor;
    private GameObject overlay;
    private Camera presentationCamera;
    public string PlayerName(int seat) => seat == 1 ? NameA : NameB;
    public LocalSeriesSession.Profile ProfileOf(int seat) => profiles[seat - 1];

    public static void BeginNew(string nameA = "Jugador A", string nameB = "Jugador B")
    {
        if (Instance != null) return;
        var flow = new GameObject("Local preparation coordinator").AddComponent<LocalStartFlow>();
        flow.NameA = string.IsNullOrWhiteSpace(nameA) ? "Jugador A" : nameA.Trim();
        flow.NameB = string.IsNullOrWhiteSpace(nameB) ? "Jugador B" : nameB.Trim();
        flow.State.Begin();
        flow.State.AssignRoles(UnityEngine.Random.Range(1, 3));
        flow.Load("RoleAssignmentScene", Step.Ceremony);
    }
    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this; DontDestroyOnLoad(gameObject);
        presentationCamera = new GameObject("Local UI background camera").AddComponent<Camera>();
        presentationCamera.transform.SetParent(transform, false);
        presentationCamera.clearFlags=CameraClearFlags.SolidColor; presentationCamera.backgroundColor=new Color32(16,14,14,255);
        presentationCamera.cullingMask=0; presentationCamera.depth=-100;
        SceneManager.sceneLoaded += Loaded;
    }
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= Loaded;
        if (Instance == this) Instance = null;
    }
    private void Load(string scene, Step step)
    {
        if (loading) return;
        loading = true; Current = step;
        presentationCamera.enabled=step!=Step.Gameplay;
        SceneManager.LoadSceneAsync(scene);
    }
    private void Loaded(Scene scene, LoadSceneMode mode) => StartCoroutine(Bind(scene.name));
    private IEnumerator Bind(string scene)
    {
        yield return null; // Existing views build their approved hierarchy in Start.
        loading = false;
        if (scene == "MainMenuScene") { Destroy(gameObject); yield break; }
        if (scene == "RoleAssignmentScene" && Current == Step.Ceremony)
        {
            var view = FindAnyObjectByType<RoleAssignmentView>();
            view.SetPlayerNames(NameA, NameB);
            view.PrepareLocal(State.SurvivorPlayer, previousSurvivor, OpenMonster);
        }
        else if (scene == "MonsterBriefingScene" && Current == Step.Monster)
            FindAnyObjectByType<MonsterBriefingView>().PrepareLocal(PlayerName(3-State.SurvivorPlayer), ConfirmMonster, Cancel);
        else if (scene == "SurvivorSelectionScene" && Current == Step.Survivor)
            FindAnyObjectByType<SurvivorSelectionView>().PrepareLocal(PlayerName(State.SurvivorPlayer), ConfirmSurvivor);
        else if (scene == "MansionEscapeScene" && Current == Step.Gameplay)
        {
            var session = FindAnyObjectByType<LocalSeriesSession>();
            session.SelectProfile(State.SurvivorPlayer, ProfileOf(State.SurvivorPlayer));
            session.Advance(); // Existing preparation validates and initializes the actual mansion.
        }
    }
    private void OpenMonster()
    {
        if (loading || Current != Step.Ceremony) return;
        Load("MonsterBriefingScene", Step.Monster);
    }
    public void ConfirmMonster()
    {
        if (loading || Current != Step.Monster || MonsterReady) return;
        MonsterReady = true; Current = Step.Handoff;
        ShowOverlay("CAMBIO DE JUGADOR", $"{PlayerName(3-State.SurvivorPlayer)} · Monstruo listo\n\nEntrega los controles a {PlayerName(State.SurvivorPlayer)}.\nPreparación local · sin conexión de red", "CONTINUAR", ContinueHandoff);
    }
    public void ContinueHandoff()
    {
        if (loading || Current != Step.Handoff) return;
        Destroy(overlay);
        Load("SurvivorSelectionScene", Step.Survivor);
    }
    public void ConfirmSurvivor(int index)
    {
        if (loading || Current != Step.Survivor || !MonsterReady || SurvivorReady || index < 0 || index > 2) return;
        profiles[State.SurvivorPlayer-1] = (LocalSeriesSession.Profile)index;
        SurvivorReady = true; Current = Step.Countdown;
        StartCoroutine(Countdown());
    }
    private IEnumerator Countdown()
    {
        for (int i=3; i>0; i--)
        {
            ShowOverlay("AMBOS PREPARADOS", $"{NameA} · listo local\n{NameB} · listo local\n\nEntrada a la mansión en {i}\nSin conexión de red", null, null);
            yield return new WaitForSecondsRealtime(1);
        }
        Destroy(overlay);
        Load("MansionEscapeScene", Step.Gameplay);
    }
    public void ContinueSeries(LocalSeriesSession session)
    {
        if (loading || Current != Step.Gameplay || !ReferenceEquals(session.State, State)) return;
        if (State.Current == SeriesState.Phase.FinalResult)
        {
            if (!session.NewMatch()) return;
            profiles[0] = profiles[1] = LocalSeriesSession.Profile.Duelista;
            State.Begin(); State.AssignRoles(UnityEngine.Random.Range(1,3)); previousSurvivor = 0;
        }
        else
        {
            if (State.Current != SeriesState.Phase.RoundResult) return;
            if(session.Puzzles != null) { PreviousLayout=session.Puzzles.Layout; PreviousCode=session.Puzzles.State.Code; }
            previousSurvivor = State.SurvivorPlayer;
            State.Continue();
            if (State.Current == SeriesState.Phase.FinalResult) return;
            if (State.Current == SeriesState.Phase.SwitchingRoles) State.Continue();
            else if (State.Current == SeriesState.Phase.PreparingDecider) { State.AssignRoles(UnityEngine.Random.Range(1,3)); previousSurvivor = 0; }
        }
        MonsterReady = SurvivorReady = false;
        Load("RoleAssignmentScene", Step.Ceremony);
    }
    public void Cancel()
    {
        if (loading) return;
        Load("MainMenuScene", Step.Ceremony);
    }
    private void ShowOverlay(string title, string message, string action, Action callback)
    {
        if (overlay != null) { overlay.SetActive(false); Destroy(overlay); }
        var sourceButton=FindObjectsByType<Button>().Select(b=>b.targetGraphic as Image).FirstOrDefault(i=>i!=null && i.sprite!=null);
        var sourceSeal=FindObjectsByType<Image>().FirstOrDefault(i=>(i.name=="Sello" || i.name=="Seal") && i.sprite!=null);
        foreach(var control in FindObjectsByType<Selectable>())control.interactable=false;
        var source = FindAnyObjectByType<TMP_Text>();
        var font = source != null ? source.font : TMP_Settings.defaultFontAsset;
        overlay = new GameObject("Local handoff and countdown", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas=overlay.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=100;
        var scaler=overlay.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1280,720); scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var shade=new GameObject("Modal backdrop",typeof(RectTransform),typeof(Image)); shade.transform.SetParent(overlay.transform,false);
        var rect=shade.GetComponent<RectTransform>(); rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        shade.GetComponent<Image>().color=new Color(.063f,.055f,.055f,1f);
        if(sourceSeal!=null)
        {
            var seal=new GameObject("Ceremonial seal",typeof(RectTransform),typeof(Image));seal.transform.SetParent(overlay.transform,false);
            var sealRect=seal.GetComponent<RectTransform>();sealRect.anchorMin=sealRect.anchorMax=new Vector2(.5f,.5f);sealRect.sizeDelta=new Vector2(70,70);sealRect.anchoredPosition=new Vector2(0,240);
            var art=seal.GetComponent<Image>();art.sprite=sourceSeal.sprite;art.preserveAspect=true;art.raycastTarget=false;
        }
        Text(title, 32, 130, new Color32(168,138,80,255), font);
        Text(message, 25, 0, Color.white, font);
        if(action != null)
        {
            var label=Text(action,24,-160,new Color32(216,204,176,255),font);
            var root=new GameObject("CONTINUAR",typeof(RectTransform),typeof(Image),typeof(Button));root.transform.SetParent(overlay.transform,false);
            var rectButton=root.GetComponent<RectTransform>();rectButton.anchorMin=rectButton.anchorMax=new Vector2(.5f,.5f);rectButton.sizeDelta=new Vector2(300,74);rectButton.anchoredPosition=new Vector2(0,-160);
            var art=root.GetComponent<Image>();art.sprite=sourceButton!=null?sourceButton.sprite:null;art.preserveAspect=true;
            label.transform.SetParent(root.transform,false);label.rectTransform.anchoredPosition=Vector2.zero;label.rectTransform.sizeDelta=new Vector2(235,42);
            var button=root.GetComponent<Button>(); button.targetGraphic=art;
            button.onClick.AddListener(()=>callback()); button.Select();
        }
    }
    private TMP_Text Text(string value,int size,float y,Color color,TMP_FontAsset font)
    {
        var go=new GameObject(value,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(overlay.transform,false);
        var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.sizeDelta=new Vector2(1000,220);rect.anchoredPosition=new Vector2(0,y);
        var text=go.GetComponent<TMP_Text>();text.font=font;text.fontSize=size;text.color=color;text.alignment=TextAlignmentOptions.Center;text.richText=false;text.text=value;text.raycastTarget=false;
        return text;
    }
}
