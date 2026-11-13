using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Online combat view only; no inventory, puzzle or series-result UI in this block.</summary>
public sealed class OnlineCombatHUD : MonoBehaviour
{
    private TMP_Text info,notice;
    private GameObject menu;
    private TMP_FontAsset font;
    private void Start()
    {
        var theme=Resources.Load<RoundUITheme>("OnlinePreparationTheme");font=theme.body;
        var canvas=new GameObject("Online combat HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.transform.SetParent(transform,false);
        canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        if(FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>()==null)new GameObject("Online HUD input",typeof(UnityEngine.EventSystems.EventSystem),typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule)).transform.SetParent(transform);
        info=Label(canvas.transform,new Vector2(260,-60),new Vector2(480,92));info.rectTransform.anchorMin=info.rectTransform.anchorMax=new Vector2(0,1);
        notice=Label(canvas.transform,new Vector2(0,90),new Vector2(900,64));notice.rectTransform.anchorMin=notice.rectTransform.anchorMax=new Vector2(.5f,0);
        menu=new GameObject("Online menu",typeof(RectTransform),typeof(Image));menu.transform.SetParent(canvas.transform,false);
        var mr=menu.GetComponent<RectTransform>();mr.anchorMin=Vector2.zero;mr.anchorMax=Vector2.one;mr.offsetMin=mr.offsetMax=Vector2.zero;menu.GetComponent<Image>().color=new Color(0,0,0,.9f);
        Button(menu.transform,"CONTINUAR",60,()=>SetMenu(false));
        Button(menu.transform,"OPCIONES",0,()=>{
            foreach(Transform child in menu.transform)child.gameObject.SetActive(false);
            var card=new GameObject("Local options",typeof(RectTransform)).GetComponent<RectTransform>();card.SetParent(menu.transform,false);card.sizeDelta=new Vector2(500,350);
            LocalOptionsControls.Build(card,font,()=>{Destroy(card.gameObject);foreach(Transform child in menu.transform)child.gameObject.SetActive(true);});
        });
        Button(menu.transform,"ABANDONAR SALA",-60,()=>{_ = OnlineSessionController.Instance.Leave(true);});menu.SetActive(false);
    }
    private void Update()
    {
        var session=OnlineSessionController.Instance;var actor=session!=null?session.GetComponent<OnlinePlayerInput>().Actor:null;
        if(actor==null || actor.Object==null || !actor.Object.IsValid || menu==null)return;
        if(Keyboard.current?.escapeKey.wasPressedThisFrame==true)SetMenu(!menu.activeSelf);
        info.text=actor.IsMonster?"MONSTRUO\nQ · Portal  "+actor.Cooldown.ToString("0.0")+" s   F · Trampa  "+actor.TrapCooldown.ToString("0.0")+" s\nDestino "+MansionRoundUI.PortalZoneName(actor.SelectedZone)+" · 1/2/3/4   Trampas "+actor.ActiveTraps+"/2":
            "SUPERVIVIENTE"+(actor.Flag(2)?" · HERIDO":"")+"\nQ · "+actor.GetComponent<SurvivorAbilities>().State.Ability+" · "+(actor.Cooldown>0?actor.Cooldown.ToString("0.0")+" s":"Disponible");
        notice.text=actor.Flag(5)?"Captura confirmada":actor.StunRemaining>0?"ATURDIDO · "+actor.StunRemaining.ToString("0.0")+" s":actor.TrapObject!=null?"Mantén clic izquierdo para liberarte · "+Mathf.RoundToInt(actor.EscapeProgress/5*100)+"%":actor.Message.ToString();
    }
    private void SetMenu(bool open){menu.SetActive(open);var sampler=OnlineSessionController.Instance.GetComponent<OnlinePlayerInput>();sampler.MenuOpen=open;sampler.Capture(!open);}
    private TMP_Text Label(Transform parent,Vector2 pos,Vector2 size)
    {var t=new GameObject("Status",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();t.transform.SetParent(parent,false);t.rectTransform.anchoredPosition=pos;t.rectTransform.sizeDelta=size;t.font=font;t.fontSize=21;t.color=new Color32(232,220,193,255);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
    private void Button(Transform parent,string title,float y,UnityEngine.Events.UnityAction action)
    {var node=new GameObject(title,typeof(RectTransform),typeof(Image),typeof(Button));node.transform.SetParent(parent,false);var rect=node.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(330,48);rect.anchoredPosition=new Vector2(0,y);node.GetComponent<Image>().color=new Color32(83,32,44,255);var t=Label(node.transform,Vector2.zero,new Vector2(320,44));t.text=title;node.GetComponent<Button>().onClick.AddListener(action);}
}
