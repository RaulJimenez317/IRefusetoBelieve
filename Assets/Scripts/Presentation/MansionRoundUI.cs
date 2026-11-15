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
    public bool InteractionModalVisible => modal!=null&&modal.gameObject.activeInHierarchy&&session.State.Current==SeriesState.Phase.Playing;
    public string CodeFeedbackText=>codeText!=null?codeText.text:"";
    public void PresentCodeFeedback(bool accepted){if(!accepted&&modalKey.StartsWith("code")&&codeText!=null)codeText.text="Código incorrecto";}
    private LocalSeriesSession session;
    private Canvas canvas;
    private RectTransform survivorRoot,monsterRoot,hud,modal;
    private CanvasGroup dayGroup;
    private Image dayArt;
    private TMP_Text aimReticle,itemDetails,monsterContext,healingPercent;
    private RectTransform healingRoot;
    private Image healingFill;
    public bool HealingVisible => healingRoot != null && healingRoot.gameObject.activeInHierarchy;
    public float DisplayedHealingFraction => healingFill != null ? healingFill.fillAmount : 0;
    public string DisplayedMonsterNotice => monsterContext != null ? monsterContext.text : "";
    private TMP_Text day,health,progress,context,skill,monsterSkill,trapSkill,score,objectiveTitle,portalHint;
    private readonly TMP_Text[] scoreNames=new TMP_Text[2],scoreValues=new TMP_Text[2],zoneNames=new TMP_Text[4];
    private readonly Image[] zoneCards=new Image[4],zoneMarks=new Image[4],slotFrames=new Image[3];
    private readonly PortalZoneGlyph[] zoneGlyphs=new PortalZoneGlyph[4];
    private int displayedZone=-1; private bool displayingPortalCast;
    public int DisplayedPortalZone => displayedZone;
    public bool DisplayingPortalCast => displayingPortalCast;
    private Sprite circleSprite;
    private readonly Image[] itemIcons=new Image[3];
    private readonly TMP_Text[] itemNames=new TMP_Text[3];
    private readonly Image[] cooldowns=new Image[3];
    private Image survivorIcon;
    private string modalKey="",digits="";
    private TMP_Text modalBody,codeText;
    private TMP_Text onlineVotes;
    private int replaceSlot=-1,resultSeat,lastResultRound;
    private Button confirm;
    private static readonly Color Ivory=new Color32(216,204,176,255),Gold=new Color32(168,138,80,255),Danger=new Color32(166,64,74,255);
    private static readonly Color Iron=new Color32(24,23,27,248),Wine=new Color32(83,32,44,255),MutedGold=new Color32(113,95,70,255),Spectral=new Color32(123,183,164,255);
    public static string PortalZoneName(int index) => GameMaps.PortalName(index);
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
        day=Text(hud,"Día",21,new Vector2(0,325),new Vector2(140,35),true);
        var objectives=Plaque(hud,"Objectives plaque",new Vector2(0,1),new Vector2(190,-112),new Vector2(340,190));
        Art(objectives,"Seal",theme.seal,new Vector2(-133,40),new Vector2(28,28));
        objectiveTitle=Text(objectives,"PROPÓSITO",14,new Vector2(5,40),new Vector2(235,25),true);
        Art(objectives,"Divider",theme.divider,new Vector2(0,20),new Vector2(278,17));
        var scoreboard=Plaque(hud,"Series scoreboard",new Vector2(1,1),new Vector2(-181,-80),new Vector2(322,130));
        score=Text(scoreboard,"SERIE LOCAL",12,new Vector2(0,27),new Vector2(265,23),true);
        for(int i=0;i<2;i++)
        {
            scoreNames[i]=Text(scoreboard,"",13,new Vector2(i==0?-76:76,1),new Vector2(138,24));
            scoreNames[i].overflowMode=TextOverflowModes.Ellipsis;
            scoreValues[i]=Text(scoreboard,"0",22,new Vector2(i==0?-76:76,-28),new Vector2(90,48),true);
        }
        var scoreLine=Art(scoreboard,"Divider",null,new Vector2(0,-18),new Vector2(1,45));scoreLine.color=Wine;
        var dayPlate=Plaque(hud,"Day medallion",new Vector2(.5f,1),new Vector2(0,-36),new Vector2(126,60));
        day.transform.SetParent(dayPlate,false);day.rectTransform.anchoredPosition=Vector2.zero;
        progress=Text(objectives,"Objectives",14,new Vector2(0,-37),new Vector2(280,105));progress.richText=true;
        progress.alignment=TextAlignmentOptions.TopLeft;
        survivorRoot=Node(hud,"Survivor HUD",Vector2.zero,new Vector2(1280,720));
        health=Text(survivorRoot,"Heridas",16,new Vector2(0,295),new Vector2(200,28));
        for(int i=0;i<3;i++)
        {
            var card=Art(survivorRoot,"Inventory slot "+i,null,new Vector2(350+i*100,-290),new Vector2(88,88));
            Edge(card.rectTransform,new Vector2(1,0),new Vector2(-250+i*100,70));
            slotFrames[i]=card;card.color=MutedGold;
            Art(card.transform,"Iron inset",null,Vector2.zero,new Vector2(86,86)).color=Iron;
            Art(card.transform,"Votive line",null,new Vector2(0,-7),new Vector2(68,1)).color=Wine;
            itemIcons[i]=Art(card.transform,"Item",null,new Vector2(0,10),new Vector2(43,43));
            itemNames[i]=Text(card.transform,"",13,new Vector2(0,-24),new Vector2(82,30));
        }
        itemDetails=Text(survivorRoot,"",16,Vector2.zero,new Vector2(280,86));
        itemDetails.name="Selected item details";itemDetails.color=Color.white;itemDetails.alignment=TextAlignmentOptions.TopLeft;itemDetails.raycastTarget=false;
        Edge(itemDetails.rectTransform,new Vector2(1,0),new Vector2(-158,170));
        var itemShadow=itemDetails.gameObject.AddComponent<Shadow>();itemShadow.effectColor=Color.black;itemShadow.effectDistance=new Vector2(1,-1);
        survivorIcon=AbilityDial(survivorRoot,"Survivor skill",new Vector2(-548,-277),theme.abilities[0],0,out skill);
        healingRoot=Node(survivorRoot,"Healing medallion",Vector2.zero,new Vector2(210,150));
        Edge(healingRoot,new Vector2(.5f,0),new Vector2(0,250));
        Art(healingRoot,"Iron ring",circleSprite,Vector2.zero,new Vector2(94,94)).color=Iron;
        healingFill=Art(healingRoot,"Healing progress",circleSprite,Vector2.zero,new Vector2(88,88));
        healingFill.color=new Color32(83,192,113,255);healingFill.type=Image.Type.Filled;
        healingFill.fillMethod=Image.FillMethod.Radial360;healingFill.fillOrigin=2;healingFill.fillClockwise=true;
        Art(healingRoot,"Inner seal",circleSprite,Vector2.zero,new Vector2(70,70)).color=Iron;
        healingPercent=Text(healingRoot,"0%",21,Vector2.zero,new Vector2(70,35));
        Text(healingRoot,"CURANDO",17,new Vector2(0,65),new Vector2(200,30)).color=new Color32(143,223,161,255);
        Text(healingRoot,"Mantén clic izquierdo",15,new Vector2(0,-66),new Vector2(240,35)).color=Color.white;
        healingRoot.gameObject.SetActive(false);
        aimReticle=Text(survivorRoot,"+",28,Vector2.zero,new Vector2(40,40));aimReticle.color=Color.white;aimReticle.raycastTarget=false;
        context=Text(survivorRoot,"Context",18,new Vector2(0,-180),new Vector2(650,62));context.color=Color.white;
        var shadow=context.gameObject.AddComponent<Shadow>();shadow.effectColor=Color.black;shadow.effectDistance=new Vector2(1,-1);
        monsterRoot=Node(hud,"Monster HUD",Vector2.zero,new Vector2(1280,720));
        AbilityDial(monsterRoot,"Portal",new Vector2(-548,-277),theme.abilities[3],1,out monsterSkill);
        AbilityDial(monsterRoot,"Trap",new Vector2(-365,-277),theme.abilities[4],2,out trapSkill);
        BuildPortalDestinations();
        monsterContext=Text(monsterRoot,"",18,Vector2.zero,new Vector2(650,65));monsterContext.color=Color.white;
        Edge(monsterContext.rectTransform,new Vector2(.5f,0),new Vector2(0,210));
        var monsterShadow=monsterContext.gameObject.AddComponent<Shadow>();monsterShadow.effectColor=Color.black;monsterShadow.effectDistance=new Vector2(1,-1);
        Action(hud,"Alternar jugador",new Vector2(520,292),()=>session.Observe(3-session.ObservedPlayer),new Vector2(190,45));
        Text(hud,"Esc · menú · F1 cursor",12,new Vector2(520,260),new Vector2(190,22));
        var dayRoot=Node(root.transform,"Day ceremony",Vector2.zero,new Vector2(1280,720));
        Art(dayRoot,"Darkness",null,Vector2.zero,new Vector2(4000,2000)).color=new Color32(16,14,14,255);
        Art(dayRoot,"Three leaf seal",theme.seal,new Vector2(0,190),new Vector2(70,70));
        dayArt=Art(dayRoot,"Day title",theme.days[0],Vector2.zero,new Vector2(790,270));
        Art(dayRoot,"Tracery",theme.divider,new Vector2(0,-175),new Vector2(420,40));
        dayGroup=dayRoot.gameObject.AddComponent<CanvasGroup>();
        modal=Node(root.transform,"Modal",Vector2.zero,new Vector2(1280,720));
        Stretch(hud);Stretch(survivorRoot);Stretch(monsterRoot);

        Edge(health.rectTransform,new Vector2(.5f,1),new Vector2(0,-80));


        Edge(context.rectTransform,new Vector2(.5f,0),new Vector2(0,165));
        Edge(hud.Find("Alternar jugador").GetComponent<RectTransform>(),new Vector2(1,1),new Vector2(-117,-178));
        Edge(hud.Find("Esc · menú · F1 cursor").GetComponent<RectTransform>(),new Vector2(1,1),new Vector2(-117,-218));
        if(OnlineRound.Instance!=null)hud.Find("Alternar jugador").gameObject.SetActive(false);
        Built=true;
        if(GetComponent<InGameMenu>()==null)gameObject.AddComponent<InGameMenu>();
    }
    private void OnDestroy() { if(Instance==this)Instance=null;if(circleSprite!=null){Destroy(circleSprite.texture);Destroy(circleSprite);} }
    public static int OutcomeIndex(SeriesState.Role role,bool won) => role==SeriesState.Role.Monster?(won?1:0):(won?3:2);
    private void Update()
    {
        if(!Built)return;
        // Network despawn and scene unload need not occur in the same render frame.
        // Never fall back to the inactive training actors during that interval.
        if(OnlineWorld.Instance!=null && (OnlineRound.Instance==null || !OnlineSessionController.Instance.GameplayRequested
            || OnlineWorld.Instance.Monster==null || OnlineWorld.Instance.Survivor==null))
        {canvas.enabled=false;return;}
        canvas.enabled=true;
        var world=session.Puzzles;bool ready=world!=null && world.Ready;
        hud.gameObject.SetActive(ready && session.State.Current==SeriesState.Phase.Playing && !world.combat.State.Transitioning);
        dayGroup.gameObject.SetActive(ready && session.State.Current==SeriesState.Phase.Playing && world.combat.State.Transitioning);
        if(!ready) { modalKey="";modal.gameObject.SetActive(false);return; }
        var state=world.combat.State;
        if(state.Winner==LocalCombatState.Result.Monster&&state.CaptureVisualRemaining(Time.timeAsDouble)>0)
        {hud.gameObject.SetActive(false);dayGroup.gameObject.SetActive(false);modal.gameObject.SetActive(false);modalKey="";return;}
        bool survivor=session.State.RoleOf(session.ObservedPlayer)==SeriesState.Role.Survivor;
        survivorRoot.gameObject.SetActive(survivor);monsterRoot.gameObject.SetActive(!survivor);
        day.text="Día "+state.Day;health.text=state.Wounded?"HERIDO · velocidad reducida":"SIN HERIDAS";health.color=state.Wounded?Danger:Ivory;
        health.text=state.Wounded?"HERIDO":"";
        string Task(bool done,string title)=>(done?"<color=#7BB7A4>[x]</color> ":"<color=#A88A50>[ ]</color> ")+title;
        string Route(int route)=>Task(world.State.DoorOpened(route),GameMaps.ExitName(route))+
            (world.State.DoorOpened(route)?" · abierta":!world.State.BoardBroken(route)?" · tablas":!world.State.CodeAccepted(route)?" · código pendiente":" · llave final");
        objectiveTitle.text=survivor?"EL CAMINO DE SALIDA":"LA VIGILIA";
        progress.text=(survivor?Task(world.State.SafeOpened(0)&&world.State.SafeOpened(1),"Abrir las cajas fuertes")+"\n"+Task(world.State.Powered,"Restaurar la energía")
            :"Impide la huida.\nVigila las dos rutas.")+"\n"+Route(0)+"\n"+Route(1);
        score.text=$"{(OnlineRound.Instance!=null?"ONLINE":"SERIE LOCAL")} · RONDA {session.State.Round}";
        for(int i=0;i<2;i++){scoreNames[i].text=PlayerName(i+1);scoreValues[i].text=session.State.Wins(i+1).ToString();}
        if(dayGroup.gameObject.activeSelf)
        {
            dayArt.sprite=theme.days[Mathf.Clamp(state.PresentedDay-1,0,2)];
            float remaining=(float)state.DayCardRemaining(Time.timeAsDouble);
            dayGroup.alpha=state.ShowingDayCard(Time.timeAsDouble)?Mathf.Clamp01(Mathf.Min(((float)LocalCombatState.DayCardDuration-remaining)/.3f,remaining/.3f)):0;
            dayGroup.blocksRaycasts=true;
        }
        if(survivor)
        {
            for(int i=0;i<3;i++)
            {
                var item=world.State.Slot(i);itemIcons[i].gameObject.SetActive(item.HasValue);
                if(item.HasValue){itemIcons[i].sprite=item.Value==MansionPuzzleState.Item.Healing?world.HealingDefinition.icon:theme.items[(int)item.Value];itemIcons[i].color=item.Value==MansionPuzzleState.Item.CodeNote?new Color32(224,151,141,255):Color.white;}
                itemNames[i].text=item.HasValue?ShortName(item.Value):"VACÍO";
                bool selected=item.HasValue&&item==world.Selected;
                itemNames[i].color=selected?Danger:Ivory;slotFrames[i].color=selected?Danger:MutedGold;
            }
            itemDetails.text=world.State.Has(world.Selected)?ItemDetails(world.Selected,world.State.Code):"";
            if(world.Selected==MansionPuzzleState.Item.Healing && world.HealingMessage!="")itemDetails.text=world.HealingMessage;
            healingRoot.gameObject.SetActive(world.IsHealing);
            healingFill.fillAmount=world.HealingFraction;healingPercent.text=Mathf.RoundToInt(world.HealingFraction*100)+"%";
            var ability=world.player.GetComponent<SurvivorAbilities>();var a=ability.State;
            survivorIcon.sprite=theme.abilities[(int)a.Ability];
            var network=OnlineRound.Instance!=null?world.player.GetComponent<OnlineActor>():null;
            double remaining=network!=null?network.Cooldown:a.Remaining(Time.timeAsDouble);
            bool abilityAllowed=network!=null?network.Flag(6)&&!network.Flag(5)&&network.TrapObject==null:ability.Allowed;
            skill.text=$"Q · {a.Ability switch { SurvivorAbilityState.Kind.Parry=>"Parry",SurvivorAbilityState.Kind.Dodge=>"Evasión",_=>"Pistola" }}\n{(!abilityAllowed?"No disponible":a.Ability==SurvivorAbilityState.Kind.Pistol && !a.UnlimitedAmmo && a.Ammo==0?"Sin munición":remaining>0?$"{remaining:0.0} s":"Disponible")}"+(a.Ability==SurvivorAbilityState.Kind.Pistol?" · ∞":"");

            aimReticle.gameObject.SetActive(ability.Aiming);
            if(ability.Aiming)skill.text="Q · Guardar\n"+(remaining>0?$"{remaining:0.0} s":"Clic · Disparar")+" · ∞";
            cooldowns[0].fillAmount=a.Cooldown>0?(float)(remaining/a.Cooldown):0;
            var pickup=world.Nearest(true);var target=world.Nearest(false);
            var restraint=world.player.GetComponent<SurvivorRestraint>();
            context.text=restraint!=null && restraint.IsTrapped?""
                :pickup!=null?"E · Recoger "+pickup.label:target!=null?"Clic izquierdo · "+target.label
                :world.Notice;
            if(world.Selected==MansionPuzzleState.Item.Healing && world.State.Has(world.Selected) && pickup==null)context.text="";
            if(world.IsHealing){context.text="";itemDetails.text="";}
            if(ability.Aiming)context.text=remaining>0?"Pistola en recarga · Q para guardar":"Clic izquierdo · Disparar | Q · Guardar";
            if(world.combat.MonsterStatus!=null && world.combat.MonsterStatus.IsStunned)context.text+=$"\nMonstruo aturdido {world.combat.MonsterStatus.Remaining:0.0}s";
        }
        else
        {
            var actor=OnlineRound.Instance!=null?OnlineWorld.Instance.Monster.GetComponent<MonsterMotor>():session.RoundInstance.GetComponentInChildren<MonsterMotor>();var abilities=actor.GetComponent<MonsterAbilities>();var stun=actor.GetComponent<LocalMonsterStatus>();
            var network=OnlineRound.Instance!=null?actor.GetComponent<OnlineActor>():null;
            bool canAct=network!=null?network.Flag(6)&&network.StunRemaining<=0:actor.CanAct;
            UpdatePortalDestinations(abilities,canAct);
            monsterContext.text=abilities.PlacementFailureMessage;
            monsterSkill.text=$"Q · Portal\n{(!canAct?"No disponible":Available(abilities.PortalRemaining))}";
            trapSkill.text=$"F · Trampa\n{(!canAct?"No disponible":Available(abilities.TrapRemaining))}\n{abilities.ActiveTraps}/{abilities.TrapLimit} activas";
            float stunTime=network!=null?network.StunRemaining:stun.Remaining;
            if(stunTime>0)monsterSkill.text=$"Aturdido\n{stunTime:0.0} s";
            cooldowns[1].fillAmount=abilities.PortalFraction;cooldowns[2].fillAmount=abilities.TrapFraction;
        }
        if(session.State.Current==SeriesState.Phase.RoundResult && lastResultRound!=session.State.Round)
        { lastResultRound=session.State.Round;resultSeat=session.ObservedPlayer;modalKey=""; }
        string key=session.State.Current is SeriesState.Phase.RoundResult or SeriesState.Phase.FinalResult?"result-"+session.State.Current+"-"+resultSeat+"-"+session.State.Winner
            :!survivor?"":world.ReplacementTarget!=null?"replace-"+world.ReplacementTarget.GetEntityId():world.CodeTarget!=null?"code-"+world.CodeTarget.GetEntityId():"";
        if(key!=modalKey) { modalKey=key;BuildModal(world,key); }
        modal.gameObject.SetActive(key!="");
        if(onlineVotes!=null&&OnlineRound.Instance!=null)
        {
            int votes=OnlineRound.Instance.ContinueVotes;
            onlineVotes.text=$"Continuar · {PlayerName(1)}: {((votes&1)!=0?"listo":"pendiente")} · {PlayerName(2)}: {((votes&2)!=0?"listo":"pendiente")}";
        }
        if(!InGameMenu.BlocksGameplay && key.StartsWith("code") && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)world.CloseCode();
        if(!InGameMenu.BlocksGameplay && key.StartsWith("replace") && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)world.CancelReplacement();
    }
    public static string ItemDetails(MansionPuzzleState.Item item,string code) => item switch
    {
        MansionPuzzleState.Item.Key1=>GameMaps.Cemetery?"Llave 1\nAbre la caja del archivo del guardián.":"Llave 1\nAbre la caja de la biblioteca.",
        MansionPuzzleState.Item.Key2=>GameMaps.Cemetery?"Llave 2\nAbre la caja de la cripta oriental.":"Llave 2\nAbre la caja del estudio superior.",
        MansionPuzzleState.Item.Key3=>"Llave final\nDesbloquea cada salida tras resolver sus mecanismos.",
        MansionPuzzleState.Item.Hammer=>"Martillo\nRompe las tablas de las salidas.",
        MansionPuzzleState.Item.Healing=>"Curación\nMantén clic izquierdo durante 5 segundos.",
        MansionPuzzleState.Item.Fuse=>"Fusible\nInstálalo en el generador para dar energía a ambos teclados.",
        _=>"Nota con código\nCódigo: "+code+"\nÚsalo en cada teclado con energía."
    };
    public static string SeriesWinnerMessage(SeriesState state,Func<int,string> playerName)
        => state.Winner is 1 or 2?"GANADOR DE LA SERIE\n"+playerName(state.Winner):"";
    private string PlayerName(int seat)=>OnlineRound.Instance!=null?(seat==1?OnlineSessionController.Instance.Snapshot.nameA:OnlineSessionController.Instance.Snapshot.nameB):LocalStartFlow.Instance!=null?LocalStartFlow.Instance.PlayerName(seat):"Jugador "+seat;
    private void BuildModal(MansionPuzzleWorld world,string key)
    {
        onlineVotes=null;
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
            Art(modal,"Outcome artwork",theme.outcomes[OutcomeIndex(role,won)],new Vector2(0,105),new Vector2(760,170));
            string winner=SeriesWinnerMessage(session.State,PlayerName);
            if(winner!="")
            {
                var announcement=Text(modal,winner,27,new Vector2(0,0),new Vector2(760,76),true);announcement.name="Series winner";
                Text(modal,$"{PlayerName(seat)} · {(role==SeriesState.Role.Monster?"Monstruo":"Superviviente")}\nRonda {last.Round} · Marcador {session.State.Wins(1)} — {session.State.Wins(2)}",19,new Vector2(0,-88),new Vector2(760,80));
            }
            else Text(modal,$"{PlayerName(seat)} · {(role==SeriesState.Role.Monster?"Monstruo":"Superviviente")}\nRonda {last.Round} · ganó {PlayerName(last.Winner)}\nMarcador {session.State.Wins(1)} — {session.State.Wins(2)}",23,new Vector2(0,-50),new Vector2(760,110));
            Action(modal,session.State.Current==SeriesState.Phase.FinalResult?"NUEVA SERIE":"CONTINUAR",new Vector2(0,-165),()=>{confirm.interactable=false;if(OnlineRound.Instance!=null)OnlineRound.Instance.Request("continue");else if(LocalStartFlow.Instance!=null)LocalStartFlow.Instance.ContinueSeries(session);else if(session.State.Current==SeriesState.Phase.FinalResult)session.NewMatch();else session.Advance();modalKey="";},out confirm);
            if(OnlineRound.Instance==null)Action(modal,"Ver otro jugador",new Vector2(0,-225),()=>{resultSeat=3-seat;modalKey="";},new Vector2(245,45));
            if(OnlineRound.Instance!=null)onlineVotes=Text(modal,"",15,new Vector2(0,-235),new Vector2(780,40));
        }
        var first=modal.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.interactable);if(first!=null)first.Select();
    }
    public static string ShortName(MansionPuzzleState.Item item)=>item switch { MansionPuzzleState.Item.Key1=>"Llave 1",MansionPuzzleState.Item.Key2=>"Llave 2",MansionPuzzleState.Item.Key3=>"Llave 3",MansionPuzzleState.Item.Hammer=>"Martillo",MansionPuzzleState.Item.Fuse=>"Fusible",MansionPuzzleState.Item.Healing=>"Curación",_=>"Nota" };
    private static string Available(float time)=>time>0?$"{time:0.0}s":"Lista";
    private RectTransform Plaque(Transform parent,string name,Vector2 anchor,Vector2 position,Vector2 size)
    {
        var art=Art(parent,name,theme.smallPanel,Vector2.zero,size);art.preserveAspect=false;
        art.color=new Color(.82f,.79f,.86f,.96f);Edge(art.rectTransform,anchor,position);return art.rectTransform;
    }
    private void BuildPortalDestinations()
    {
        var root=Plaque(monsterRoot,"Portal destinations",new Vector2(1,0),new Vector2(-195,100),new Vector2(350,150));
        portalHint=Text(root,"DESTINO DEL PORTAL · 1–4",12,new Vector2(0,29),new Vector2(300,23),true);
        for(int i=0;i<4;i++)
        {
            var card=Art(root,"Portal zone "+i,null,new Vector2(-114+i*76,-22),new Vector2(70,62));zoneCards[i]=card;card.color=Iron;
            zoneMarks[i]=Art(card.transform,"Selection",null,new Vector2(0,-30),new Vector2(70,2));
            var rect=Node(card.transform,"Zone silhouette",new Vector2(0,7),new Vector2(27,27));
            zoneGlyphs[i]=rect.gameObject.AddComponent<PortalZoneGlyph>();zoneGlyphs[i].zone=(MonsterDestination.Zone)i;zoneGlyphs[i].raycastTarget=false;
            zoneNames[i]=Text(card.transform,(i+1)+" · "+PortalZoneName(i),11,new Vector2(0,-16),new Vector2(70,22));
        }
    }
    private void UpdatePortalDestinations(MonsterAbilities abilities,bool canAct)
    {
        displayingPortalCast=abilities.IsPortalCasting;displayedZone=displayingPortalCast?abilities.PendingPortalZone:abilities.SelectedZone;
        for(int i=0;i<4;i++)
        {
            bool selected=i==displayedZone;
            zoneCards[i].color=selected?new Color32(39,64,61,250):Iron;
            zoneMarks[i].color=selected?Spectral:Wine;zoneGlyphs[i].color=selected?Spectral:Ivory;zoneNames[i].color=selected?Color.white:Ivory;
        }
        portalHint.text=displayingPortalCast?"ABRIENDO · "+PortalZoneName(displayedZone).ToUpperInvariant():"DESTINO · "+PortalZoneName(displayedZone).ToUpperInvariant()+" · 1–4";
        portalHint.color=canAct?Spectral:Ivory;
    }
    private Image AbilityDial(Transform parent,string name,Vector2 position,Sprite icon,int index,out TMP_Text label)
    {
        if(circleSprite==null)
        {
            var texture=new Texture2D(128,128,TextureFormat.RGBA32,false);var pixels=new Color[128*128];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++)pixels[y*128+x]=new Color(1,1,1,Mathf.Clamp01(63.5f-Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f))));
            texture.SetPixels(pixels);texture.Apply();circleSprite=Sprite.Create(texture,new Rect(0,0,128,128),new Vector2(.5f,.5f));
        }
        var root=Node(parent,name,position,new Vector2(156,145));
        Edge(root,new Vector2(0,0),new Vector2(position.x+640,position.y+400));
        Art(root,"Ring",circleSprite,Vector2.zero,new Vector2(82,82)).color=index==1?Spectral:MutedGold;
        Art(root,"Iron",circleSprite,Vector2.zero,new Vector2(77,77)).color=Iron;
        var art=Art(root,"Skill icon",icon,Vector2.zero,new Vector2(58,58));
        var fill=Art(root,"Cooldown",circleSprite,Vector2.zero,new Vector2(76,76));fill.color=new Color(.05f,.02f,.02f,.8f);
        fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Radial360;fill.fillOrigin=2;fill.fillClockwise=true;cooldowns[index]=fill;
        label=Text(root,"",14,new Vector2(0,-74),new Vector2(174,64));return art;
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
    private static void Edge(RectTransform rect,Vector2 anchor,Vector2 position){rect.anchorMin=rect.anchorMax=anchor;rect.anchoredPosition=position;}
    private static void Stretch(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    private static RectTransform Node(Transform parent,string name,Vector2 pos,Vector2 size)
    {var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.gameObject.layer=5;rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=pos;rect.sizeDelta=size;return rect;}
}
