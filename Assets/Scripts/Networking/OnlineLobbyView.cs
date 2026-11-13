using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>Local uGUI lobby and waiting view. Never assigns roles or changes SeriesState.</summary>
public sealed class OnlineLobbyView : MonoBehaviour
{
    private GameObject root, form, banner;
    private TMP_Text title, status, players, codeLabel;
    private TMP_InputField nameField, codeField, regionField;
    private Button create, join, leave, back;
    private TMP_FontAsset font;
    private OnlineSessionController session;
    private bool waiting;
    private static readonly Color Ivory = new Color32(232,220,193,255), Gold = new Color32(168,138,80,255);
    public bool Visible => root != null && root.activeSelf;
    public bool CancelBannerVisible => banner!=null&&banner.activeInHierarchy;
    public void Open() { EnsureBuilt(); waiting = false; root.SetActive(true); create.Select(); }
    public void ShowStatus() { EnsureBuilt(); bool wasVisible=Visible; waiting = true; root.SetActive(true); if(!wasVisible)leave.Select(); }
    public void Hide() { if (root != null) root.SetActive(false); }
    private void EnsureBuilt()
    {
        if (root != null) return;
        session = GetComponent<OnlineSessionController>();
        var source = FindAnyObjectByType<TMP_Text>(); font = source != null ? source.font : TMP_Settings.defaultFontAsset;
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("Online UI input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        root = new GameObject("Online lobby and preparation", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; root.GetComponent<Canvas>().sortingOrder = 200;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280,720); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var shade = Node(root.transform,"Online modal backdrop",Vector2.zero,new Vector2(6000,3000)).gameObject.AddComponent<Image>();
        shade.color = new Color32(16,14,14,250);
        var card = Node(root.transform,"Online preparation panel",Vector2.zero,new Vector2(1020,700));
        var theme = Resources.Load<RoundUITheme>("OnlinePreparationTheme");
        if(theme!=null && theme.body!=null)font=theme.body;
        if (theme != null && theme.panel != null) { var art = card.gameObject.AddComponent<Image>(); art.sprite = theme.panel; art.color = Color.white; }
        title = Text(card,"MULTIJUGADOR · EL UMBRAL",30,new Vector2(0,215),new Vector2(900,48)); title.color = Gold;
        codeLabel = Text(card,"",23,new Vector2(0,170),new Vector2(900,36));
        form = Node(card,"Connection fields",new Vector2(0,56),new Vector2(850,210)).gameObject;
        nameField = Field(form.transform,"Tu nombre",new Vector2(0,80),"Jugador");
        codeField = Field(form.transform,"Código de sala",new Vector2(0,18),""); codeField.characterLimit = 6;
        regionField = Field(form.transform,"Región compartida",new Vector2(0,-44),"sa"); regionField.characterLimit = 5;
        Text(form.transform,"Ambos equipos deben elegir la misma región: sa / us / usw / eu / asia / jp / au",16,new Vector2(0,-96),new Vector2(890,36));
        create = Action(card,"CREAR SALA",new Vector2(-180,-90),()=>{ _ = session.Connect(true,"",nameField.text,regionField.text); });
        join = Action(card,"UNIRSE",new Vector2(180,-90),()=>{ _ = session.Connect(false,codeField.text,nameField.text,regionField.text); });
        players = Text(card,"",23,new Vector2(0,65),new Vector2(850,150));
        status = Text(card,"",19,new Vector2(0,-161),new Vector2(870,90));
        leave = Action(card,"CANCELAR / ABANDONAR",new Vector2(-180,-250),()=>{ _ = session.Leave(); });
        back = Action(card,"VOLVER AL MENÚ",new Vector2(180,-250),()=>{ _ = session.Leave(true); });
        banner = new GameObject("Online cancel control",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        banner.transform.SetParent(transform,false);banner.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;banner.GetComponent<Canvas>().sortingOrder=201;
        var bannerScaler=banner.GetComponent<CanvasScaler>();bannerScaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;bannerScaler.referenceResolution=new Vector2(1280,720);bannerScaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var cancel=Action(banner.transform,"ABANDONAR SALA",Vector2.zero,()=>{_ = session.Leave(true);});
        var cancelRect=cancel.GetComponent<RectTransform>();cancelRect.anchorMin=cancelRect.anchorMax=new Vector2(1,1);cancelRect.anchoredPosition=new Vector2(-150,-32);cancelRect.sizeDelta=new Vector2(270,46);
    }
    private void Update()
    {
        bool playing=session!=null&&session.GameplayRequested&&OnlineRound.Instance!=null&&OnlineRound.Instance.Series?.Current==SeriesState.Phase.Playing;
        if(banner!=null)banner.SetActive(!Visible && session.Runner!=null && !session.Closing && !playing);
        if (!Visible) return;
        var snapshot = session.Snapshot;
        bool connected = session.Runner != null;
        bool showForm = !waiting && !connected && !session.Busy && !session.Closing;
        form.SetActive(showForm); create.gameObject.SetActive(showForm); join.gameObject.SetActive(showForm);
        players.gameObject.SetActive(!showForm);
        leave.interactable = !session.Closing && (connected || session.Busy);
        back.interactable = !session.Closing;
        codeLabel.text = connected ? "SALA " + session.RoomCode + " · " + (session.IsHost ? "HOST" : "CLIENT") : "DOS JUGADORES · HOST MODE";
        title.text = snapshot?.stage == OnlinePreparationState.Stage.Prepared ? "PREPARACIÓN COMPLETADA" : "MULTIJUGADOR · EL UMBRAL";
        status.text = snapshot?.stage == OnlinePreparationState.Stage.Countdown
            ? "Ambos listos · transición en " + Math.Max(0,Math.Ceiling(snapshot.startsAt-session.NetworkTime))
            : snapshot?.stage == OnlinePreparationState.Stage.Prepared
                ? "Ambos jugadores preparados.\nCargando la mansión…"
                : session.Notice;
        if (snapshot != null)
        {
            string Slot(int seat) {
                bool present = seat == 1 ? snapshot.connectedA : snapshot.connectedB;
                bool ready = seat == 1 ? snapshot.readyA : snapshot.readyB;
                string name = seat == 1 ? snapshot.nameA : snapshot.nameB;
                return "Jugador " + (seat == 1 ? "A" : "B") + " · " + (present ? name : "Espacio libre") +
                    (snapshot.survivor!=0 ? " · "+(seat==snapshot.survivor?"Superviviente":"Monstruo") : "") +
                    (seat == snapshot.seat ? " (tú)" : "") + " · " + (!present ? "Esperando conexión" : ready ? "Listo" : snapshot.stage == OnlinePreparationState.Stage.Lobby ? "Conectado" : "Preparándose");
            }
            players.text = Slot(1) + "\n\n" + Slot(2);
        }
        else players.text = session.Busy ? "Conectando…\nPuedes cancelar sin abrir otra sesión." : "";
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) { _ = session.Leave(true); }
    }
    private TMP_InputField Field(Transform parent, string label, Vector2 position, string initial)
    {
        Text(parent,label,21,position+new Vector2(-235,0),new Vector2(300,42));
        var node = Node(parent,label+" input",position+new Vector2(150,0),new Vector2(360,44));
        node.gameObject.AddComponent<Image>().color = new Color32(43,34,35,255);
        var field = node.gameObject.AddComponent<TMP_InputField>();
        var viewport = Node(node,"Viewport",Vector2.zero,new Vector2(335,40));
        viewport.gameObject.AddComponent<RectMask2D>();
        var text = Text(viewport,"",22,Vector2.zero,new Vector2(330,40)); text.alignment = TextAlignmentOptions.Left;
        field.textViewport = viewport; field.textComponent = text; field.characterLimit = 24; field.text = initial;
        return field;
    }
    private TMP_Text Text(Transform parent, string value, int size, Vector2 position, Vector2 dimensions)
    {
        var text = Node(parent,value,position,dimensions).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font; text.fontSize = size; text.color = Ivory; text.alignment = TextAlignmentOptions.Center;
        text.richText = false; text.text = value; text.raycastTarget = false; return text;
    }
    private Button Action(Transform parent, string label, Vector2 position, Action action)
    {
        var node = Node(parent,label,position,new Vector2(320,46)); var image = node.gameObject.AddComponent<Image>();
        var theme=Resources.Load<RoundUITheme>("OnlinePreparationTheme");
        if(theme!=null && theme.button!=null){image.sprite=theme.button;image.color=Color.white;}
        else image.color = new Color32(83,32,44,255);
        var text = Text(node,label,20,Vector2.zero,new Vector2(310,43)); text.color = Ivory;
        var button = node.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(()=>action()); return button;
    }
    private static RectTransform Node(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent,false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f); rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
    }
}
