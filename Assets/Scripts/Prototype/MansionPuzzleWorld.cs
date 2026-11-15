using System;
using System.Linq;
using UnityEngine;

/// <summary>Single local puzzle authority per round. Days do not recreate this component.</summary>
public sealed class MansionPuzzleWorld : MonoBehaviour
{
    public LocalCombat combat;
    public LocalPlayerMovement player;
    public MansionPuzzleTarget pickupTemplate;
    public GameObject[] itemVisuals;
    public MansionSpawnPoint[] points;
    public MansionPuzzleTarget[] mechanisms;
    [Min(1)] public int expectedRoomCount = 23;
    public Bounds navigationBounds = new(new Vector3(4.5f,2.5f,6),new Vector3(97,21,98));
    public MansionPuzzleState State { get; private set; }
    public string Layout { get; private set; } = "";
    public string Notice { get; private set; } = "";
    public bool Ready { get; private set; }
    public bool OnlineAuthority {get;private set;}
    public bool PresentationReplica {get;private set;}
    public Func<string,int,string,bool> OnlineCommand;
    private bool executingOnline;
    private bool Forward(string action,int value=0,string text="") => !executingOnline && OnlineCommand!=null && OnlineCommand(action,value,text);
    private float remoteHealing;
    private string remoteHealingMessage="";
    private void CancelAuthorityHealing(){bool was=executingOnline;executingOnline=true;try{CancelHealing();}finally{executingOnline=was;}}
    public MansionPuzzleTarget CodeTarget { get; private set; }
    public bool Allowed => Ready && combat != null && combat.CanSurvivorAct && !player.IsRestrained
        && !player.MovementLocked && !State.Escaped;
    public bool IsObservedSurvivor => player != null && (OnlineAuthority || PresentationReplica && OnlineSessionController.Instance?.Snapshot?.seat==OnlineSessionController.Instance?.Snapshot?.survivor || player.GetComponent<SurvivorInput>().enabled || ReplacementTarget!=null);
    public MansionPuzzleState.Item Selected { get; private set; }
    public const float HealingDuration = 5f;
    public HealingPickupDefinition HealingDefinition { get; private set; }
    public bool IsHealing { get; private set; }
    public float HealingFraction => PresentationReplica?remoteHealing:IsHealing ? Mathf.Clamp01((float)(Time.timeAsDouble-healingStarted)/HealingDuration) : 0;
    public string HealingMessage => PresentationReplica?remoteHealingMessage:Time.timeAsDouble < healingMessageUntil ? healingMessage : "";
    private double healingStarted, healingMessageUntil;
    private string healingMessage = "";
    private AudioSource healingAudio;
    private SurvivorInteractor interactor;
    private bool CanUseHealing => Allowed && IsObservedSurvivor && Selected == MansionPuzzleState.Item.Healing
        && State.Has(MansionPuzzleState.Item.Healing) && CodeTarget == null && ReplacementTarget == null
        && (OnlineAuthority || player.GetComponent<SurvivorInput>().enabled)
        && !(player.GetComponent<SurvivorAbilities>()?.Presenting ?? false);
    private bool MovingWhileHealing => player.GetComponent<SurvivorInput>().Move.sqrMagnitude > .001f
        || Vector3.ProjectOnPlane(player.GetComponent<Rigidbody>().linearVelocity,Vector3.up).sqrMagnitude > .0225f;
    public bool TryBeginHealing()
    {
        if(Forward("heal"))return true;
        if (IsHealing || !CanUseHealing) return false;
        if (!combat.State.NeedsHealing) { HealingNotice("No necesitas curarte"); return false; }
        if (MovingWhileHealing) { HealingNotice("Detente para curarte"); return false; }
        IsHealing = true; healingStarted = Time.timeAsDouble;
        HealingNotice("Mantén clic izquierdo para curarte");
        if (HealingDefinition.useSound != null)
        {
            if (healingAudio == null)
            {
                var sound=new GameObject("Healing spatial audio");sound.transform.SetParent(player.transform,false);
                healingAudio = sound.AddComponent<AudioSource>();
                healingAudio.playOnAwake = false; healingAudio.spatialBlend = 1;
                healingAudio.volume = .35f; healingAudio.minDistance = 1; healingAudio.maxDistance = 8;
                healingAudio.rolloffMode=AudioRolloffMode.Logarithmic;healingAudio.dopplerLevel=0;
                sound.AddComponent<SpatialGameSound>().BaseVolume=.35f;
            }
            healingAudio.clip = HealingDefinition.useSound; healingAudio.Play();
        }
        return true;
    }
    private void HealingNotice(string text)
    { Notice = healingMessage = text; healingMessageUntil = Time.timeAsDouble + 4; }
    public void CancelHealing()
    {
        if(Forward("cancel-heal"))return;
        if (!IsHealing) return;
        IsHealing = false; if (healingAudio != null) healingAudio.Stop();
        HealingNotice("Curación interrumpida");
    }
    private void UpdateHealing()
    {
        if (!IsHealing) return;
        if (!CanUseHealing || MovingWhileHealing || !player.GetComponent<SurvivorInput>().InteractHeld || !combat.State.NeedsHealing)
        { CancelHealing(); return; }
        if (Time.timeAsDouble-healingStarted < HealingDuration) return;
        // Both authorities are checked before the single inventory mutation; no parallel health counter.
        if (combat.State.TryHeal())
        {
            State.ConsumeHealing(); IsHealing = false;
            if (healingAudio != null) healingAudio.Stop();
            HealingNotice("Curación completada");
        }
        else CancelHealing();
    }
    private void OnDisable() => CancelAuthorityHealing();
    private Vector3 previousExitPosition;
    private bool trackingExit;
    private bool restoreInput;
    private bool replacementRestoreInput;
    public MansionPuzzleTarget ReplacementTarget { get; private set; }
    public MansionPuzzleTarget[] Pickups => (MansionPuzzleTarget[])pickups.Clone();
    public void SelectSlot(int index) { if(Forward("slot",index))return;var item = State?.Slot(index); if(item.HasValue) Selected=item.Value; }
    public void CancelReplacement()
    {
        if(Forward("cancel-replace"))return;
        ReplacementTarget=null;
        if(replacementRestoreInput && combat.CanSurvivorAct && isActiveAndEnabled)player.GetComponent<SurvivorInput>().enabled=true;
        replacementRestoreInput=false;
    }
    public bool ConfirmReplacement(int index)
    {
        if(Forward("replace",index))return true;
        var incoming=ReplacementTarget;
        var outgoing=State?.Slot(index);
        if(incoming==null || !outgoing.HasValue || !Allowed || !incoming.gameObject.activeInHierarchy || !Reach(incoming)) { CancelReplacement(); return false; }
        var dropped=pickups.FirstOrDefault(p=>p.item==outgoing.Value);
        if(dropped==null || !TryDropPose(dropped,out var position)) { Notice="No hay suelo seguro: intercambio cancelado"; CancelReplacement(); return false; }
        if(!State.Replace(index,incoming.item)) { CancelReplacement();return false; }
        // Reuse the unique original pickup, including safe rewards; no duplicate instances.
        dropped.transform.SetParent(transform,true);
        dropped.transform.SetPositionAndRotation(position,dropped.transform.rotation);
        dropped.gameObject.SetActive(true);
        incoming.gameObject.SetActive(false);
        foreach(var point in points)if(point.Occupant==incoming)point.Occupant=null;
        Selected=incoming.item;Notice="Objeto intercambiado";
        CancelReplacement();return true;
    }
    private bool TryDropPose(MansionPuzzleTarget item,out Vector3 position)
    {
        position=default;
        var origin=player.GetComponent<Rigidbody>().position;
        // Exact exchange XZ. Only height changes to meet the real floor; never move an item elsewhere.
        var capsule=player.GetComponent<CapsuleCollider>();
        float bottom=origin.y+capsule.center.y-capsule.height*.5f;
        var hits=Physics.RaycastAll(new Vector3(origin.x,bottom+.25f,origin.z),Vector3.down,.65f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>!MansionWalkability.Actor(h.collider) && h.normal.y>.95f).OrderByDescending(h=>h.point.y).ToArray();
        if(hits.Length==0)return false;
        Vector3 floor=hits[0].point;
        Bounds bounds=new(item.transform.position,Vector3.zero);bool found=false;
        foreach(var renderer in item.GetComponentsInChildren<Renderer>(true)) { if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds); }
        if(!found)return false;
        position=new Vector3(origin.x,floor.y+.015f+(item.transform.position.y-bounds.min.y),origin.z);
        foreach(var offset in new[]{new Vector3(bounds.extents.x,0,0),new Vector3(-bounds.extents.x,0,0),new Vector3(0,0,bounds.extents.z),new Vector3(0,0,-bounds.extents.z)})
            if(!Physics.Raycast(floor+offset+Vector3.up*.08f,Vector3.down,out var edge,.18f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || edge.normal.y<.95f || Mathf.Abs(edge.point.y-floor.y)>.03f)return false;
        Vector3 center=bounds.center+(position-item.transform.position);
        foreach(var c in Physics.OverlapBox(center,bounds.extents+Vector3.one*.01f,Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
            if(c!=hits[0].collider && !MansionWalkability.Actor(c) && !c.transform.IsChildOf(item.transform) && (ReplacementTarget==null || !c.transform.IsChildOf(ReplacementTarget.transform)))return false;
        foreach(var other in pickups)
            if(other!=item && other!=ReplacementTarget && other.gameObject.activeInHierarchy && Vector3.Distance(other.transform.position,position)<.5f)return false;
        return true;
    }
    private MansionPuzzleTarget[] pickups = Array.Empty<MansionPuzzleTarget>();
    private void Awake()
    {
        if(player==null)return;
        interactor = player.GetComponent<SurvivorInteractor>();
        if(interactor==null)return;
        if(combat!=null)combat.HitReceived += CancelHealing;
        interactor.PickupRequested += Pickup;
        interactor.InteractionRequested += Interact;
        interactor.SelectionRequested += Select;
    }
    private void OnDestroy()
    {
        if(combat!=null)combat.HitReceived -= CancelHealing;
        if(combat!=null)combat.HitReceived -= CancelAuthorityHealing;
        if (interactor == null) return;
        interactor.PickupRequested -= Pickup; interactor.InteractionRequested -= Interact; interactor.SelectionRequested -= Select;
    }
    public bool Initialize(string previousLayout, string previousCode = "", MansionWalkability connectivity = null)
    {
        if (Ready) return true;
        Physics.SyncTransforms();
        HealingDefinition = Resources.Load<HealingPickupDefinition>("HealingPickup");
        if(HealingDefinition == null || HealingDefinition.visual == null || HealingDefinition.icon == null)
            return Fail("Falta el recurso de curación de la ronda");
        if (player == null || player.GetComponent<SurvivorInteractor>() == null || combat == null || pickupTemplate == null || itemVisuals == null || itemVisuals.Length != 6 || itemVisuals.Any(v=>v==null)
            || mechanisms == null || mechanisms.Any(m=>m==null || m.approach==null)) return Fail("Configuración incompleta de objetos o mecanismos");
        foreach(var kind in new[] { MansionPuzzleTarget.Kind.Safe, MansionPuzzleTarget.Kind.Boards, MansionPuzzleTarget.Kind.CodeLock, MansionPuzzleTarget.Kind.Door, MansionPuzzleTarget.Kind.Exit })
            if(mechanisms.Count(m=>m.kind==kind)!=2 || !mechanisms.Any(m=>m.kind==kind && m.index==0) || !mechanisms.Any(m=>m.kind==kind && m.index==1))
                return Fail("Faltan mecanismos independientes: "+kind);
        if(mechanisms.Count(m=>m.kind==MansionPuzzleTarget.Kind.Generator)!=1
            || mechanisms.Where(m=>m.kind==MansionPuzzleTarget.Kind.Safe).Any(m=>m.content==null || m.content.GetComponent<MansionPuzzleTarget>()==null))
            return Fail("Falta generador o recompensa de caja fuerte");
        foreach(var safe in mechanisms.Where(m=>m.kind==MansionPuzzleTarget.Kind.Safe))
        {
            if(!Physics.Raycast(safe.content.transform.position+Vector3.up*.02f,Vector3.down,out var support,.15f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || !support.transform.IsChildOf(safe.transform) || support.normal.y<.9f)
                return Fail("La recompensa de caja fuerte necesita un soporte físico");
        }
        if (points == null || points.Length < 8 || points.Any(p => p == null || !p.IsValid()))
            return Fail("Puntos sin soporte o espacio válido: revisa los Gizmos rojos");
        if (points.GroupBy(p=>p.room).Count()<expectedRoomCount || points.GroupBy(p=>p.room).Any(g=>g.Count()<2)) return Fail("Cada habitación necesita dos puntos");
        var walk = connectivity ?? new MansionWalkability(player.GetComponent<Rigidbody>().position - Vector3.up, navigationBounds);
        var unreachable = points.Where(p => !walk.CanReach(p.approach.position))
            .Select(p => p.room + "/" + p.name + " " + p.approach.position.ToString("F3"))
            .Concat(mechanisms.Where(m => m.approach == null || !walk.CanReach(m.approach.position)).Select(m => m.label))
            .ToArray();
        if (unreachable.Length > 0)
        {
            return Fail("Acceso físico no comprobado: " + string.Join("; ", unreachable));
        }
        var loose = new[] { MansionPuzzleState.Item.Key1, MansionPuzzleState.Item.Hammer, MansionPuzzleState.Item.Fuse, MansionPuzzleState.Item.CodeNote, MansionPuzzleState.Item.Healing };
        var ids=points.Select(p=>p.room+"/"+p.name).ToArray();
        if(ids.Distinct().Count()!=ids.Length)return Fail("Los puntos necesitan identificadores únicos por habitación");
        var plan=MansionSpawnPlan.Create(points.Select(p=>HealingDefinition.Fits(p) ? p.EffectiveAllowedItems : p.EffectiveAllowedItems & ~(1 << (int)MansionPuzzleState.Item.Healing)).ToArray(),ids,loose,previousLayout,
            new System.Random(UnityEngine.Random.Range(0,int.MaxValue)));
        if(plan==null)return Fail("No existe una asignación válida para todos los objetos esenciales");
        var chosen=plan.Select(i=>points[i]).ToArray();
        Layout=string.Join("|",plan.Select(i=>ids[i]));
        string code=UnityEngine.Random.Range(0,10000).ToString("D4");
        if(code==previousCode)code=((int.Parse(code)+1)%10000).ToString("D4");
        State = new MansionPuzzleState(code);
        var list = mechanisms.Where(m=>m.kind==MansionPuzzleTarget.Kind.Safe).Select(m=>m.content.GetComponent<MansionPuzzleTarget>()).ToList();
        for(int i=0;i<loose.Length;i++)
        {
            var target=Instantiate(pickupTemplate,chosen[i].transform.position,chosen[i].transform.rotation,transform);
            target.name=Name(loose[i]); target.item=loose[i]; target.label=target.name;
            var visual=Instantiate(loose[i]==MansionPuzzleState.Item.Healing?HealingDefinition.visual:itemVisuals[(int)loose[i]],target.transform); visual.SetActive(true);
            target.gameObject.SetActive(true); chosen[i].Occupant=target; list.Add(target);
        }
        pickups=list.ToArray(); Ready=true; Notice="Explora: busca la llave 1, el martillo, el fusible y la nota"; return true;
    }
    private bool Fail(string reason) { Notice=reason; Debug.LogError("Mansion escape: "+reason,this); return false; }
    public static string Name(MansionPuzzleState.Item item) => item switch {
        MansionPuzzleState.Item.Key1=>"Llave 1 · caja fuerte 1", MansionPuzzleState.Item.Key2=>"Llave 2 · caja fuerte 2",
        MansionPuzzleState.Item.Key3=>"Llave 3 · salidas", MansionPuzzleState.Item.Hammer=>"Martillo", MansionPuzzleState.Item.Fuse=>"Fusible", MansionPuzzleState.Item.Healing=>"Curación", _=>"Nota con código" };
    public MansionPuzzleTarget Nearest(bool pickup)
    {
        if (!Allowed || !IsObservedSurvivor) return null;
        return (pickup ? pickups : mechanisms).Where(t=>t!=null && t.gameObject.activeInHierarchy && Relevant(t) && Reach(t))
            .OrderBy(t=>(t.Point-player.transform.position).sqrMagnitude).FirstOrDefault();
    }
    private bool Relevant(MansionPuzzleTarget t) => t.kind switch {
        MansionPuzzleTarget.Kind.Boards=>!State.BoardBroken(t.index),
        MansionPuzzleTarget.Kind.CodeLock=>!State.CodeAccepted(t.index),
        MansionPuzzleTarget.Kind.Door=>State.BoardBroken(t.index) && State.CodeAccepted(t.index) && !State.DoorOpened(t.index),
        MansionPuzzleTarget.Kind.Exit=>State.DoorOpened(t.index),
        MansionPuzzleTarget.Kind.Safe=>!State.SafeOpened(t.index), _=>true };
    public bool Reach(MansionPuzzleTarget target)
    {
        Vector3 chest=player.transform.position + Vector3.up*.25f;
        if ((target.Point-chest).sqrMagnitude > 2.2f*2.2f) return false;
        bool Visible(Vector3 origin,Vector3 point) => !Physics.RaycastAll(origin,(point-origin).normalized,Vector3.Distance(origin,point),
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(hit=>!MansionWalkability.Actor(hit.collider) && !hit.transform.IsChildOf(target.transform));
        if(target.kind!=MansionPuzzleTarget.Kind.Pickup)return Visible(chest,target.Point);
        // Both sight samples remain inside the real capsule, including while crouched.
        // Preserve the existing 2.2 m interaction radius; do not ignore furniture or walls.
        var capsule=player.GetComponent<CapsuleCollider>();
        Vector3 bodySight=player.transform.TransformPoint(capsule.center+Vector3.up*Mathf.Min(.25f,capsule.height*.5f-.15f));
        Vector3 eye=player.transform.TransformPoint(capsule.center+Vector3.up*(capsule.height*.5f-.15f));
        return Visible(bodySight,target.Point)||Visible(eye,target.Point);
    }
    private void Pickup() { var t=Nearest(true); if(t!=null) TryUse(t); }
    private void Interact()
    {
        if (Selected == MansionPuzzleState.Item.Healing && State.Has(Selected)) { TryBeginHealing(); return; }
        var t=Nearest(false); if(t!=null) TryUse(t);
    }
    private void Select(float direction)
    {
        if (!Allowed) return;
        var owned=Enumerable.Range(0,MansionPuzzleState.Capacity).Select(State.Slot).Where(s=>s.HasValue).Select(s=>s.Value).ToArray();
        if(owned.Length==0)return; int index=Array.IndexOf(owned,Selected);
        Selected=owned[(index+(direction>0?1:owned.Length-1)+owned.Length)%owned.Length];
    }
    public bool TryUse(MansionPuzzleTarget target)
    {
        if(target!=null && Forward("use",TargetId(target)))return true;
        if(IsHealing || !Allowed || !IsObservedSurvivor || CodeTarget!=null || ReplacementTarget!=null || target==null || !target.gameObject.activeInHierarchy || !Reach(target)
            || (!mechanisms.Contains(target) && !pickups.Contains(target))) return false;
        bool success=false;
        switch(target.kind)
        {
            case MansionPuzzleTarget.Kind.Pickup:
                if(State.Count==MansionPuzzleState.Capacity && !State.Has(target.item))
                {
                    ReplacementTarget=target;replacementRestoreInput=player.GetComponent<SurvivorInput>().enabled;
                    player.GetComponent<SurvivorInput>().enabled=false;
                    Notice="Elige el espacio que quieres reemplazar";return false;
                }
                success=State.Collect(target.item);
                if(success) { target.gameObject.SetActive(false);foreach(var point in points)if(point.Occupant==target)point.Occupant=null;
                    Selected=target.item; Notice="Recogido: "+Name(target.item); } break;
            case MansionPuzzleTarget.Kind.Safe:
                success=State.OpenSafe(target.index);
                if(success)
                {
                    GameAudio.Play(GameSound.SafeDoor,target.Point);
                    var presentation=target.GetComponent<MansionSafePresentation>();
                    if(presentation!=null)presentation.Open();
                    else {target.content.SetActive(true);foreach(var b in target.blockers)b.transform.localRotation*=Quaternion.Euler(0,-65,0);}
                }
                Notice=success?"Caja desbloqueada":State.SafeOpened(target.index)?"Caja ya abierta":"Necesitas la llave "+(target.index+1); break;
            case MansionPuzzleTarget.Kind.Generator:
                success=State.InsertFuse();
                if(success)
                {
                    var fuse=Instantiate(itemVisuals[(int)MansionPuzzleState.Item.Fuse],target.transform);
                    fuse.name="Installed industrial fuse";fuse.transform.position=target.Point;fuse.SetActive(true);
                }
                Notice=success?"Fusible instalado: electricidad activada":State.Powered?"Generador activo":"Necesitas el fusible"; break;
            case MansionPuzzleTarget.Kind.CodeLock:
                if(!State.Powered) { Notice="Sin electricidad: instala el fusible en el generador"; break; }
                OpenCode(target); success=true; break;
            case MansionPuzzleTarget.Kind.Boards:
                success=State.BreakBoards(target.index);
                if(success) { GameAudio.Play(GameSound.Boards,target.Point);StartCoroutine(BoardReaction(target.blockers)); foreach(var b in target.blockers) b.SetActive(false); }
                Notice=success?"Tablas retiradas con el martillo":"Necesitas el martillo"; break;
            case MansionPuzzleTarget.Kind.Door:
                success=State.OpenDoor(target.index);
                if(success) {GameAudio.Play(GameSound.SafeDoor,target.Point);GameAudio.Play(GameSound.Door,target.Point);foreach(var b in target.blockers)b.SetActive(false);}
                Notice=success?"Salida abierta: cruza la puerta para escapar":!State.BoardBroken(target.index)?"Retira las tablas con el martillo":"Faltan llaves, cajas fuertes, energía o código"; break;
            case MansionPuzzleTarget.Kind.Exit:
                success=State.Escape(target.index);
                if(success) CompleteEscape(); else Notice="Primero desbloquea esta salida"; break;
        }
        if(!success && target.kind is MansionPuzzleTarget.Kind.Door or MansionPuzzleTarget.Kind.Boards)GameAudio.Play(GameSound.DoorLocked,target.Point);
        return success;
    }
    private void CompleteEscape()
    {
        combat.State.FinishEscape();player.GetComponent<Rigidbody>().linearVelocity=Vector3.zero;
        Notice=GameMaps.Cemetery?"Has escapado del cementerio":"Has escapado de la mansión";
    }
    private void CheckExitCrossing()
    {
        if(player==null)return;
        Vector3 current=player.GetComponent<Rigidbody>().position;
        if(trackingExit && Allowed && (current-previousExitPosition).sqrMagnitude<2.25f)
        foreach(var exit in mechanisms.Where(m=>m.kind==MansionPuzzleTarget.Kind.Exit && State.DoorOpened(m.index)))
        {
            // Existing approach-to-exit axis defines outward travel; no arbitrary world direction.
            Vector3 outward=Vector3.ProjectOnPlane(exit.Point-exit.approach.position,Vector3.up).normalized;
            if(outward.sqrMagnitude<.9f)continue;
            Vector3 threshold=exit.Point-outward*.15f;
            float before=Vector3.Dot(previousExitPosition-threshold,outward),after=Vector3.Dot(current-threshold,outward);
            if(before>=0 || after<0 || Mathf.Abs(current.y-exit.Point.y)>.85f)continue;
            Vector3 crossing=Vector3.Lerp(previousExitPosition,current,-before/(after-before));
            if(Vector3.ProjectOnPlane(crossing-threshold,Vector3.up).sqrMagnitude>1.1f*1.1f)continue;
            if(Physics.RaycastAll(previousExitPosition,(current-previousExitPosition).normalized,Vector3.Distance(previousExitPosition,current),
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(h=>!MansionWalkability.Actor(h.collider)))continue;
            if(State.Escape(exit.index)){CompleteEscape();break;}
        }
        previousExitPosition=current;trackingExit=true;
    }
    private void OpenCode(MansionPuzzleTarget target)
    {
        CodeTarget=target; restoreInput=player.GetComponent<SurvivorInput>().enabled;
        player.GetComponent<SurvivorInput>().enabled=false;
    }
    private System.Collections.IEnumerator BoardReaction(GameObject[] boards)
    {
        // Presentation only: original blockers are disabled immediately; these splinters have no colliders.
        var pieces=new System.Collections.Generic.List<Transform>();
        foreach(var board in boards)
        {
            var renderer=board.GetComponent<Renderer>();if(renderer==null)continue;
            for(int i=0;i<3;i++)
            {
                var chip=GameObject.CreatePrimitive(PrimitiveType.Cube);chip.name="Temporary broken wood fragment";
                chip.transform.SetParent(transform,true);chip.transform.position=renderer.bounds.center+Vector3.right*(i-1)*.35f;
                chip.transform.localScale=new Vector3(.35f,.08f,.08f);chip.GetComponent<Renderer>().sharedMaterial=renderer.sharedMaterial;
                var collider=chip.GetComponent<Collider>();collider.enabled=false;Destroy(collider);pieces.Add(chip.transform);
            }
        }
        float end=Time.time+.35f;
        while(Time.time<end) { foreach(var piece in pieces) { piece.position+=Vector3.down*Time.deltaTime;piece.Rotate(90*Time.deltaTime,0,60*Time.deltaTime); }yield return null; }
        foreach(var piece in pieces)Destroy(piece.gameObject);
    }
    public bool SubmitCode(string digits)
    {
        if(Forward("code",0,digits))return true;
        if(CodeTarget==null || !Allowed || !Reach(CodeTarget)) { CloseCode(); return false; }
        bool result=State.SubmitCode(CodeTarget.index, digits); Notice=result?"Código aceptado en esta salida":"Código incorrecto";
        CodeTarget.GetComponent<MansionKeypadAudio>()?.Result(result);
        if(result)CloseCode(); return result;
    }
    public void CloseCode()
    {
        if(Forward("close-code"))return;
        CodeTarget=null;
        var session=GetComponentInParent<LocalSeriesSession>();
        // Session authority is outside the round root; never re-enable an opponent or a finished-round input.
        session=session!=null?session:FindAnyObjectByType<LocalSeriesSession>();
        bool owns=session==null || session.State.Current==SeriesState.Phase.Playing && session.State.RoleOf(session.ObservedPlayer)==SeriesState.Role.Survivor;
        if(restoreInput && owns && isActiveAndEnabled && combat.CanSurvivorAct) { player.GetComponent<SurvivorInput>().enabled=true;restoreInput=false; }
        if(!owns)restoreInput=false;
    }
    private void Update()
    {
        if(PresentationReplica)return;
        // Host-driven cancellation is not an input request from the Host's own role.
        // In particular, releasing a remote healing hold must interrupt immediately.
        bool was=executingOnline;if(OnlineAuthority)executingOnline=true;
        try
        {
            UpdateHealing();CheckExitCrossing();
            if(ReplacementTarget!=null && (!Allowed || !Reach(ReplacementTarget)))CancelReplacement();
            if(CodeTarget!=null && (!Allowed || !Reach(CodeTarget)))CloseCode();
            if(CodeTarget==null && restoreInput && combat.CanSurvivorAct)CloseCode();
        }
        finally {executingOnline=was;}
    }
    public int TargetId(MansionPuzzleTarget target) => target==null?-1:target.kind==MansionPuzzleTarget.Kind.Pickup?100+(int)target.item:Array.IndexOf(mechanisms,target);
    public MansionPuzzleTarget Target(int id) => id>=100?pickups.FirstOrDefault(p=>(int)p.item==id-100):id>=0&&id<mechanisms.Length?mechanisms[id]:null;
    public void BindOnline(LocalCombat authority,LocalPlayerMovement actor,bool replica)
    {
        if(combat!=null)combat.HitReceived-=CancelHealing;
        if(combat!=null)combat.HitReceived-=CancelAuthorityHealing;
        if(interactor!=null){interactor.PickupRequested-=Pickup;interactor.InteractionRequested-=Interact;interactor.SelectionRequested-=Select;}
        interactor=null;combat=authority;player=actor;OnlineAuthority=!replica;PresentationReplica=replica;
        if(!replica)combat.HitReceived+=CancelAuthorityHealing;
        enabled=true;
    }
    public bool ExecuteOnline(string action,int value,string text)
    {
        if(!OnlineAuthority)return false;
        // Match SurvivorInteractor: while aiming, LMB fires and inventory interaction
        // is unavailable. Validate on the Host, not only in the local device sampler.
        if(player.GetComponent<SurvivorAbilities>().Aiming && action!="close-code" && action!="cancel-replace" && action!="cancel-heal")return false;
        executingOnline=true;
        try
        {
            switch(action)
            {
                case "use":return TryUse(Target(value));
                case "pickup":Pickup();return true;
                case "interact":Interact();return true;
                case "slot":if(Allowed && value>=0 && value<3)SelectSlot(value);return true;
                case "cycle":if(Allowed)Select(value);return true;
                case "replace":return ConfirmReplacement(value);
                case "cancel-replace":CancelReplacement();return true;
                case "code":return text!=null&&text.Length==4&&SubmitCode(text);
                case "close-code":CloseCode();return true;
                case "heal":return TryBeginHealing();
                case "cancel-heal":CancelHealing();return true;
                default:return false;
            }
        }
        finally {executingOnline=false;}
    }
    public void PrepareReplica(string code)
    {
        if(Ready)return;
        HealingDefinition=Resources.Load<HealingPickupDefinition>("HealingPickup");State=new MansionPuzzleState(code);
        var list=mechanisms.Where(m=>m.kind==MansionPuzzleTarget.Kind.Safe).Select(m=>m.content.GetComponent<MansionPuzzleTarget>()).ToList();
        foreach(var item in new[]{MansionPuzzleState.Item.Key1,MansionPuzzleState.Item.Hammer,MansionPuzzleState.Item.Fuse,MansionPuzzleState.Item.CodeNote,MansionPuzzleState.Item.Healing})
        {
            var target=Instantiate(pickupTemplate,transform);target.name=Name(item);target.item=item;target.label=target.name;
            var visual=Instantiate(item==MansionPuzzleState.Item.Healing?HealingDefinition.visual:itemVisuals[(int)item],target.transform);visual.SetActive(true);
            target.gameObject.SetActive(false);list.Add(target);
        }
        pickups=list.ToArray();Ready=true;
    }
    public void ReadPresentation(int bits,int route,int s0,int s1,int s2,int selected,int codeTarget,int replacement,float healing,string notice,string healingNotice)
    {
        if(!PresentationReplica || !Ready)return;
        foreach(var target in mechanisms)
        {
            int i=target.index;
            if(target.kind==MansionPuzzleTarget.Kind.Safe && (bits&(1<<(3+i)))!=0 && !State.SafeOpened(i))
            {GameAudio.Play(GameSound.SafeDoor,target.Point);target.GetComponent<MansionSafePresentation>()?.Open();}
            if(target.kind==MansionPuzzleTarget.Kind.CodeLock && (bits&(1<<(7+i)))!=0 && !State.CodeAccepted(i))target.GetComponent<MansionKeypadAudio>()?.Result(true);
            if(target.kind==MansionPuzzleTarget.Kind.Boards && (bits&(1<<(5+i)))!=0 && !State.BoardBroken(i))
            {GameAudio.Play(GameSound.Boards,target.Point);StartCoroutine(BoardReaction(target.blockers));foreach(var b in target.blockers)b.SetActive(false);}
            if(target.kind==MansionPuzzleTarget.Kind.Door && (bits&(1<<(9+i)))!=0 && !State.DoorOpened(i))
            {GameAudio.Play(GameSound.Door,target.Point);foreach(var b in target.blockers)b.SetActive(false);}
            if(target.kind==MansionPuzzleTarget.Kind.Generator && (bits&1)!=0 && !State.Powered)
            {var fuse=Instantiate(itemVisuals[(int)MansionPuzzleState.Item.Fuse],target.transform);fuse.name="Installed industrial fuse";fuse.transform.position=target.Point;fuse.SetActive(true);}
        }
        if(healing>0&&!IsHealing)GameAudio.Play(GameSound.Healing,player.transform.position,player.transform);
        if(healing<=0&&IsHealing)GameAudio.Stop(GameSound.Healing,player.transform);
        State.ReadPresentation(bits,route,s0,s1,s2);Selected=(MansionPuzzleState.Item)selected;
        CodeTarget=Target(codeTarget);ReplacementTarget=Target(replacement);IsHealing=healing>0;remoteHealing=healing;Notice=notice;remoteHealingMessage=healingNotice;
    }
}
