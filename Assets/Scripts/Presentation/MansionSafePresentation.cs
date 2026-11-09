using System.Collections;
using UnityEngine;

/// <summary>Hinged presentation only. MansionPuzzleState remains the lock/reward authority.</summary>
[DisallowMultipleComponent]
public sealed class MansionSafePresentation : MonoBehaviour
{
    public Transform hinge;
    public Transform[] doorParts;
    public Collider rewardShelf;
    public GameObject reward;
    public float openAngle=110f;
    [Min(.1f)] public float duration=.7f;
    public float OpenFraction {get;private set;}
    public bool IsOpening {get;private set;}
    private bool requested;
    private Quaternion closed;
    private void Awake()
    {
        closed=hinge!=null?hinge.localRotation:Quaternion.identity;
        // Runtime instances can group the original prefab children without unpacking source assets.
        if(hinge!=null && doorParts!=null)foreach(var part in doorParts)if(part!=null)part.SetParent(hinge,true);
    }
    public void Open()
    {
        if(requested)return;
        requested=true;
        if(hinge==null){if(reward!=null)reward.SetActive(true);return;}
        StartCoroutine(Opening());
    }
    private IEnumerator Opening()
    {
        IsOpening=true;
        Quaternion opened=closed*Quaternion.AngleAxis(openAngle,Vector3.up);
        float elapsed=0;
        while(elapsed<duration)
        {
            elapsed+=Time.deltaTime;OpenFraction=Mathf.Clamp01(elapsed/duration);
            hinge.localRotation=Quaternion.Slerp(closed,opened,Mathf.SmoothStep(0,1,OpenFraction));
            yield return null;
        }
        OpenFraction=1;hinge.localRotation=opened;IsOpening=false;
        if(reward!=null)reward.SetActive(true);
    }
}
