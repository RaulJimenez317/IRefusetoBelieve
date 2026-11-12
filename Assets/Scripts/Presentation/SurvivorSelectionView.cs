using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class SurvivorSelectionView : MonoBehaviour
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private EventSystem events;
    [SerializeField] private TMP_FontAsset heading, body;
    [SerializeField] private Sprite title, frame, selectedFrame, aperture, panel, seal, divider;
    [SerializeField] private Sprite button, hover, selectedButton, disabled;
    [SerializeField] private Texture2D[] portraits;
    [SerializeField] private Sprite[] names, icons;

    private static readonly Color Red = new Color32(218,133,137,255);
    private static readonly Color Ivory = new Color32(232,220,193,255);
    private static readonly string[] Stories = {
        "Me desperté aquí luego de ser capturada, pero no tengo miedo y haré lo posible por salir de aquí. Buscaré los objetos necesarios y abriré una de las puertas. Aún tengo mucho por qué vivir",
        "Tengo mucho miedo. Me desperté aquí sin saber dónde estoy. Haré lo que pueda por sobrevivir, aun con este temor de lo que pueda pasar",
        "No funciona mi radio y tampoco sé dónde estoy, pero para algo fui entrenado toda mi vida. Esta es una prueba y sobreviviré de una u otra forma"
    };
    private static readonly string[] Abilities = { "Parry", "Evasión", "Pistola" };
    private static readonly string[] Descriptions = {
        "Bloquea a tiempo un golpe cuerpo a cuerpo y aturde brevemente al monstruo.",
        "Esquiva en la dirección del movimiento. Los obstáculos sólidos te detienen.",
        "Q: apuntar/guardar. Clic: disparar y aturdir. Munición ilimitada; recarga de 90 s."
    };
    private readonly Button[] cards = new Button[3];
    private readonly Image[] frames = new Image[3];
    private readonly TMP_Text[] markers = new TMP_Text[3];
    private TMP_Text story, ability, description, notice, confirmLabel;
    private Image infoName, abilityIcon;
    private Button confirm;
    public int SelectedIndex { get; private set; }
    public bool IsConfirmed { get; private set; }
    private System.Action<int> localConfirmed;
    private string localPlayer;
    private bool chosen;
    private bool online;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        var background=Art(canvas.transform,"Fondo",null,Vector2.zero,Vector2.zero);
        background.color=new Color32(16,14,14,255);
        Fill(background.rectTransform);

        Art(canvas.transform,"Sello",seal,new Vector2(0,314),new Vector2(43,43));
        Art(canvas.transform,"Elige el superviviente",title,new Vector2(0,239),new Vector2(420,98));
        Art(canvas.transform,"Separador",divider,new Vector2(0,176),new Vector2(478,25));
        var aspects=new[]{1044f/1008,864f/1223,1152f/922};
        for(int i=0;i<3;i++)BuildCard(i,aspects[i]);

        var info=Art(canvas.transform,"Ficha del personaje",panel,new Vector2(353,-42),new Vector2(490,402),false);
        infoName=Art(info.transform,"Nombre de la ficha",names[0],new Vector2(0,119),new Vector2(280,41));
        Text(info.transform,"HISTORIA",20,0,76,388,32,true);
        story=Text(info.transform,"",20,0,12,414,136);
        Art(info.transform,"Separador de habilidad",divider,new Vector2(0,-60),new Vector2(317,19));
        abilityIcon=Art(info.transform,"Icono de habilidad",icons[0],new Vector2(-149,-114),new Vector2(64,64));
        ability=Text(info.transform,"",22,33,-88,275,34,true);
        description=Text(info.transform,"",16,33,-126,280,60);

        var action=Art(canvas.transform,"Confirmar selección",button,new Vector2(353,-287),new Vector2(296,66));
        action.raycastTarget=true;
        confirm=action.gameObject.AddComponent<Button>();
        confirm.targetGraphic=action;
        confirm.transition=Selectable.Transition.SpriteSwap;
        confirm.spriteState=new SpriteState {highlightedSprite=hover,selectedSprite=selectedButton,pressedSprite=selectedButton,disabledSprite=disabled};
        confirmLabel=Text(action.transform,"CONFIRMAR SELECCIÓN",14,0,0,210,37,true);
        confirmLabel.color=Ivory;
        confirm.onClick.AddListener(Confirm);
        notice=Text(canvas.transform,"",17,353,-333,465,30);

        for(int i=0;i<cards.Length;i++)
            cards[i].navigation=new Navigation {mode=Navigation.Mode.Explicit,selectOnLeft=cards[(i+2)%3],selectOnRight=i==2?confirm:cards[i+1],selectOnDown=confirm};
        confirm.navigation=new Navigation {mode=Navigation.Mode.Explicit,selectOnLeft=cards[2],selectOnUp=cards[0]};
        Select(0);
        events.SetSelectedGameObject(cards[0].gameObject);
    }

    public void PrepareLocal(string player, System.Action<int> confirmed)
    {
        online=false;
        localPlayer=player; localConfirmed=confirmed; chosen=false;
        confirm.interactable=false;
        notice.text=player+" · selecciona un personaje · local sin red";
    }
    public void PrepareOnline(string player, System.Action<int> confirmed)
    {
        PrepareLocal(player,confirmed); online=true;
        notice.text=player+" · selecciona tu superviviente · online";
    }

    private void BuildCard(int index,float aspect)
    {
        var card=Art(canvas.transform,"Superviviente "+(index+1),null,new Vector2(-486+index*197,-41),new Vector2(186,394));
        card.color=new Color32(28,23,23,255);
        card.raycastTarget=true;
        var control=card.gameObject.AddComponent<Button>();
        control.targetGraphic=card;
        control.onClick.AddListener(()=>{ if(localConfirmed!=null && IsConfirmed)return; chosen=true; Select(index); });
        cards[index]=control;

        var pos=new Vector2(0,30);
        var size=new Vector2(180,235);
        var mask=Art(card.transform,"Abertura",aperture,pos,size);
        mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
        var portrait=Node(mask.transform,"Retrato original").gameObject.AddComponent<RawImage>();
        portrait.texture=portraits[index];portrait.raycastTarget=false;
        float targetAspect=size.x/size.y;
        portrait.uvRect=aspect>targetAspect?new Rect((1-targetAspect/aspect)*.5f,0,targetAspect/aspect,1)
            :new Rect(0,(1-aspect/targetAspect)*.5f,1,aspect/targetAspect);
        Fill(portrait.rectTransform);
        frames[index]=Art(card.transform,"Marco ojival",frame,pos,size);
        Art(card.transform,"Nombre",names[index],new Vector2(0,-110),new Vector2(161,29));
        markers[index]=Text(card.transform,"SELECCIONADO",12,0,-158,168,25,true);
    }

    private void Select(int index)
    {
        if(SelectedIndex!=index)IsConfirmed=false;
        SelectedIndex=index;
        for(int i=0;i<cards.Length;i++)
        {
            frames[i].sprite=i==index?selectedFrame:frame;
            markers[i].gameObject.SetActive(i==index);
        }
        infoName.sprite=names[index];
        story.text=Stories[index];
        abilityIcon.sprite=icons[index];
        ability.text=Abilities[index];
        description.text=Descriptions[index];
        confirm.interactable=!IsConfirmed && (localConfirmed==null || chosen);
        confirmLabel.text=IsConfirmed?"SELECCIÓN CONFIRMADA":"CONFIRMAR SELECCIÓN";
        if(localConfirmed!=null) { notice.richText=false; notice.text=localPlayer+" \u00b7 "+(online?(IsConfirmed?"confirmación enviada al Host":"elige y confirma · online"):(IsConfirmed?"listo local":"elige y confirma \u00b7 local sin red")); return; }
        notice.text=IsConfirmed?"Selección confirmada · demostración local":"Puedes cambiar de personaje";
    }

    private void Confirm()
    {
        if(IsConfirmed || (localConfirmed!=null && !chosen))return;
        IsConfirmed=true;
        Select(SelectedIndex);
        if(localConfirmed!=null)foreach(var card in cards)card.interactable=false;
        events.SetSelectedGameObject(cards[SelectedIndex].gameObject);
        localConfirmed?.Invoke(SelectedIndex);
    }

    private TMP_Text Text(Transform parent,string value,int size,float x,float y,float w,float h,bool title=false)
    {
        var text=Node(parent,value).gameObject.AddComponent<TextMeshProUGUI>();
        Place(text.rectTransform,new Vector2(x,y),new Vector2(w,h));
        text.font=title?heading:body;text.color=title?Red:Ivory;
        text.fontSize=size;text.text=value;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;
        return text;
    }

    private static Image Art(Transform parent,string name,Sprite sprite,Vector2 pos,Vector2 size,bool preserve=true)
    {
        var image=Node(parent,name).gameObject.AddComponent<Image>();
        Place(image.rectTransform,pos,size);
        image.sprite=sprite;image.preserveAspect=preserve;image.raycastTarget=false;
        return image;
    }

    private static RectTransform Node(Transform parent,string name)
    {
        var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        rect.SetParent(parent,false);return rect;
    }

    private static void Place(RectTransform rect,Vector2 pos,Vector2 size)
    {
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
        rect.anchoredPosition=pos;rect.sizeDelta=size;
    }

    private static void Fill(RectTransform rect)
    {
        rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
        rect.offsetMin=rect.offsetMax=Vector2.zero;
    }
}
