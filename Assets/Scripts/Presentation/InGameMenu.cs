using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Local overlay only. Never changes game time or locks the opponent/world.</summary>
[DefaultExecutionOrder(-500)]
[RequireComponent(typeof(LocalSeriesSession))]
public sealed class InGameMenu : MonoBehaviour
{
    public static InGameMenu Instance {get;private set;}
    public static bool BlocksGameplay=>Instance!=null && Instance.IsOpen;
    public bool IsOpen {get;private set;}
    public bool OptionsOpen=>page==1;
    public Canvas MenuCanvas=>canvas;
    private LocalSeriesSession session;private MansionRoundUI roundUI;private PauseMenuTheme art;
    private Canvas canvas;private RectTransform root,card;private int page;private bool leaving;
    private Selectable[] controls;
    private InputSystemUIInputModule uiModule;private bool previousDeselect;
    private static readonly Color Ivory=new Color32(216,204,176,255),Gold=new Color32(168,138,80,255);
    private void Awake(){Instance=this;session=GetComponent<LocalSeriesSession>();roundUI=GetComponent<MansionRoundUI>();art=Resources.Load<PauseMenuTheme>("PauseMenu");}
    private void Update()
    {
        if(leaving)return;
        if(IsOpen && session.State.Current!=SeriesState.Phase.Playing){Close(false);return;}
        bool escape=Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame;
        if(escape && session.State.Current==SeriesState.Phase.Playing)
        {if(!IsOpen)Open();else if(page!=0)ShowPage(0);else Resume();}
        if(IsOpen && Keyboard.current!=null&&Keyboard.current.tabKey.wasPressedThisFrame && controls!=null)
        {
            int index=System.Array.FindIndex(controls,x=>EventSystem.current.currentSelectedGameObject==x.gameObject);
            int step=Keyboard.current.shiftKey.isPressed?-1:1;controls[(index+step+controls.Length)%controls.Length].Select();
        }
    }
    public void Open()
    {
        if(IsOpen||session.State.Current!=SeriesState.Phase.Playing||art==null)return;
        session.Puzzles?.CancelHealing();session.Puzzles?.CloseCode();session.Puzzles?.CancelReplacement();
        uiModule=EventSystem.current!=null?EventSystem.current.GetComponent<InputSystemUIInputModule>():null;
        if(uiModule!=null){previousDeselect=uiModule.deselectOnBackgroundClick;uiModule.deselectOnBackgroundClick=false;}
        IsOpen=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        var go=new GameObject("Local game menu",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.transform.SetParent(transform,false);
        canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=200;
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        root=go.GetComponent<RectTransform>();ShowPage(0);
    }
    public void Resume()=>Close(true);
    void Close(bool capture)
    {
        if(IsOpen&&uiModule!=null)uiModule.deselectOnBackgroundClick=previousDeselect;
        IsOpen=false;if(canvas!=null){canvas.gameObject.SetActive(false);Destroy(canvas.gameObject);}canvas=null;
        if(capture && session.State.Current==SeriesState.Phase.Playing)
        {
            var survivor=session.Combat!=null?session.Combat.GetComponent<SurvivorInput>():null;
            var monster=session.RoundInstance!=null?session.RoundInstance.GetComponentInChildren<MonsterInput>():null;
            if(survivor!=null&&survivor.enabled)survivor.CaptureGameplayCursor(true);
            else if(monster!=null&&monster.enabled)monster.CaptureGameplayCursor(true);
        }
        PlayerPrefs.Save();
    }
    public void ShowOptions(){if(IsOpen)ShowPage(1);}
    public void ConfirmLeave(){if(IsOpen)ShowPage(2);}
    public void LeaveMatch()
    {
        if(!IsOpen||page!=2||leaving)return;leaving=true;Close(false);
        if(OnlineSessionController.Instance?.GameplayRequested==true){_ = OnlineSessionController.Instance.Leave(true);return;}
        if(LocalStartFlow.Instance!=null)LocalStartFlow.Instance.Cancel();else SceneManager.LoadScene("MainMenuScene");
    }
    void ShowPage(int value)
    {
        page=value;foreach(Transform child in root){child.gameObject.SetActive(false);Destroy(child.gameObject);}
        var shade=Picture(root,"World continues",null,Vector2.zero,new Vector2(5000,3000));shade.color=new Color(.02f,.015f,.02f,.76f);shade.raycastTarget=true;
        card=Node(root,"Ceremonial menu",Vector2.zero,page==0?new Vector2(510,580):new Vector2(500,350));
        var panel=Picture(card,"Relicario",roundUI.theme.panel,Vector2.zero,card.sizeDelta);panel.preserveAspect=false;
        Label(card,page==0?"EL UMBRAL":page==1?"OPCIONES":"ABANDONAR PARTIDA",page==0?165:105,27,Gold);
        if(page==0)
        {
            var list=new Button[3];System.Action[] callbacks={Resume,ShowOptions,ConfirmLeave};string[] names={"Continuar","Opciones","Salir"};
            for(int i=0;i<3;i++)
            {
                var image=Picture(card,names[i],art.normal[i],new Vector2(0,110-i*125-20),new Vector2(240,240*540f/880));image.preserveAspect=true;
                var hit=Picture(card,names[i]+" action",null,new Vector2(0,110-i*125),new Vector2(350,72));hit.color=Color.clear;hit.raycastTarget=true;
                var button=hit.gameObject.AddComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.SpriteSwap;button.spriteState=new SpriteState{highlightedSprite=art.hover[i],selectedSprite=art.hover[i],pressedSprite=art.hover[i]};int index=i;button.onClick.AddListener(()=>callbacks[index]());list[i]=button;
            }
            Label(card,"La partida continúa mientras estás aquí",-218,15,Ivory);controls=list;
        }
        else if(page==1)controls=LocalOptionsControls.Build(card,roundUI.theme.body,()=>ShowPage(0));
        else
        {
            Label(card,"Volverás al menú principal.\nSe abandonará la partida"+(OnlineRound.Instance!=null?" online.":" local."),40,19,Ivory);
            controls=new Selectable[]{TextButton("VOLVER",new Vector2(-115,-80),()=>ShowPage(0)),TextButton("SALIR",new Vector2(115,-80),LeaveMatch)};
        }
        for(int i=0;i<controls.Length;i++)controls[i].navigation=new Navigation{mode=Navigation.Mode.Explicit,selectOnUp=controls[(i+controls.Length-1)%controls.Length],selectOnDown=controls[(i+1)%controls.Length]};controls[0].Select();
    }
    Button TextButton(string title,Vector2 position,System.Action action)
    {var image=Picture(card,title,roundUI.theme.button,position,new Vector2(210,65));image.raycastTarget=true;var text=Label(image.transform,title,0,17,Ivory);text.rectTransform.sizeDelta=new Vector2(190,50);var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(()=>action());return button;}
    TMP_Text Label(Transform parent,string value,float y,int size,Color color)
    {var text=Node(parent,value,new Vector2(0,y),new Vector2(430,75)).gameObject.AddComponent<TextMeshProUGUI>();text.text=value;text.font=roundUI.theme.body;text.fontSize=size;text.color=color;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;return text;}
    static RectTransform Node(Transform parent,string name,Vector2 pos,Vector2 size)
    {var t=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();t.SetParent(parent,false);t.anchorMin=t.anchorMax=Vector2.one*.5f;t.anchoredPosition=pos;t.sizeDelta=size;return t;}
    static Image Picture(Transform parent,string name,Sprite sprite,Vector2 pos,Vector2 size)
    {var image=Node(parent,name,pos,size).gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return image;}
    private void OnDestroy(){if(IsOpen&&uiModule!=null)uiModule.deselectOnBackgroundClick=previousDeselect;if(Instance==this)Instance=null;IsOpen=false;}
}
