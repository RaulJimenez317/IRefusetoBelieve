using System.Collections.Generic;
using UnityEngine;

/// <summary>Local ability adapter. Scene anchors own destinations; physics owns arrival/placement validation.</summary>
[RequireComponent(typeof(MonsterMotor), typeof(CapsuleCollider))]
public sealed class MonsterAbilities : MonoBehaviour
{
    [SerializeField] private MonsterDestination[] destinations = new MonsterDestination[4];
    [SerializeField] private BearTrap trapPrefab;
    [SerializeField, Min(0)] private float portalCooldown = 22, trapCooldown = 18;
    [SerializeField, Min(0)] private float portalCastTime = 1, trapCastTime = 1.5f;
    [SerializeField, Min(1)] private int maxActiveTraps = 2;
    [SerializeField] private Renderer portalSignal;
    public event System.Action Teleported;
    public System.Func<Vector3,Quaternion,Transform,BearTrap> TrapFactory { get; set; }
    public bool RemotePortal, RemotePlacing;
    public float RemotePortalRemaining,RemoteTrapRemaining;
    public int RemoteZone,RemotePendingZone,RemoteTrapCount;
    public string RemoteNotice="";
    public float RemotePlacementFraction;
    public Vector3 RemotePlacementPosition;
    public Quaternion RemotePlacementRotation;
    public void BindDestinations(MonsterDestination[] anchors) => destinations=anchors;
    private readonly List<BearTrap> traps = new();
    private MonsterMotor motor;
    private MonsterInput input;
    private CapsuleCollider capsule;
    private Rigidbody body;
    private MonsterDestination pendingDestination;
    private Vector3 trapPosition;
    private Quaternion trapRotation;
    private double portalReady, trapReady, finishAt;
    public void BeginDayCooldown(float seconds)
    {
        pending=0;pendingDestination=null;finishAt=0;
        portalReady=trapReady=Time.timeAsDouble+Mathf.Max(0,seconds);
        Notice="";placementFailureUntil=0;placementFailureMessage="";
        if(portalSignal!=null)portalSignal.enabled=false;
    }
    private int pending; // 0 none, 1 portal, 2 placement
    private int selectedZone;
    public int SelectedZone {get=>!enabled?RemoteZone:selectedZone;private set=>selectedZone=value;}
    public string Notice { get; private set; } = "";
    private double placementFailureUntil;
    private string placementFailureMessage="";
    public string PlacementFailureMessage => !enabled?RemoteNotice:Time.timeAsDouble < placementFailureUntil ? placementFailureMessage : "";
    private bool TrapFailure(string message)
    { Notice=placementFailureMessage=message;placementFailureUntil=Time.timeAsDouble+3.5;return false; }
    public bool IsTrapPlacing=>pending==2 || RemotePlacing;
    public Vector3 TrapPlacementPosition=>!enabled?RemotePlacementPosition:trapPosition;
    public Quaternion TrapPlacementRotation=>!enabled?RemotePlacementRotation:trapRotation;
    public float TrapPlacementFraction=>!enabled?RemotePlacementFraction:pending==2?Mathf.Clamp01(1-(float)(finishAt-Time.timeAsDouble)/Mathf.Max(.01f,trapCastTime)):0;
    public bool IsPortalCasting => pending == 1 || RemotePortal;
    public int PendingPortalZone => !enabled?RemotePendingZone:pendingDestination != null ? (int)pendingDestination.zone : -1;
    public bool IsBusy => pending != 0;
    public bool Allowed => isActiveAndEnabled && motor.CanAct && !GetComponent<MonsterAttack>().Presenting;
    public float PortalRemaining => !enabled?RemotePortalRemaining:(float)System.Math.Max(0, portalReady - Time.timeAsDouble);
    public float TrapRemaining => !enabled?RemoteTrapRemaining:(float)System.Math.Max(0, trapReady - Time.timeAsDouble);
    public int ActiveTraps { get {if(!enabled)return RemoteTrapCount;traps.RemoveAll(t => t == null || !t.Active); return traps.Count; } }
    public int TrapLimit => maxActiveTraps;
    public float PortalFraction => portalCooldown>0?PortalRemaining/portalCooldown:0;
    public float TrapFraction => trapCooldown>0?TrapRemaining/trapCooldown:0;
    private void Awake() { motor = GetComponent<MonsterMotor>(); input = GetComponent<MonsterInput>(); capsule = GetComponent<CapsuleCollider>(); body = GetComponent<Rigidbody>(); }
    private void Update()
    {
        if (input.RequestedZone >= 0) SelectedZone = input.RequestedZone;
        if (input.PortalPressed) TryPortal(SelectedZone);
        if (input.TrapPressed) TryPlaceTrap();
        if (pending != 0 && !motor.CanAct) { pending = 0; Notice = "Habilidad interrumpida"; }
        if (pending != 0 && Time.timeAsDouble >= finishAt) Complete();
        if (portalSignal != null) portalSignal.enabled = pending == 1 && !(GetComponent<CharacterEquipment>()?.HasPortalVisual ?? false);
    }
    public bool TryPortal(int zone)
    {
        if (!Allowed || IsBusy || PortalRemaining > 0 || zone < 0 || zone >= destinations.Length) return false;
        var destination = destinations[zone];
        if (destination == null || (int)destination.zone != zone || !destination.TryGetPosition(capsule, out _))
        { Notice = "Destino sin configurar o bloqueado"; return false; }
        pendingDestination = destination; pending = 1; finishAt = Time.timeAsDouble + portalCastTime;
        GameAudio.Play(GameSound.Portal,body.worldCenterOfMass);
        Notice = "Abriendo portal"; return true;
    }
    private bool TryTrapPosition(out Vector3 position, out string reason)
    {
        var visual = GetComponentInChildren<Animator>();
        var forward = visual != null ? visual.transform.forward : transform.forward;
        // Interpolated Transform can still show the previous zone immediately after teleportation.
        // Placement belongs to physics, so use the current Rigidbody position.
        Vector3 hint = body.position + capsule.center + Vector3.ProjectOnPlane(forward, Vector3.up).normalized * 1.4f - Vector3.up * capsule.height / 2;
        position = default;reason="No puedes colocar la trampa: necesitas suelo firme delante";
        if (!Physics.Raycast(hint + Vector3.up * 0.5f, Vector3.down, out var hit, 1, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            || hit.normal.y < 0.95f) return false;
        position = hit.point + Vector3.up * 0.03f;
        var chest=body.position+capsule.center;
        var direction=position+Vector3.up*.22f-chest;
        foreach(var obstruction in Physics.RaycastAll(chest,direction.normalized,direction.magnitude,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!obstruction.transform.IsChildOf(transform))
            { reason="No puedes colocar la trampa: hay un obstáculo delante";return false; }
        var orientation=Quaternion.Euler(0,visual!=null?visual.transform.eulerAngles.y:transform.eulerAngles.y,0);
        foreach (var collider in Physics.OverlapBox(position + Vector3.up * 0.22f, new Vector3(0.52f, 0.18f, 0.39f), orientation,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            if (!collider.transform.IsChildOf(transform)) { reason="No puedes colocar la trampa: hay un obstáculo delante";return false; }
        foreach (Vector3 offset in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            if (!Physics.Raycast(position + offset * 0.45f + Vector3.up * 0.1f, Vector3.down, 0.22f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        return true;
    }
    public bool TryPlaceTrap()
    {
        if (!Allowed || IsBusy || trapPrefab == null) return false;
        if (TrapRemaining > 0) return TrapFailure("La trampa todavía está en recarga");
        if (ActiveTraps >= maxActiveTraps) return TrapFailure("Ya alcanzaste el límite de trampas activas");
        if (!TryTrapPosition(out trapPosition,out var reason)) return TrapFailure(reason);
        placementFailureMessage="";
        var visual=GetComponentInChildren<Animator>();trapRotation=Quaternion.Euler(0,visual!=null?visual.transform.eulerAngles.y:transform.eulerAngles.y,0);
        pending = 2; finishAt = Time.timeAsDouble + trapCastTime; Notice = "Colocando trampa"; return true;
    }
    private void Complete()
    {
        int kind = pending; pending = 0;
        if (kind == 1)
        {
            if (pendingDestination == null || !pendingDestination.TryGetPosition(capsule, out var position)) { Notice = "Llegada bloqueada; portal cancelado"; return; }
            body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; body.position = position;
            Teleported?.Invoke();portalReady = Time.timeAsDouble + portalCooldown; Notice = "Portal completado";
        }
        else
        {
            if (ActiveTraps >= maxActiveTraps) { TrapFailure("Ya alcanzaste el límite de trampas activas");return; }
            if (!TryTrapPosition(out var position,out var reason)) { TrapFailure(reason);return; }
            if (Vector3.Distance(position, trapPosition) > .3f) { TrapFailure("Colocación cancelada: cambió la posición");return; }
            traps.Add(TrapFactory!=null?TrapFactory(position,trapRotation,transform.parent):Instantiate(trapPrefab, position, trapRotation, transform.parent));
            GameAudio.Play(GameSound.TrapPlace,position);
            trapReady = Time.timeAsDouble + trapCooldown; Notice = "Trampa activa";
        }
    }
    private void OnDisable() { pending = 0; if (portalSignal != null) portalSignal.enabled = false; }
    private void OnDestroy() { foreach (var trap in traps) if (trap != null) Destroy(trap.gameObject); }
}
