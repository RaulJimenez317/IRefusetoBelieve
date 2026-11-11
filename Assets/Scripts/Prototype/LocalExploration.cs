using UnityEngine;

/// <summary>State for this local test route only; not a match or series result.</summary>
public sealed class LocalExploration : MonoBehaviour
{
    public enum Target { None, Key, Door, Exit }
    public enum Notice { None, KeyCollected, KeyRequired, DoorOpened, Completed }

    [SerializeField] private Transform player;
    [SerializeField] private GameObject key;
    [SerializeField] private GameObject door;
    [SerializeField] private GameObject exit;
    [SerializeField] private LocalCombat combat;
    [SerializeField, Min(0.1f)] private float interactionDistance = 1.25f;

    public bool HasKey { get; private set; }
    public bool DoorOpened { get; private set; }
    public bool Completed { get; private set; }
    public bool InteractionBlocked => combat != null && !combat.CanSurvivorAct;
    public Notice LastNotice { get; private set; }
    public float NoticeUntil { get; private set; }

    private void Awake()
    {
        if (player != null && key != null && door != null && exit != null) return;
        Debug.LogError("LocalExploration: faltan referencias del recorrido.", this);
        enabled = false;
    }

    public Target GetTarget()
    {
        if (!enabled || Completed || InteractionBlocked) return Target.None;
        Target nearest = Target.None;
        float distance = interactionDistance;
        if (!HasKey) Consider(key, Target.Key, ref nearest, ref distance);
        if (!DoorOpened) Consider(door, Target.Door, ref nearest, ref distance);
        if (DoorOpened) Consider(exit, Target.Exit, ref nearest, ref distance);
        return nearest;
    }

    private void Consider(GameObject candidate, Target kind, ref Target nearest, ref float distance)
    {
        Vector3 delta = candidate.transform.position - player.position;
        delta.y = 0f;
        float candidateDistance = delta.magnitude;
        if (candidateDistance > distance) return;

        // Solid walls must block interaction too. Pickup/exit colliders are triggers.
        Vector3 origin = player.position + Vector3.up * 0.2f;
        if (Physics.Linecast(origin, candidate.transform.position, out RaycastHit hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.collider.gameObject != candidate) return;

        nearest = kind;
        distance = candidateDistance;
    }

    public void TryInteract()
    {
        if (!enabled || Completed) return;
        switch (GetTarget())
        {
            case Target.Key:
                HasKey = true;
                key.SetActive(false);
                ShowNotice(Notice.KeyCollected);
                break;
            case Target.Door:
                if (!HasKey) { GameAudio.Play(GameSound.DoorLocked,door.transform.position);ShowNotice(Notice.KeyRequired); break; }
                GameAudio.Play(GameSound.Door,door.transform.position);
                DoorOpened = true;
                door.SetActive(false);
                ShowNotice(Notice.DoorOpened);
                break;
            case Target.Exit:
                Completed = true;
                ShowNotice(Notice.Completed);
                break;
        }
    }

    private void ShowNotice(Notice notice)
    {
        LastNotice = notice;
        NoticeUntil = Time.unscaledTime + 2.5f;
    }
}
