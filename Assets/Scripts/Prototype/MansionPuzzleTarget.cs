using UnityEngine;

public sealed class MansionPuzzleTarget : MonoBehaviour
{
    public enum Kind { Pickup, Safe, Generator, CodeLock, Boards, Door, Exit }
    public Kind kind;
    public MansionPuzzleState.Item item;
    public int index;
    public string label;
    public Transform interactionPoint;
    public Transform approach;
    public GameObject content;
    public GameObject[] blockers;
    public Vector3 Point => interactionPoint != null ? interactionPoint.position : transform.position;
}
