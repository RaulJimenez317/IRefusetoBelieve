using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Presents a supplied assignment. Only the sample buttons choose demo data.</summary>
public sealed class RoleAssignmentView : MonoBehaviour
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private EventSystem events;
    [SerializeField] private TMP_FontAsset headingFont, bodyFont;
    [SerializeField] private Sprite seal, divider, frame, monsterFrame, aperture;
    [SerializeField] private Sprite ceremonyTitle, monsterCategory, survivorCategory;
    [SerializeField] private Sprite[] survivorCaptions;
    [SerializeField] private Sprite button, highlightedButton, selectedButton, disabledButton;
    [SerializeField] private Texture2D monster;
    [SerializeField] private Texture2D[] survivors;
    private static readonly Vector2 Left = new(-294,-19), Right = new(294,-19);
    private static readonly float[] Beats = {0,.085f,.185f,.295f,.415f,.560f,.730f,.925f,1.16f,1.45f,1.81f,2.26f};
    private readonly RectTransform[] cards = new RectTransform[2];
    private readonly GameObject[,] faces = new GameObject[2,2];
    private readonly GameObject[,] roleLabels = new GameObject[2,2];
    private TextMeshProUGUI playerAName, playerBName;
    private string nameA = "Jugador A", nameB = "Jugador B";
    private readonly Button[] controls = new Button[4];
    private TextMeshProUGUI notice;
    private Action flowConfirm;
    private bool flowMode;
    private bool hasResult;
    private int survivorSeat = 2;
    public bool IsAnimating { get; private set; }
    public int RevealedSurvivorSeat => hasResult ? survivorSeat : 0;

    private void Start()
    {
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        var background=Picture(canvas.transform,"Ceremonial background",null,new Color(.063f,.055f,.055f));
        Stretch(background.rectTransform);
        ImageAt(canvas.transform,"Seal",seal,new Vector2(0,298),new Vector2(56,56));
        Label(canvas.transform,"SERIE LOCAL   /   ASIGNACIÓN DE ROLES",13,new Vector2(0,254),new Vector2(760,24),true);
        Lettering(canvas.transform,"La ceremonia del umbral",ceremonyTitle,new Vector2(0,208),new Vector2(760,82));
        ImageAt(canvas.transform,"Tracery",divider,new Vector2(0,156),new Vector2(330,32));
        for(int i=0;i<2;i++)
        {
            var center=i==0?Left:Right;
            var border=Picture(canvas.transform,"Fixed station",null,new Color(.08f,.066f,.064f));
            var edge=border.gameObject.AddComponent<Outline>();
            edge.effectColor=new Color(.35f,.25f,.15f);
            edge.effectDistance=Vector2.one;
            Place(border.rectTransform,center,new Vector2(558,328));
            cards[i]=Node(canvas.transform,"Moving role card");
            Place(cards[i],center,new Vector2(556,326));
            var fill=Picture(cards[i],"Dark iron",null,new Color(.108f,.083f,.079f));
            Stretch(fill.rectTransform);
            var top=Picture(cards[i],"Wine accent",null,new Color(.39f,.12f,.15f));
            Place(top.rectTransform,new Vector2(0,157),new Vector2(450,2));
            var monsterFace=Node(cards[i],"Monster portrait");
            Stretch(monsterFace);
            Portrait(monsterFace,monster,monsterFrame,new Vector2(0,19),new Vector2(218,285),880f/1186);
            faces[i,0]=monsterFace.gameObject;
            var survivorFace=Node(cards[i],"Survivor portraits");
            Stretch(survivorFace);
            string[] names={"La Duelista","El Joven","El Policía"};
            float[] aspects={1044f/1008,864f/1223,1152f/922};
            for(int j=0;j<3;j++)
            {
                float x=(j-1)*153;
                Portrait(survivorFace,survivors[j],frame,new Vector2(x,27),new Vector2(141,184),aspects[j]);
                Lettering(survivorFace,names[j],survivorCaptions[j],new Vector2(x,-72),new Vector2(130,20));
            }
            faces[i,1]=survivorFace.gameObject;
            roleLabels[i,0]=Lettering(monsterFace,"Etiqueta Monstruo",monsterCategory,new Vector2(0,-137),new Vector2(145,30)).gameObject;
            roleLabels[i,1]=Lettering(survivorFace,"Etiqueta Superviviente",survivorCategory,new Vector2(0,-137),new Vector2(185,30)).gameObject;
        }

        playerAName=PlayerName("Player A name",nameA,Left+Vector2.up*181);
        playerBName=PlayerName("Player B name",nameB,Right+Vector2.up*181);
        controls[0]=MakeButton("A · Superviviente",-375,()=>ShowAssignment(1));
        controls[1]=MakeButton("B · Superviviente",-125,()=>ShowAssignment(2));
        controls[2]=MakeButton("Intercambiar",125,()=>ShowExchange(3-survivorSeat));
        controls[3]=MakeButton("Confirmar muestra",375,ConfirmSample);
        for(int i=0;i<controls.Length;i++)
            controls[i].navigation=new Navigation {mode=Navigation.Mode.Explicit, selectOnLeft=controls[(i+3)%4],selectOnRight=controls[(i+1)%4]};
        notice=Label(canvas.transform,"Muestra inicial · selecciona una asignación para iniciar la ceremonia",14,new Vector2(0,-284),new Vector2(1100,28));
        SetFaces(survivorSeat,true);
        hasResult=true;
        events.SetSelectedGameObject(controls[0].gameObject);
    }

    public void SetPlayerNames(string playerA, string playerB)
    {
        nameA = string.IsNullOrWhiteSpace(playerA) ? "Jugador A" : playerA.Trim();
        nameB = string.IsNullOrWhiteSpace(playerB) ? "Jugador B" : playerB.Trim();
        if (playerAName != null) playerAName.text = nameA;
        if (playerBName != null) playerBName.text = nameB;
    }

    public void PrepareLocal(int assigned, int previous, Action confirmed)
    {
        flowMode=true; flowConfirm=confirmed;
        events.SetSelectedGameObject(null);
        for(int i=0;i<3;i++)controls[i].gameObject.SetActive(false);
        controls[3].GetComponent<RectTransform>().anchoredPosition=new Vector2(0,-239);
        controls[3].GetComponentInChildren<TMP_Text>().text="CONTINUAR";
        controls[3].navigation=new Navigation { mode=Navigation.Mode.None };
        if(previous!=0) { survivorSeat=previous; SetFaces(previous,true); ShowExchange(assigned); }
        else ShowAssignment(assigned);
    }

    private TextMeshProUGUI PlayerName(string objectName, string value, Vector2 position)
    {
        var label = Label(canvas.transform,value,25,position,new Vector2(355,50));
        label.gameObject.name = objectName;
        label.richText = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        return label;
    }

    public bool ShowAssignment(int assignedSurvivorSeat)
    {
        if(IsAnimating || assignedSurvivorSeat<1 || assignedSurvivorSeat>2) return false;
        StartCoroutine(AnimateAssignment(assignedSurvivorSeat));
        return true;
    }

    public bool ShowExchange(int assignedSurvivorSeat)
    {
        if(IsAnimating || !hasResult || assignedSurvivorSeat!=3-survivorSeat) return false;
        StartCoroutine(AnimateExchange(assignedSurvivorSeat));
        return true;
    }

    private IEnumerator AnimateAssignment(int result)
    {
        GameAudio.StartRoleCeremony();
        SetBusy(true,"El sello gira · ambos roles se revelarán juntos");
        hasResult=false;
        int beat=0;
        const float duration=2.7f;
        for(float time=0;time<duration;time+=Time.unscaledDeltaTime)
        {
            while(beat+1<Beats.Length && time>=Beats[beat+1]) beat++;
            float next=beat+1<Beats.Length?Beats[beat+1]:duration;
            float phase=Mathf.Clamp01((time-Beats[beat])/(next-Beats[beat]));
            SetFaces(beat%2+1,false);
            MoveCards(Left+Vector2.up*(1-phase)*10,Right+Vector2.up*(1-phase)*10);
            yield return null;
        }
        Reveal(result,"Asignación revelada");
    }

    private IEnumerator AnimateExchange(int result)
    {
        GameAudio.StartRoleCeremony();
        SetBusy(true,"Intercambio · los jugadores conservan sus posiciones");
        hasResult=false;
        cards[0].SetSiblingIndex(cards[1].GetSiblingIndex());
        for(float time=0;time<.95f;time+=Time.unscaledDeltaTime)
        {
            float t=Mathf.SmoothStep(0,1,time/.95f);
            float arch=Mathf.Sin(Mathf.PI*t)*31;
            MoveCards(Vector2.Lerp(Left,Right,t)+Vector2.up*arch,Vector2.Lerp(Right,Left,t)-Vector2.up*arch);
            yield return null;
        }
        Reveal(result,"Roles intercambiados");
    }

    private void MoveCards(Vector2 left,Vector2 right)
    {
        cards[0].anchoredPosition=left;
        cards[1].anchoredPosition=right;
    }

    private void Reveal(int result,string message)
    {
        GameAudio.FinishRoleCeremony();
        survivorSeat=result;
        MoveCards(Left,Right);
        SetFaces(result,true);
        hasResult=true;
        SetBusy(false,message);
        if(events.currentSelectedGameObject==null)events.SetSelectedGameObject(controls[3].gameObject);
    }

    private void SetFaces(int survivor,bool revealed)
    {
        for(int i=0;i<2;i++)
        {
            bool isSurvivor=i+1==survivor;
            faces[i,0].SetActive(!isSurvivor);
            faces[i,1].SetActive(isSurvivor);
            roleLabels[i,0].SetActive(revealed);
            roleLabels[i,1].SetActive(revealed);
        }
    }

    private void SetBusy(bool busy,string message)
    {
        IsAnimating=busy;
        notice.text=message;
        for(int i=0;i<controls.Length;i++)controls[i].interactable=!busy && (!flowMode || i==3);
    }

    private void ConfirmSample()
    {
        if(IsAnimating || !hasResult)return;
        if(flowMode) { controls[3].interactable=false; flowConfirm?.Invoke(); }
        else notice.text="Muestra confirmada · esta escena termina aquí";
    }

    private void Portrait(Transform parent,Texture texture,Sprite outline,Vector2 pos,Vector2 size,float aspect)
    {
        var mask=ImageAt(parent,"Ojival aperture",aperture,pos,size);
        mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
        var portrait=Node(mask.transform,"Original portrait").gameObject.AddComponent<RawImage>();
        Stretch(portrait.rectTransform);
        portrait.texture=texture;
        portrait.raycastTarget=false;
        float targetAspect=size.x/size.y;
        portrait.uvRect=aspect>targetAspect?new Rect((1-targetAspect/aspect)/2,0,targetAspect/aspect,1)
            :new Rect(0,(1-aspect/targetAspect)/2,1,aspect/targetAspect);
        ImageAt(parent,"Ojival frame",outline,pos,size);
    }

    private Button MakeButton(string text,float x,Action invoke)
    {
        var art=ImageAt(canvas.transform,text,button,new Vector2(x,-239),new Vector2(232,64));
        art.raycastTarget=true;
        var control=art.gameObject.AddComponent<Button>();
        control.targetGraphic=art;
        control.transition=Selectable.Transition.SpriteSwap;
        control.spriteState=new SpriteState {highlightedSprite=highlightedButton, pressedSprite=selectedButton, selectedSprite=selectedButton, disabledSprite=disabledButton};
        Label(art.transform,text,16,Vector2.zero,new Vector2(185,34));
        control.onClick.AddListener(()=>invoke());
        return control;
    }

    private TextMeshProUGUI Label(Transform parent,string text,float size,Vector2 pos,Vector2 bounds,bool heading=false)
    {
        var label=Node(parent,text).gameObject.AddComponent<TextMeshProUGUI>();
        Place(label.rectTransform,pos,bounds);
        label.font=heading?headingFont:bodyFont;label.fontSize=size;label.color=Color.white;label.text=text;
        label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;
        return label;
    }

    private static Image Lettering(Transform parent,string name,Sprite sprite,Vector2 pos,Vector2 size)
    {
        var image = ImageAt(parent,name,sprite,pos,size);
        image.preserveAspect = true;
        return image;
    }

    private static Image ImageAt(Transform parent,string name,Sprite sprite,Vector2 pos,Vector2 size)
    {
        var image=Picture(parent,name,sprite,Color.white);
        Place(image.rectTransform,pos,size);
        return image;
    }

    private static Image Picture(Transform parent,string name,Sprite sprite,Color color)
    {
        var image=Node(parent,name).gameObject.AddComponent<Image>();
        image.sprite=sprite;image.color=color;image.raycastTarget=false;
        return image;
    }

    private static RectTransform Node(Transform parent,string name)
    {
        var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        rect.SetParent(parent,false);
        return rect;
    }

    private static void Place(RectTransform rect,Vector2 pos,Vector2 size)
    {
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
        rect.sizeDelta=size;rect.anchoredPosition=pos;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
        rect.offsetMin=rect.offsetMax=Vector2.zero;
    }
}


