using UnityEngine;
/// <summary>Finite audibility radius, positional panning and lightweight wall attenuation, not target detection.</summary>
[RequireComponent(typeof(AudioSource),typeof(AudioLowPassFilter))]
public sealed class SpatialGameSound : MonoBehaviour
{
    public float BaseVolume=1;
    public float OcclusionFactor {get;private set;}=1;
    public float DistanceFactor {get;private set;}=1;
    private AudioSource source;private AudioLowPassFilter low;private double nextCheck;
    void Awake(){source=GetComponent<AudioSource>();low=GetComponent<AudioLowPassFilter>();source.dopplerLevel=0;source.spread=0;}
    void Update()
    {
        if(!source.isPlaying)return;
        if(source.spatialBlend<.5f){source.volume=BaseVolume;low.enabled=false;return;}
        Vector3 ear=GameAudio.ListenerPosition;float distance=Vector3.Distance(ear,transform.position);
        DistanceFactor=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(source.maxDistance*.8f,source.maxDistance,distance));
        if(DistanceFactor<=0){source.volume=0;return;}
        if(Time.unscaledTimeAsDouble>=nextCheck)
        {
            nextCheck=Time.unscaledTimeAsDouble+.12;
            bool blocked=false;foreach(var hit in Physics.RaycastAll(ear,(transform.position-ear).normalized,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!MansionWalkability.Actor(hit.collider)){blocked=true;break;}
            OcclusionFactor=blocked?.22f:1;
        }
        low.enabled=OcclusionFactor<.5f;low.cutoffFrequency=low.enabled?1800:22000;
        source.volume=BaseVolume*OcclusionFactor*DistanceFactor;
    }
}
