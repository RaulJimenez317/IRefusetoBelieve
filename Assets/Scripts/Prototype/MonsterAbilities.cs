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
    private readonly List<BearTrap> traps = new();
    private MonsterMotor motor;
    private MonsterInput input;
    private CapsuleCollider capsule;
    private Rigidbody body;
    private MonsterDestination pendingDestination;
    private Vector3 trapPosition;
    private Quaternion trapRotation;
    private double portalReady, trapReady, finishAt;
    private int pending; // 0 none, 1 portal, 2 placement
    public int SelectedZone { get; private set; }
    public string Notice { get; private set; } = "";
    public bool IsTrapPlacing=>pending==2;
    public Vector3 TrapPlacementPosition=>trapPosition;
    public Quaternion TrapPlacementRotation=>trapRotation;
    public float TrapPlacementFraction=>pending==2?Mathf.Clamp01(1-(float)(finishAt-Time.timeAsDouble)/Mathf.Max(.01f,trapCastTime)):0;
    public bool IsPortalCasting => pending == 1;
    public int PendingPortalZone => pendingDestination != null ? (int)pendingDestination.zone : -1;
    public bool IsBusy => pending != 0;
    public bool Allowed => isActiveAndEnabled && motor.CanAct && !GetComponent<MonsterAttack>().Presenting;
    public float PortalRemaining => (float)System.Math.Max(0, portalReady - Time.timeAsDouble);
    public float TrapRemaining => (float)System.Math.Max(0, trapReady - Time.timeAsDouble);
    public int ActiveTraps { get { traps.RemoveAll(t => t == null || !t.Active); return traps.Count; } }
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
        Notice = "Abriendo portal"; return true;
    }
    private bool TryTrapPosition(out Vector3 position)
    {
        var visual = GetComponentInChildren<Animator>();
        var forward = visual != null ? visual.transform.forward : transform.forward;
        // Interpolated Transform can still show the previous zone immediately after teleportation.
        // Placement belongs to physics, so use the current Rigidbody position.
        Vector3 hint = body.position + capsule.center + Vector3.ProjectOnPlane(forward, Vector3.up).normalized * 1.4f - Vector3.up * capsule.height / 2;
        position = default;
        if (!Physics.Raycast(hint + Vector3.up * 0.5f, Vector3.down, out var hit, 1, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            || hit.normal.y < 0.95f) return false;
        position = hit.point + Vector3.up * 0.03f;
        var orientation=Quaternion.Euler(0,visual!=null?visual.transform.eulerAngles.y:transform.eulerAngles.y,0);
        foreach (var collider in Physics.OverlapBox(position + Vector3.up * 0.22f, new Vector3(0.52f, 0.18f, 0.39f), orientation,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            if (!collider.transform.IsChildOf(transform)) return false;
        foreach (Vector3 offset in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            if (!Physics.Raycast(position + offset * 0.45f + Vector3.up * 0.1f, Vector3.down, 0.22f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        return true;
    }
    public bool TryPlaceTrap()
    {
        if (!Allowed || IsBusy || TrapRemaining > 0 || ActiveTraps >= maxActiveTraps || trapPrefab == null) return false;
        if (!TryTrapPosition(out trapPosition)) { Notice = "Superficie no válida"; return false; }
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
            portalReady = Time.timeAsDouble + portalCooldown; Notice = "Portal completado";
        }
        else
        {
            if (ActiveTraps >= maxActiveTraps || !TryTrapPosition(out var position) || Vector3.Distance(position, trapPosition) > 0.3f)
            { Notice = "Colocación bloqueada"; return; }
            traps.Add(Instantiate(trapPrefab, position, trapRotation, transform.parent));
            trapReady = Time.timeAsDouble + trapCooldown; Notice = "Trampa activa";
        }
    }
    private void OnDisable() { pending = 0; if (portalSignal != null) portalSignal.enabled = false; }
    private void OnDestroy() { foreach (var trap in traps) if (trap != null) Destroy(trap.gameObject); }
}
