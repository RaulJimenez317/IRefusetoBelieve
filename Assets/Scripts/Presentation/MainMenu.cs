using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenu : MonoBehaviour
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private EventSystem events;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Texture2D backgroundTexture;
    [SerializeField] private Sprite[] normal;
    [SerializeField] private Sprite[] hover;

    private static readonly Color Ink = new(.065f,.046f,.055f,1f);
    private static readonly Color Gold = new(.80f,.65f,.49f);
    private static readonly Color Paper = new(.95f,.89f,.82f);
    private readonly Button[] buttons = new Button[4];
    private CanvasGroup main;
    private CanvasGroup modal;
    private Button returnFocus;
    private Selectable[] modalNavigation;
    private bool loading;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        events.GetComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;
        var backdrop = Panel("Backdrop", canvas.transform, Color.black);
        Fill(backdrop.rectTransform);
        var art = Node("Menu artwork", backdrop.transform).gameObject.AddComponent<RawImage>();
        art.texture = backgroundTexture;
        var fit = art.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        // The original JPG is 1376 × 768; its existing importer may rescale non-power-of-two dimensions.
        fit.aspectRatio = 1376f / 768f;
        art.raycastTarget = false;

        main = Group("Main actions", canvas.transform);
        Place((RectTransform)main.transform,new Vector2(1,0),new Vector2(-159,166),new Vector2(246,268));
        AddIronFrame(main.transform);
        foreach(float x in new[]{-105f,105f})
        foreach(float y in new[]{-116f,116f})
        {
            var rivet = Panel("Aged brass rivet",main.transform,new Color(.55f,.40f,.26f));
            Place(rivet.rectTransform,new Vector2(.5f,.5f),new Vector2(x,y),new Vector2(4,4));
            rivet.rectTransform.localRotation = Quaternion.Euler(0,0,45);
            rivet.raycastTarget = false;
        }
        Label(main.transform,"PARTIDA ONLINE", 13, Gold, new Vector2(0,108),new Vector2(210,22));
        string[] labels = { "Jugar", "Opciones", "Salir" };
        Action[] actions = { PlayOnline, Options, ConfirmExit };
        for(int i=0;i<3;i++)
            buttons[i] = SpriteButton(main.transform,labels[i],normal[i],hover[i],54-i*62,actions[i]);
        buttons[3] = TrainingButton(main.transform);
        Wire(buttons);
        events.firstSelectedGameObject = buttons[0].gameObject;
        events.SetSelectedGameObject(buttons[0].gameObject);
        Label(main.transform,"↑ ↓  Navegar     ·     Intro  Confirmar",12,Paper,new Vector2(0,-105),new Vector2(224,26));
        StartCoroutine(Fade(main));
    }

    private void Update()
    {
        if (OnlineSessionController.Instance != null && OnlineSessionController.Instance.GetComponent<OnlineLobbyView>().Visible) return;
        if (loading || Keyboard.current == null) return;
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (modal != null) ClosePanel();
            else ConfirmExit();
        }
        if (!Keyboard.current.tabKey.wasPressedThisFrame) return;
        Selectable[] list = modal != null ? modalNavigation : buttons;
        int current = Array.FindIndex(list, item => item.gameObject == events.currentSelectedGameObject);
        int step = Keyboard.current.shiftKey.isPressed ? -1 : 1;
        int next = current < 0 ? (step > 0 ? 0 : list.Length-1) : (current+step+list.Length)%list.Length;
        events.SetSelectedGameObject(list[next].gameObject);
    }

    private void PlayOnline()
    { if(modal==null && !loading)OnlineSessionController.Open(); }
    private void Play()
    {
        if (modal != null || loading || OnlineSessionController.Instance != null && OnlineSessionController.Instance.Runner != null) return;
        loading = true;
        main.interactable = false;
        LocalStartFlow.BeginNew();
    }

    private void Options()
    {
        if (modal != null || loading) return;
        var card = OpenPanel("Opciones","Ajustes locales");
        FocusModal(LocalOptionsControls.Build(card,font,ClosePanel));
    }

    private void ConfirmExit()
    {
        if (modal != null || loading) return;
        var card = OpenPanel("Salir del juego","¿Quieres cerrar I Refuse to Believe?");
        var cancel = TextButton(card,"Cancelar",new Vector2(0,8),ClosePanel);
        var quit = TextButton(card,"Salir",new Vector2(0,-56),Application.Quit);
        FocusModal(cancel,quit);
    }

    private Transform OpenPanel(string title,string subtitle)
    {
        returnFocus = events.currentSelectedGameObject != null
            ? events.currentSelectedGameObject.GetComponent<Button>() : null;
        main.interactable = false;
        main.blocksRaycasts = false;
        modal = Group(title+" modal",canvas.transform);
        Fill((RectTransform)modal.transform);
        var shade = Panel("Input blocker",modal.transform,new Color(0,0,0,.66f));
        Fill(shade.rectTransform);
        var card = Panel("Card",modal.transform,Ink);
        Place(card.rectTransform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(460,330));
        Line(card.transform,158);
        Line(card.transform,-158);
        Label(card.transform,title,32,Paper,new Vector2(0,119),new Vector2(420,48));
        Label(card.transform,subtitle,16,Gold,new Vector2(0,81),new Vector2(420,28));
        StartCoroutine(Fade(modal));
        return card.transform;
    }

    private void FocusModal(params Selectable[] controls)
    {
        modalNavigation = controls;
        Wire(controls);
        events.SetSelectedGameObject(controls[0].gameObject);
    }

    private void ClosePanel()
    {
        if (modal == null) return;
        PlayerPrefs.Save();
        modal.gameObject.SetActive(false);
        Destroy(modal.gameObject);
        modal = null;
        main.interactable = true;
        main.blocksRaycasts = true;
        events.SetSelectedGameObject((returnFocus != null ? returnFocus : buttons[0]).gameObject);
    }

    private Slider Setting(Transform parent,string title,float y,float min,float max,float value,Action<float> save)
    {
        Label(parent,title,17,Paper,new Vector2(-55,y+14),new Vector2(250,25)).alignment = TextAlignmentOptions.Left;
        var number = Label(parent,"",15,Gold,new Vector2(145,y+14),new Vector2(80,25));
        var track = Panel(title,parent,new Color(.23f,.16f,.18f));
        Place(track.rectTransform,new Vector2(.5f,.5f),new Vector2(0,y-14),new Vector2(360,21));
        var area = Node("Handle area",track.transform);
        Fill(area);
        area.offsetMin = new Vector2(10,0);
        area.offsetMax = new Vector2(-10,0);
        var handle = Panel("Handle",area,Gold);
        Place(handle.rectTransform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(20,27));
        var slider = track.gameObject.AddComponent<Slider>();
        slider.targetGraphic = handle;
        slider.handleRect = handle.rectTransform;
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
        number.text = value.ToString("P0");
        slider.onValueChanged.AddListener(v => { save(v); number.text = v.ToString("P0"); });
        return slider;
    }

    private Button SpriteButton(Transform parent,string name,Sprite idle,Sprite active,float y,Action click)
    {
        var hit = Panel(name,parent,new Color(1,1,1,0));
        Place(hit.rectTransform,new Vector2(.5f,.5f),new Vector2(0,y),new Vector2(218,58));
        var art = Panel("Label art",hit.transform,Color.white);
        Place(art.rectTransform,new Vector2(.5f,.5f),new Vector2(0,-22),new Vector2(192,192*540f/880f));
        art.sprite = idle;
        art.raycastTarget = false;
        var button = hit.gameObject.AddComponent<Button>();
        button.targetGraphic = art;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState { highlightedSprite = active, selectedSprite = active, pressedSprite = active };
        button.onClick.AddListener(() => click());
        return button;
    }

    private Button TextButton(Transform parent,string name,Vector2 position,Action click)
    {
        var image = Panel(name,parent,new Color(.33f,.22f,.24f));
        Place(image.rectTransform,new Vector2(.5f,.5f),position,new Vector2(196,44));
        Label(image.transform,name,19,Paper,Vector2.zero,new Vector2(190,40));
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = colors.selectedColor = new Color(1f,.80f,.62f);
        colors.normalColor = new Color(.72f,.65f,.67f);
        button.colors = colors;
        button.onClick.AddListener(() => click());
        return button;
    }
    private Button TrainingButton(Transform parent)
    {
        var theme=Resources.Load<RoundUITheme>("OnlinePreparationTheme");
        if(theme==null || theme.button==null)return TextButton(parent,"Modo entrenamiento",new Vector2(0,174),Play);
        var plate=Panel("Modo entrenamiento",parent,Color.white);
        Place(plate.rectTransform,new Vector2(.5f,.5f),new Vector2(0,178),new Vector2(242,64));plate.sprite=theme.button;
        var seal=Panel("Training seal",plate.transform,new Color(.66f,.54f,.31f,.85f));seal.sprite=theme.seal;seal.preserveAspect=true;seal.raycastTarget=false;
        Place(seal.rectTransform,new Vector2(.5f,.5f),new Vector2(-91,0),new Vector2(24,28));
        var title=Label(plate.transform,"ENTRENAMIENTO",15,Paper,new Vector2(17,8),new Vector2(182,24));title.font=theme.body;title.characterSpacing=2;
        var detail=Label(plate.transform,"PRÁCTICA SIN CONEXIÓN",9,Gold,new Vector2(17,-12),new Vector2(182,18));detail.font=theme.body;detail.characterSpacing=2;
        var button=plate.gameObject.AddComponent<Button>();button.targetGraphic=plate;
        var colors=button.colors;colors.normalColor=new Color(.85f,.79f,.72f);colors.highlightedColor=colors.selectedColor=new Color(1f,.68f,.64f);colors.pressedColor=new Color(.65f,.34f,.35f);colors.fadeDuration=.14f;button.colors=colors;
        button.onClick.AddListener(Play);return button;
    }

    private static void Wire(Selectable[] list)
    {
        for(int i=0;i<list.Length;i++)
            list[i].navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnUp = list[(i+list.Length-1)%list.Length], selectOnDown = list[(i+1)%list.Length] };
    }

    private static IEnumerator Fade(CanvasGroup group)
    {
        for(float time=0;time<.20f;time+=Time.unscaledDeltaTime)
        {
            if(group==null) yield break;
            group.alpha = Mathf.SmoothStep(0,1,time/.20f);
            yield return null;
        }
        if(group!=null) group.alpha=1;
    }

    private TextMeshProUGUI Label(Transform parent,string value,int size,Color color,Vector2 position,Vector2 bounds)
    {
        var label = Node(value,parent).gameObject.AddComponent<TextMeshProUGUI>();
        Place(label.rectTransform,new Vector2(.5f,.5f),position,bounds);
        label.font = font;
        label.fontSize = size;
        label.color = color;
        label.text = value;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private static void AddIronFrame(Transform parent)
    {
        Color iron = new(.045f,.026f,.032f,.92f);
        var backing = Panel("Iron backing",parent,iron);
        Place(backing.rectTransform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(242,240));
        backing.raycastTarget = false;
        foreach(float sign in new[]{-1f,1f})
        {
            var cap = Panel("Inset iron cap",parent,iron);
            Place(cap.rectTransform,new Vector2(.5f,.5f),new Vector2(0,sign*126),new Vector2(216,12));
            cap.raycastTarget = false;
        }

        var outline = new Vector2[] { new(-108,-132),new(-121,-120),new(-121,120),new(-108,132),
            new(108,132),new(121,120),new(121,-120),new(108,-132) };
        for(int i=0;i<outline.Length;i++)
        {
            Vector2 start = outline[i], end = outline[(i+1)%outline.Length];
            FrameEdge(parent,start,end,2,new Color(.46f,.32f,.22f));
            FrameEdge(parent,start*.94f,end*.94f,1,new Color(.37f,.14f,.17f));
        }
    }

    private static void FrameEdge(Transform parent,Vector2 start,Vector2 end,float thickness,Color color)
    {
        var edge = Panel("Worked frame edge",parent,color);
        Vector2 delta = end-start;
        Place(edge.rectTransform,new Vector2(.5f,.5f),(start+end)*.5f,new Vector2(delta.magnitude+1,thickness));
        edge.rectTransform.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        edge.raycastTarget = false;
    }

    private static void Line(Transform parent,float y)
    {
        var line = Panel("Gold rule",parent,Gold);
        Place(line.rectTransform,new Vector2(.5f,.5f),new Vector2(0,y),new Vector2(135,1));
        line.raycastTarget = false;
    }

    private static RectTransform Node(string name,Transform parent)
    {
        var rect = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        rect.SetParent(parent,false);
        return rect;
    }

    private static Image Panel(string name,Transform parent,Color color)
    {
        var image = Node(name,parent).gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static CanvasGroup Group(string name,Transform parent) => Node(name,parent).gameObject.AddComponent<CanvasGroup>();
    private static void Place(RectTransform rect,Vector2 anchor,Vector2 pos,Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
    }
    private static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
