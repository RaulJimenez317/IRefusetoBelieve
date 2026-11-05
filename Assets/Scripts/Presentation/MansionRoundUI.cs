using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>Reads existing authority state. UI never advances days, cooldowns or records a winner.</summary>
public sealed class MansionRoundUI : MonoBehaviour
{
    public RoundUITheme theme;
    public static MansionRoundUI Instance { get; private set; }
    public static bool OwnsPresentation => Instance!=null && Instance.Built && Instance.session!=null && Instance.session.Puzzles!=null && Instance.session.Puzzles.Ready && Instance.session.State.Current is SeriesState.Phase.Playing or SeriesState.Phase.RoundResult or SeriesState.Phase.FinalResult;
    public bool Built { get; private set; }
    private LocalSeriesSession session;
    private Canvas canvas;
    private RectTransform survivorRoot,monsterRoot,hud,modal;
    private CanvasGroup dayGroup;
    private Image dayArt;
    private TMP_Text day,health,progress,context,skill,monsterSkill,score;
    private readonly Image[] itemIcons=new Image[3];
    private readonly TMP_Text[] itemNames=new TMP_Text[3];
    private readonly Image[] cooldowns=new Image[3];
    private Image survivorIcon;
    private string modalKey="",digits="";
    private TMP_Text modalBody,codeText;
    private int replaceSlot=-1,resultSeat,lastResultRound;
    private Button confirm;
    private static readonly Color Ivory=new Color32(216,204,176,255),Gold=new Color32(168,138,80,255),Danger=new Color32(166,64,74,255);
    private void Awake() { session=GetComponent<LocalSeriesSession>(); }
    private void Start()
    {
        if(theme==null || !theme.Complete) { Debug.LogError("Round UI: faltan recursos del tema; se conserva el HUD anterior.",this);return; }
        Instance=this;
        var root=new GameObject("Mansion round Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.transform.SetParent(transform,false);
        root.layer=5;
        canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        if(FindAnyObjectByType<EventSystem>()==null)
            new GameObject("Round UI EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule)).transform.SetParent(transform,false);
        hud=Node(root.transform,"Role HUD",Vector2.zero,new Vector2(1280,720));
        day=Text(hud,"Día",24,new Vector2(0,320),new Vector2(180,40),true);
        score=Text(hud,"Serie",17,new Vector2(390,320),new Vector2(430,45));
        survivorRoot=Node(hud,"Survivor HUD",Vector2.zero,new Vector2(1280,720));
        health=Text(survivorRoot,"Heridas",19,new Vector2(-470,300),new Vector2(290,70));
        progress=Text(survivorRoot,"Puzzle progress",16,new Vector2(-470,220),new Vector2(300,85));
        for(int i=0;i<3;i++)
        {
            var card=Art(survivorRoot,"Inventory slot "+i,theme.slot,new Vector2((i-1)*135,-287),new Vector2(124,106));
            itemIcons[i]=Art(card.transform,"Item",null,new Vector2(0,7),new Vector2(42,42));
            itemNames[i]=Text(card.transform,"",14,new Vector2(0,-27),new Vector2(108,36));
        }
        var abilityPanel=Art(survivorRoot,"Ability",theme.smallPanel,new Vector2(-455,-278),new Vector2(315,128));
        survivorIcon=Art(abilityPanel.transform,"Ability icon",null,new Vector2(-113,3),new Vector2(45,45));
        skill=Text(abilityPanel.transform,"",17,new Vector2(35,0),new Vector2(222,78));
        cooldowns[0]=Meter(abilityPanel.transform,new Vector2(30,-43),230);
        context=Text(survivorRoot,"Context",20,new Vector2(0,-190),new Vector2(900,68));
        monsterRoot=Node(hud,"Monster HUD",Vector2.zero,new Vector2(1280,720));
        var monsterPanel=Art(monsterRoot,"Monster abilities",theme.smallPanel,new Vector2(-345,-235),new Vector2(560,235));
        Art(monsterPanel.transform,"Portal icon",theme.abilities[3],new Vector2(-220,35),new Vector2(40,40));
        Art(monsterPanel.transform,"Trap icon",theme.abilities[4],new Vector2(-220,-35),new Vector2(40,40));
        monsterSkill=Text(monsterPanel.transform,"",17,new Vector2(25,0),new Vector2(385,160));
        cooldowns[1]=Meter(monsterRoot,new Vector2(-360,-346),280);cooldowns[2]=Meter(monsterRoot,new Vector2(-360,-357),280);
        Action(hud,"Alternar jugador",new Vector2(470,-305),()=>session.Observe(3-session.ObservedPlayer),new Vector2(260,58));
        Text(hud,"Esc · liberar cursor",14,new Vector2(470,-346),new Vector2(260,23));
        var dayRoot=Node(root.transform,"Day ceremony",Vector2.zero,new Vector2(1280,720));
        Art(dayRoot,"Darkness",null,Vector2.zero,new Vector2(4000,2000)).color=new Color32(16,14,14,255);
        Art(dayRoot,"Three leaf seal",theme.seal,new Vector2(0,190),new Vector2(70,70));
        dayArt=Art(dayRoot,"Day title",theme.days[0],Vector2.zero,new Vector2(790,270));
        Art(dayRoot,"Tracery",theme.divider,new Vector2(0,-175),new Vector2(420,40));
        dayGroup=dayRoot.gameObject.AddComponent<CanvasGroup>();
        modal=Node(root.transform,"Modal",Vector2.zero,new Vector2(1280,720));
        Built=true;
    }
    private void OnDestroy() { if(Instance==this)Instance=null; }
    public static int OutcomeIndex(SeriesState.Role role,bool won) => role==SeriesState.Role.Monster?(won?1:0):(won?3:2);
    private void Update()
    {
        if(!Built)return;
        var world=session.Puzzles;bool ready=world!=null && world.Ready;
        hud.gameObject.SetActive(ready && session.State.Current==SeriesState.Phase.Playing && !world.combat.State.Transitioning);
        dayGroup.gameObject.SetActive(ready && session.State.Current==SeriesState.Phase.Playing && world.combat.State.Transitioning);
        if(!ready) { modalKey="";modal.gameObject.SetActive(false);return; }
        var state=world.combat.State;
        bool survivor=session.State.RoleOf(session.ObservedPlayer)==SeriesState.Role.Survivor;
        survivorRoot.gameObject.SetActive(survivor);monsterRoot.gameObject.SetActive(!survivor);
        day.text="Día "+state.Day;health.text=state.Wounded?"HERIDO · velocidad reducida":"SIN HERIDAS";health.color=state.Wounded?Danger:Ivory;
        health.text+="\nCapturas "+state.Captures+"/3";
        progress.text=$"Cajas {(world.State.SafeOpened(0)?1:0)+(world.State.SafeOpened(1)?1:0)}/2 \u00b7 Energía {(world.State.Powered?"activa":"inactiva")}\nPrincipal {(world.State.CodeAccepted(0)?"aceptado":"pendiente")}\nSótano {(world.State.CodeAccepted(1)?"aceptado":"pendiente")}";
        string Name(int seat)=>LocalStartFlow.Instance!=null?LocalStartFlow.Instance.PlayerName(seat):"Jugador "+seat;
        score.text=$"Ronda {session.State.Round} · {Name(1)} {session.State.Wins(1)} — {session.State.Wins(2)} {Name(2)}";
        if(dayGroup.gameObject.activeSelf)
        {
            dayArt.sprite=theme.days[Mathf.Clamp(state.PresentedDay-1,0,2)];
            float remaining=(float)state.DayTransitionRemaining(Time.timeAsDouble);
            dayGroup.alpha=Mathf.Clamp01(Mathf.Min((1-remaining)/.12f,remaining/.12f));
            dayGroup.blocksRaycasts=true;
        }
        if(survivor)
        {
            for(int i=0;i<3;i++)
            {
                var item=world.State.Slot(i);itemIcons[i].gameObject.SetActive(item.HasValue);
                if(item.HasValue)itemIcons[i].sprite=theme.items[(int)item.Value];
                itemNames[i].text=item.HasValue?ShortName(item.Value):"VACÍO";
                itemNames[i].color=item==world.Selected?Gold:Ivory;
            }
            var ability=world.player.GetComponent<SurvivorAbilities>();var a=ability.State;
            survivorIcon.sprite=theme.abilities[(int)a.Ability];
            double remaining=a.Remaining(Time.timeAsDouble);
            skill.text=$"Q · {a.Ability switch { SurvivorAbilityState.Kind.Parry=>"Parry",SurvivorAbilityState.Kind.Dodge=>"Evasión",_=>"Pistola" }}\n{(!ability.Allowed?"No disponible":a.Ability==SurvivorAbilityState.Kind.Pistol && a.Ammo==0?"Sin munición":remaining>0?$"Recarga {remaining:0.0} s":"Disponible")}"+(a.Ability==SurvivorAbilityState.Kind.Pistol?$" · {a.Ammo} balas":"");
            skill.text+="\n"+ability.Notice;
            cooldowns[0].fillAmount=a.Cooldown>0?(float)(remaining/a.Cooldown):0;
            var pickup=world.Nearest(true);var target=world.Nearest(false);
            var restraint=world.player.GetComponent<SurvivorRestraint>();
            context.text=restraint!=null && restraint.IsTrapped?$"Mantén clic izquierdo para liberarte · {restraint.Progress:0.0} / 5 s"
                :pickup!=null?"E · Recoger "+pickup.label:target!=null?"Clic izquierdo · "+target.label
                :world.State.Has(MansionPuzzleState.Item.CodeNote) && world.Selected==MansionPuzzleState.Item.CodeNote?"NOTA · Código "+world.State.Code:world.Notice;
            if(world.combat.MonsterStatus!=null && world.combat.MonsterStatus.IsStunned)context.text+=$"\nMonstruo aturdido {world.combat.MonsterStatus.Remaining:0.0}s";
        }
        else
        {
            var actor=session.RoundInstance.GetComponentInChildren<MonsterMotor>();var abilities=actor.GetComponent<MonsterAbilities>();var stun=actor.GetComponent<LocalMonsterStatus>();
            monsterSkill.text=$"Q · Portal · {Available(abilities.PortalRemaining)} · Zona {abilities.SelectedZone+1} [1–4]\nF · Trampa · {Available(abilities.TrapRemaining)} · {abilities.ActiveTraps}/{abilities.TrapLimit}\nClic izquierdo · {(!actor.CanAct?"Ataque bloqueado":actor.GetComponent<MonsterAttack>().Presenting?"Atacando":"Atacar")} · Capturas {state.Captures}/3\n{(stun.IsStunned?$"Aturdido {stun.Remaining:0.0} s":abilities.Notice)}";
            cooldowns[1].fillAmount=abilities.PortalFraction;cooldowns[2].fillAmount=abilities.TrapFraction;
        }
        if(session.State.Current==SeriesState.Phase.RoundResult && lastResultRound!=session.State.Round)
        { lastResultRound=session.State.Round;resultSeat=session.ObservedPlayer;modalKey=""; }
        string key=session.State.Current is SeriesState.Phase.RoundResult or SeriesState.Phase.FinalResult?"result-"+session.State.Current+"-"+resultSeat
            :world.ReplacementTarget!=null?"replace-"+world.ReplacementTarget.GetEntityId():world.CodeTarget!=null?"code-"+world.CodeTarget.GetEntityId():"";
        if(key!=modalKey) { modalKey=key;BuildModal(world,key); }
        modal.gameObject.SetActive(key!="");
        if(key.StartsWith("code") && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)world.CloseCode();
        if(key.StartsWith("replace") && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)world.CancelReplacement();
    }
    private string PlayerName(int seat)=>LocalStartFlow.Instance!=null?LocalStartFlow.Instance.PlayerName(seat):"Jugador "+seat;
    private void BuildModal(MansionPuzzleWorld world,string key)
    {
        foreach(Transform child in modal) { child.gameObject.SetActive(false);Destroy(child.gameObject); }
        if(key=="")return;
        var shade=Art(modal,"Shade",null,Vector2.zero,new Vector2(4000,2000));shade.color=new Color(0.063f,.055f,.055f,.97f);shade.raycastTarget=true;
        Art(modal,"Relicario",theme.panel,Vector2.zero,new Vector2(920,580));
        if(key.StartsWith("replace"))
        {
            replaceSlot=-1;Text(modal,"INVENTARIO LLENO",28,new Vector2(0,165),new Vector2(760,45),true);
            modalBody=Text(modal,"Elige qué objeto dejar en el suelo",21,new Vector2(0,112),new Vector2(760,50));
            for(int i=0;i<3;i++) { int index=i;var item=world.State.Slot(i);Action(modal,ShortName(item.Value),new Vector2((i-1)*240,15),()=>{replaceSlot=index;modalBody.text="Reemplazar: "+ShortName(item.Value);confirm.interactable=true;},new Vector2(225,75)); }
            confirm=Action(modal,"CONFIRMAR",new Vector2(-140,-125),()=>world.ConfirmReplacement(replaceSlot));confirm.interactable=false;
            Action(modal,"CANCELAR",new Vector2(140,-125),world.CancelReplacement);
        }
        else if(key.StartsWith("code"))
        {
            digits="";Text(modal,world.CodeTarget.index==0?"SALIDA PRINCIPAL":"SALIDA DEL SÓTANO",27,new Vector2(0,185),new Vector2(750,45),true);
            codeText=Text(modal,"— — — —",32,new Vector2(0,135),new Vector2(600,45));
            for(int i=0;i<10;i++) { string digit=i.ToString();int row=i==0?3:(i-1)/3,col=i==0?1:(i-1)%3;Action(modal,digit,new Vector2((col-1)*100,65-row*55),()=>{if(digits.Length<4){digits+=digit;codeText.text=digits;world.CodeTarget?.GetComponent<MansionKeypadAudio>()?.Click();}},new Vector2(90,50)); }
            Action(modal,"BORRAR",new Vector2(-235,-140),()=>{digits="";codeText.text="— — — —";},new Vector2(190,55));
            Action(modal,"CONFIRMAR",new Vector2(0,-190),()=>{if(!world.SubmitCode(digits))codeText.text="Código incorrecto";});
            Action(modal,"CERRAR",new Vector2(235,-140),world.CloseCode,new Vector2(190,55));
        }
        else
        {
            int seat=resultSeat==0?session.ObservedPlayer:resultSeat;
            var last=session.State.Results.Last();bool won=last.Winner==seat;var role=seat==last.SurvivorPlayer?SeriesState.Role.Survivor:SeriesState.Role.Monster;
            Art(modal,"Outcome artwork",theme.outcomes[OutcomeIndex(role,won)],new Vector2(0,100),new Vector2(760,190));
            Text(modal,$"{PlayerName(seat)} · {(role==SeriesState.Role.Monster?"Monstruo":"Superviviente")}\nRonda {last.Round} · ganó {PlayerName(last.Winner)}\nMarcador {session.State.Wins(1)} — {session.State.Wins(2)}"+(session.State.Current==SeriesState.Phase.FinalResult?$"\nGanador de la serie: {PlayerName(session.State.Winner)}":""),23,new Vector2(0,-40),new Vector2(760,130));
            Action(modal,"Ver otro jugador",new Vector2(-170,-165),()=>{resultSeat=3-seat;modalKey="";});
            Action(modal,session.State.Current==SeriesState.Phase.FinalResult?"NUEVA SERIE":"CONTINUAR",new Vector2(170,-165),()=>{confirm.interactable=false;if(LocalStartFlow.Instance!=null)LocalStartFlow.Instance.ContinueSeries(session);else if(session.State.Current==SeriesState.Phase.FinalResult)session.NewMatch();else session.Advance();modalKey="";},out confirm);
        }
        var first=modal.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.interactable);if(first!=null)first.Select();
    }
    public static string ShortName(MansionPuzzleState.Item item)=>item switch { MansionPuzzleState.Item.Key1=>"Llave 1",MansionPuzzleState.Item.Key2=>"Llave 2",MansionPuzzleState.Item.Key3=>"Llave 3",MansionPuzzleState.Item.Hammer=>"Martillo",MansionPuzzleState.Item.Fuse=>"Fusible",_=>"Nota" };
    private static string Available(float time)=>time>0?$"{time:0.0}s":"Lista";
    private Image Meter(Transform parent,Vector2 pos,float width)
    {
        var art=Art(parent,"Cooldown",null,pos,new Vector2(width,3));art.color=Danger;art.sprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),new Vector2(.5f,.5f));art.type=Image.Type.Filled;art.fillMethod=Image.FillMethod.Horizontal;return art;
    }
    private Button Action(Transform parent,string label,Vector2 pos,Action click,Vector2? size=null)
    {
        var art=Art(parent,label,theme.button,pos,size??new Vector2(285,65));art.raycastTarget=true;
        var button=art.gameObject.AddComponent<Button>();button.targetGraphic=art;
        Text(art.transform,label,17,Vector2.zero,new Vector2(art.rectTransform.sizeDelta.x-35,45));button.onClick.AddListener(()=>click());return button;
    }
    private void Action(Transform parent,string label,Vector2 pos,Action click,out Button button) => button=Action(parent,label,pos,click);
    private Image Art(Transform parent,string name,Sprite sprite,Vector2 position,Vector2 size)
    {var rect=Node(parent,name,position,size);var image=rect.gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return image;}
    private TMP_Text Text(Transform parent,string value,int size,Vector2 pos,Vector2 bounds,bool heading=false)
    {var rect=Node(parent,value,pos,bounds);var text=rect.gameObject.AddComponent<TextMeshProUGUI>();text.font=heading?theme.heading:theme.body;text.fontSize=size;text.color=heading?Gold:Ivory;text.text=value;text.richText=false;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;return text;}
    private static RectTransform Node(Transform parent,string name,Vector2 pos,Vector2 size)
    {var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.gameObject.layer=5;rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=pos;rect.sizeDelta=size;return rect;}
}
