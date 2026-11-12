using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MonsterBriefingView : MonoBehaviour
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private EventSystem events;
    [SerializeField] private TMP_FontAsset heading, body;
    [SerializeField] private Texture2D portrait;
    [SerializeField] private Sprite chosenTitle, frame, aperture, seal, divider, panel, statusPanel, portal, trap;
    [SerializeField] private Sprite button, hover, selected, disabled;

    private static readonly Color SubtitleRed = new Color32(218,133,137,255);
    private static readonly Color Ivory = new Color32(232,220,193,255);
    private Button ready, cancel;
    private TMP_Text readyLabel, status;
    private bool leaving;
    private Action localReady, localCancel;
    private bool online;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        var background = Picture(canvas.transform,"Fondo",null,Vector2.zero,Vector2.zero);
        background.color = new Color32(16,14,14,255);
        Fill(background.rectTransform);

        Portrait();
        Picture(canvas.transform,"Sello",seal,new Vector2(198,305),new Vector2(49,49));
        Picture(canvas.transform,"EL ELEGIDO",chosenTitle,new Vector2(198,248),new Vector2(530,83)).preserveAspect = true;
        Picture(canvas.transform,"Separador",divider,new Vector2(198,204),new Vector2(650,32));
        Label(canvas.transform,"Dios te ha elegido",29,198,170,708,43,true);
        Label(canvas.transform,"Dios te ha elegido para una labor, buscar y acabar con el último detractor que se niega al camino, acaba con él sin miedo, hijo mío, y serás iluminado por siempre",24,198,105,682,98);

        Section("Tu misión",panel,new Vector2(2,-85),new Vector2(342,220));
        Label(canvas.transform,"Encuentra al superviviente, impide su escape y acaba con él antes de que consiga abandonar la mansión",22,2,-109,273,120);
        Section("Tus habilidades",panel,new Vector2(390,-85),new Vector2(426,220));
        Ability(portal,"Portales","Elige un destino y viaja a un portal de la mansión.",300);
        Ability(trap,"Trampa de oso","Colócala en el suelo para atrapar al superviviente.",480);

        Section("Preparación",statusPanel,new Vector2(198,-242),new Vector2(696,90),-22);
        status = Label(canvas.transform,"Demostración local. Confirma cuando estés preparado.",20,198,-263,645,32);

        ready = ActionButton("ESTOY LISTO",new Vector2(68,-317),MarkReady,out readyLabel);
        cancel = ActionButton("Cancelar partida",new Vector2(328,-317),Cancel,out _);
        LinkButtons();
        events.SetSelectedGameObject(ready.gameObject);
    }

    public void PrepareLocal(string player, Action onReady, Action onCancel)
    {
        online=false;
        localReady=onReady; localCancel=onCancel;
        status.text=player+" · Monstruo · preparación local sin red";
    }
    public void PrepareOnline(string player, Action onReady, Action onCancel)
    {
        PrepareLocal(player,onReady,onCancel); online=true;
        status.text=player+" · Monstruo · conectado online";
    }

    private void MarkReady()
    {
        if (!ready.interactable || leaving) return;
        readyLabel.text = "LISTO";
        ready.interactable = false;
        status.text = online ? "Confirmación enviada al Host. Esperando al otro jugador." : "Esperando al otro jugador. Modo de demostración sin conexión.";
        events.SetSelectedGameObject(cancel.gameObject);
        localReady?.Invoke();
    }

    private void Cancel()
    {
        if (leaving) return;
        leaving = true;
        ready.interactable = cancel.interactable = false;
        if(localCancel != null) localCancel();
        else SceneManager.LoadSceneAsync("MainMenuScene");
    }

    private void LinkButtons()
    {
        ready.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = cancel };
        cancel.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = ready };
    }

    private void Portrait()
    {
        var pos = new Vector2(-405,7);
        var size = new Vector2(405,529);
        var mask = Picture(canvas.transform,"Abertura ojival",aperture,pos,size);
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var image = Node(mask.transform,"Retrato original").gameObject.AddComponent<RawImage>();
        image.texture = portrait;
        image.raycastTarget = false;
        float height = (880f/1186f)/(405f/529f);
        image.uvRect = new Rect(0,(1-height)*.5f,1,height);
        Fill(image.rectTransform);
        Picture(canvas.transform,"Marco ceremonial",frame,pos,size);
    }

    private void Section(string title, Sprite art, Vector2 pos, Vector2 size, float headingOffset = -44)
    {
        Picture(canvas.transform,title,art,pos,size);
        Label(canvas.transform,title,24,pos.x,pos.y+size.y*.5f+headingOffset-9,size.x-32,34,true);
    }

    private void Ability(Sprite icon,string title,string description,float x)
    {
        Picture(canvas.transform,title,icon,new Vector2(x,-71),new Vector2(50,50));
        Label(canvas.transform,title,18,x,-109,176,29,true);
        Label(canvas.transform,description,16,x,-150,178,63);
    }

    private Button ActionButton(string title,Vector2 pos,Action action,out TMP_Text label)
    {
        var image=Picture(canvas.transform,title,button,pos,new Vector2(244,67));
        image.raycastTarget=true;
        var control=image.gameObject.AddComponent<Button>();
        control.targetGraphic=image;
        control.transition=Selectable.Transition.SpriteSwap;
        control.spriteState=new SpriteState {highlightedSprite=hover,selectedSprite=selected,pressedSprite=selected,disabledSprite=disabled};
        label=Label(image.transform,title,18,0,0,205,37,true);
        label.color=Ivory;
        control.onClick.AddListener(()=>action());
        return control;
    }

    private TMP_Text Label(Transform parent,string text,float size,float x,float y,float w,float h,bool title=false)
    {
        var label=Node(parent,text).gameObject.AddComponent<TextMeshProUGUI>();
        Place(label.rectTransform,new Vector2(x,y),new Vector2(w,h));
        label.font=title?heading:body;label.color=title?SubtitleRed:Ivory;
        label.fontSize=size;label.text=text;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;
        return label;
    }

    private static Image Picture(Transform parent,string name,Sprite sprite,Vector2 pos,Vector2 size)
    {
        var image=Node(parent,name).gameObject.AddComponent<Image>();
        Place(image.rectTransform,pos,size);
        image.sprite=sprite;image.raycastTarget=false;
        return image;
    }

    private static RectTransform Node(Transform parent,string name)
    {
        var node=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        node.SetParent(parent,false);
        return node;
    }

    private static void Place(RectTransform rect,Vector2 pos,Vector2 size)
    {
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=pos;rect.sizeDelta=size;
    }

    private static void Fill(RectTransform rect)
    {
        rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
    }
}
