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
    private RectTransform card;
    private TMP_FontAsset font;
    private OnlineSessionController session;
    private bool waiting, choosingMap;
    public bool ChoosingMap => choosingMap;
    private GameObject mapCards;
    private GameMaps.Choice mapChoice;
    private readonly Image[] mapFrames=new Image[3];
    private static readonly Color Ivory = new Color32(232,220,193,255), Gold = new Color32(168,138,80,255);
    public bool Visible => root != null && root.activeSelf;
    public bool CancelBannerVisible => banner!=null&&banner.activeInHierarchy;
    public void Open() { EnsureBuilt(); waiting = false; choosingMap=false; root.SetActive(true); create.Select(); }
    public void ShowStatus() { EnsureBuilt(); bool wasVisible=Visible; waiting = true; choosingMap=false; root.SetActive(true); if(!wasVisible)leave.Select(); }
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
        card = Node(root.transform,"Online preparation panel",Vector2.zero,new Vector2(1020,700));
        var theme = Resources.Load<RoundUITheme>("OnlinePreparationTheme");
        if(theme!=null && theme.body!=null)font=theme.body;
        if (theme != null && theme.panel != null) { var art = card.gameObject.AddComponent<Image>(); art.sprite = theme.panel; art.color = Color.white; }
        title = Text(card,"MULTIJUGADOR · EL UMBRAL",26,new Vector2(0,212),new Vector2(900,38)); title.color = Gold;
        codeLabel = Text(card,"",20,new Vector2(0,174),new Vector2(900,30));
        form = Node(card,"Connection fields",new Vector2(0,90),new Vector2(850,210)).gameObject;
        nameField = Field(form.transform,"Tu nombre",new Vector2(0,50),"Jugador");
        codeField = Field(form.transform,"Código de sala",new Vector2(0,0),""); codeField.characterLimit = 6;
        regionField = Field(form.transform,"Región compartida",new Vector2(0,-50),"sa"); regionField.characterLimit = 5;
        Text(form.transform,"Ambos equipos deben elegir la misma región: sa / us / usw / eu / asia / jp / au",15,new Vector2(0,-86),new Vector2(890,28));
        mapCards=Node(card,"Mapa de la sala · lo elige el Host",new Vector2(0,-90),new Vector2(850,150)).gameObject;
        for(int i=0;i<3;i++)
        {
            int choice=i;
            var rect=Node(mapCards.transform,"Map "+i,new Vector2((i-1)*280,0),new Vector2(260,150));
            var frame=rect.gameObject.AddComponent<Image>();mapFrames[i]=frame;
            var art=Node(rect,"Map preview",new Vector2(0,15),new Vector2(244,104)).gameObject.AddComponent<Image>();
            art.sprite=i<2?Resources.Load<Sprite>("Maps/"+(i==0?"Mansion":"Cemetery")):null;art.preserveAspect=true;art.raycastTarget=false;
            if(i==2){art.color=Color.clear;Text(rect,"?",72,new Vector2(0,15),new Vector2(220,104));}
            Text(rect,i==2?"ALEATORIO":GameMaps.Name(i).ToUpperInvariant(),20,new Vector2(0,-54),new Vector2(245,35));
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=frame;button.onClick.AddListener(()=>
            {
                if(!choosingMap || session.Busy || session.Closing || session.Runner!=null)return;
                mapChoice=(GameMaps.Choice)choice;choosingMap=false;
                _=session.Connect(true,"",nameField.text,regionField.text,mapChoice);
            });

        }
        create = Action(card,"CREAR SALA",new Vector2(-180,-200),BeginMapChoice);
        join = Action(card,"UNIRSE",new Vector2(180,-200),()=>{ _ = session.Connect(false,codeField.text,nameField.text,regionField.text); });
        players = Text(card,"",23,new Vector2(0,65),new Vector2(850,150));
        status = Text(card,"",17,new Vector2(0,-245),new Vector2(870,42));
        leave = Action(card,"CANCELAR / ABANDONAR",new Vector2(-180,-290),()=>{ if(choosingMap)CancelMapChoice();else _ = session.Leave(); });
        back = Action(card,"VOLVER AL MENÚ",new Vector2(180,-290),()=>{ if(choosingMap)CancelMapChoice();else _ = session.Leave(true); });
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
        bool compact=!choosingMap;
        card.sizeDelta=new Vector2(1020,compact?560:700);
        title.rectTransform.anchoredPosition=new Vector2(0,compact?170:212);
        codeLabel.rectTransform.anchoredPosition=new Vector2(0,compact?132:174);
        form.GetComponent<RectTransform>().anchoredPosition=new Vector2(0,compact?40:90);
        create.GetComponent<RectTransform>().anchoredPosition=new Vector2(-180,compact?-100:-200);
        join.GetComponent<RectTransform>().anchoredPosition=new Vector2(180,compact?-100:-200);
        players.rectTransform.anchoredPosition=new Vector2(0,compact?20:65);
        status.rectTransform.anchoredPosition=new Vector2(0,compact?(showForm?-153:-120):-245);
        leave.GetComponent<RectTransform>().anchoredPosition=new Vector2(-180,compact?-210:-290);
        back.GetComponent<RectTransform>().anchoredPosition=new Vector2(180,compact?-210:-290);
        mapCards.SetActive(showForm&&choosingMap);mapCards.GetComponent<RectTransform>().anchoredPosition=new Vector2(0,20);for(int i=0;i<3;i++)mapFrames[i].color=i==(int)mapChoice?new Color32(116,73,53,255):new Color32(35,29,29,255);
        form.SetActive(showForm&&!choosingMap); create.gameObject.SetActive(showForm&&!choosingMap); join.gameObject.SetActive(showForm&&!choosingMap);
        players.gameObject.SetActive(!showForm);
        leave.interactable = !session.Closing && (connected || session.Busy || choosingMap);
        back.interactable = !session.Closing;
        leave.GetComponentInChildren<TMP_Text>().text=choosingMap?"CANCELAR SELECCIÓN":"CANCELAR / ABANDONAR";
        codeLabel.text = choosingMap?"ELIGE UNA TARJETA PARA CREAR LA SALA":connected ? "SALA " + session.RoomCode + " · " + (session.IsHost ? "HOST" : "CLIENT") : "DOS JUGADORES · EL HOST ELIGE EL MAPA";
        title.text = choosingMap?"ELIGE EL ESCENARIO":snapshot?.stage == OnlinePreparationState.Stage.Prepared ? "PREPARACIÓN COMPLETADA" : "MULTIJUGADOR · EL UMBRAL";
        status.text = choosingMap?"La sala se creará después de elegir el mapa.":snapshot?.stage == OnlinePreparationState.Stage.Countdown
            ? "Ambos listos · transición en " + Math.Max(0,Math.Ceiling(snapshot.startsAt-session.NetworkTime))
            : snapshot?.stage == OnlinePreparationState.Stage.Prepared
                ? "Ambos jugadores preparados.\nCargando "+GameMaps.Name(session.Map)+"…"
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
            players.text = GameMaps.Name(snapshot.map)+ (snapshot.mapChoice==2?" · Sorteado una sola vez":"")+"\n\n"+Slot(1)+"\n"+Slot(2);
        }
        else players.text = session.Busy ? "Conectando…\nPuedes cancelar sin abrir otra sesión." : "";
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) { if(choosingMap)CancelMapChoice();else _ = session.Leave(true); }
    }
    private void BeginMapChoice()
    {
        if(session.Runner!=null||session.Busy||session.Closing)return;
        choosingMap=true;mapCards.SetActive(true);form.SetActive(false);create.gameObject.SetActive(false);join.gameObject.SetActive(false);mapFrames[0].GetComponent<Button>().Select();
    }
    private void CancelMapChoice()
    {
        choosingMap=false;mapCards.SetActive(false);form.SetActive(true);create.gameObject.SetActive(true);join.gameObject.SetActive(true);create.Select();
    }
    private TMP_InputField Field(Transform parent, string label, Vector2 position, string initial)
    {
        Text(parent,label,21,position+new Vector2(-235,0),new Vector2(300,42));
        var node = Node(parent,label+" input",position+new Vector2(150,0),new Vector2(360,44));
        // TMP creates its caret in OnEnable, after the text component is assigned.
        node.gameObject.SetActive(false);
        var background=node.gameObject.AddComponent<Image>();background.color=new Color32(43,34,35,255);
        var field = node.gameObject.AddComponent<TMP_InputField>();field.targetGraphic=background;
        var viewport = Node(node,"Viewport",Vector2.zero,new Vector2(335,40));
        viewport.gameObject.AddComponent<RectMask2D>();
        var text = Text(viewport,"",22,Vector2.zero,new Vector2(330,40)); text.alignment = TextAlignmentOptions.Left;
        field.textViewport = viewport; field.textComponent = text; field.characterLimit = 24; field.text = initial;
        field.lineType=TMP_InputField.LineType.SingleLine;field.customCaretColor=true;field.caretColor=Ivory;field.caretWidth=2;field.caretBlinkRate=.7f;
        field.selectionColor=new Color(.5f,.25f,.28f,.8f);
        node.gameObject.SetActive(true);return field;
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
