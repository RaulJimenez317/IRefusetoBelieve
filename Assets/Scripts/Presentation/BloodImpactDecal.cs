using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Native projected texture used only by the isolated visual proposal.</summary>
public sealed class BloodImpactDecal : MonoBehaviour
{
    private DecalProjector projector;private double started;
    public const float Duration=7;
    public DecalProjector Projector=>projector;
    public static BloodImpactDecal Create(Transform parent,Material material,Vector3 point,Vector3 normal,Vector2 size,float depth,float twist)
    {
        var go=new GameObject("Preview projected blood");go.SetActive(false);go.transform.SetParent(parent,false);
        var up=Mathf.Abs(Vector3.Dot(normal,Vector3.up))>.95f?Vector3.forward:Vector3.up;
        go.transform.SetPositionAndRotation(point+normal*.015f,Quaternion.AngleAxis(twist,normal)*Quaternion.LookRotation(-normal,up));
        var decal=go.AddComponent<DecalProjector>();decal.material=material;decal.size=new Vector3(size.x,size.y,depth);decal.pivot=Vector3.zero;decal.scaleMode=DecalScaleMode.ScaleInvariant;
        decal.drawDistance=25;decal.startAngleFade=60;decal.endAngleFade=85;decal.fadeFactor=.95f;
        var effect=go.AddComponent<BloodImpactDecal>();effect.projector=decal;effect.started=Time.unscaledTimeAsDouble;go.SetActive(true);return effect;
    }
    private void Update(){float age=(float)(Time.unscaledTimeAsDouble-started);if(age>=Duration){Destroy(gameObject);return;}projector.fadeFactor=.95f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,Duration,age)));}
}
