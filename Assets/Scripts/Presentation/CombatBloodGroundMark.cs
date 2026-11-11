using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Temporary floor/wall stains. Supported visible patches, shared resources and bounded lifetime.</summary>
public sealed class CombatBloodGroundMark : MonoBehaviour
{
    public const int Limit=24;
    public const float Duration=7,FadeStart=4;
    private static readonly List<CombatBloodGroundMark> live=new();
    private static readonly int ColorId=Shader.PropertyToID("_BaseColor");
    private MaterialPropertyBlock properties;
    private MeshRenderer visual;private Mesh ownedMesh;private double started;
    public float Opacity {get;private set;}=.82f;
    public static int SpawnedCount {get;private set;}
    public static int ActiveCount {get{live.RemoveAll(x=>x==null);return live.Count;}}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics(){live.Clear();SpawnedCount=0;}
    private void Awake()=>properties=new MaterialPropertyBlock();

    public static bool TrySpawn(GameObject victim,Vector3 hint,float size)
    {
        if(victim==null||!victim.activeInHierarchy)return false;
        var capsule=victim.GetComponent<CapsuleCollider>();var body=victim.GetComponent<Rigidbody>();
        if(capsule==null)return false;
        float footY=victim.transform.TransformPoint(capsule.center-Vector3.up*capsule.height*.5f).y+(body!=null?body.position.y-victim.transform.position.y:0);
        bool Floor(Vector3 at,out RaycastHit floor)
        {
            floor=default;bool found=false;
            foreach(var hit in Physics.RaycastAll(new Vector3(at.x,footY+.4f,at.z),Vector3.down,.95f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!hit.transform.IsChildOf(victim.transform)&&hit.rigidbody==null&&hit.normal.y>.8f&&(!found||hit.distance<floor.distance)){floor=hit;found=true;}
            return found;
        }
        if(!Floor(hint,out var centre))return false;
        var rotation=Quaternion.FromToRotation(Vector3.up,centre.normal)*Quaternion.Euler(0,(SpawnedCount*137.5f)%360,0);
        // All edges must have support on the same plane, including seams between floor colliders.
        foreach(var offset in new[]{new Vector3(-.5f,0,-.5f),new Vector3(.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),Vector3.left*.5f,Vector3.right*.5f,Vector3.forward*.5f,Vector3.back*.5f})
            if(!Floor(centre.point+rotation*(offset*size),out var edge)||Vector3.Dot(edge.normal,centre.normal)<.98f||Mathf.Abs(Vector3.Dot(edge.point-centre.point,centre.normal))>.025f)return false;
        foreach(var obstacle in Physics.OverlapBox(centre.point+centre.normal*.035f,new Vector3(size*.5f,.015f,size*.5f),rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!obstacle.transform.IsChildOf(victim.transform)&&obstacle.attachedRigidbody==null)return false;
        return Create(victim,centre.point,centre.normal,rotation,size);
    }
    public const float WallReach=3.5f;
    public struct WallPlacement {public Vector3 point,normal;public Quaternion rotation;public float size;public Vector3[] vertices;}
    static readonly Vector3[] wallSamples=MakeWallSamples();
    static Vector3[] MakeWallSamples(){var samples=new Vector3[25];for(int z=0;z<5;z++)for(int x=0;x<5;x++)samples[z*5+x]=new Vector3(x*.25f-.5f,0,z*.25f-.5f);return samples;}
    static bool FirstSolid(GameObject victim,Vector3 origin,Vector3 direction,float distance,out RaycastHit nearest)
    {
        nearest=default;bool found=false;
        foreach(var hit in Physics.RaycastAll(origin,direction,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!hit.transform.IsChildOf(victim.transform)&&(!found||hit.distance<nearest.distance)){nearest=hit;found=true;}
        return found;
    }
    public static bool TryFindWall(GameObject victim,Vector3 impact,Vector3 direction,float size,out WallPlacement placement,float angle=0)
    {
        placement=default;if(victim==null||!victim.activeInHierarchy||direction.sqrMagnitude<.001f||size<=0)return false;
        var forward=direction.normalized;
        // A bounded spray fan, never a full-circle search or an extra damage query.
        foreach(bool secondary in new[]{false,true})
        {
            var spray=forward;
            if(secondary){var horizontal=Vector3.ProjectOnPlane(forward,Vector3.up);if(horizontal.sqrMagnitude<.01f)continue;spray=(horizontal.normalized+Vector3.up*.25f).normalized;}
            foreach(var yaw in new[]{0f,-25f,25f,-45f,45f,-70f,70f,-85f,85f})
            {
                var ray=Quaternion.AngleAxis(yaw,Vector3.up)*spray;
                if(!FirstSolid(victim,impact,ray,WallReach,out var hit)||hit.rigidbody!=null||Mathf.Abs(hit.normal.y)>=.4f)continue;
                if(!BloodWallSurface.Resolve(hit,out var point,out var normal)||(point-impact).sqrMagnitude>WallReach*WallReach)continue;
                var rotation=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0,angle,0);
                foreach(var scale in new[]{1f,.75f,.55f,.4f,.28f,.2f})
                {
                    float fitted=size*scale;if(fitted<.24f)continue;bool supported=true;int sampleIndex=0;float relief=0;var vertices=new Vector3[wallSamples.Length];
                    foreach(var offset in wallSamples)
                    {
                        var sample=point+rotation*(offset*fitted);
                        if(!FirstSolid(victim,sample+normal*.35f,-normal,.7f,out var edge)||edge.rigidbody!=null
                            ||!BloodWallSurface.Resolve(edge,out var edgePoint,out var edgeNormal)||Vector3.Dot(edgeNormal,normal)<.8f
                            ||Mathf.Abs(Vector3.Dot(edgePoint-point,normal))>.12f){supported=false;break;}
                        float height=Vector3.Dot(edgePoint-point,normal);relief=Mathf.Max(relief,Mathf.Abs(height));vertices[sampleIndex++]=offset+Vector3.up*(height/fitted);
                    }
                    if(supported){placement=new WallPlacement{point=point,normal=normal,rotation=rotation,size=fitted,vertices=relief>.001f?vertices:null};return true;}
                }
            }
        }
        return false;
    }
    public static bool TryWall(GameObject victim,Vector3 impact,Vector3 direction,float size)
    {
        if(!TryFindWall(victim,impact,direction,size,out var placement,(SpawnedCount*137.5f)%360))return false;
        return Create(victim,placement.point,placement.normal,placement.rotation,placement.size,placement.vertices);
    }
    private static bool Create(GameObject victim,Vector3 point,Vector3 normal,Quaternion rotation,float size,Vector3[] surface=null)
    {
        var materials=Resources.LoadAll<Material>("VFX/BloodSurfaces");
        var material=materials.Length>0?materials[SpawnedCount%materials.Length]:Resources.Load<Material>("VFX/BloodGroundURP");
        var mesh=Resources.Load<Mesh>("VFX/BloodGroundQuad");if(material==null||mesh==null)return false;
        while(ActiveCount>=Limit){var old=live[0];live.RemoveAt(0);old.gameObject.SetActive(false);Destroy(old.gameObject);}
        var go=new GameObject("Temporary blood stain",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(victim.transform.parent,false);go.transform.SetPositionAndRotation(point+normal*.008f,rotation);go.transform.localScale=Vector3.one*size;
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        var mark=go.AddComponent<CombatBloodGroundMark>();mark.visual=go.GetComponent<MeshRenderer>();mark.visual.sharedMaterial=material;mark.visual.shadowCastingMode=ShadowCastingMode.Off;mark.visual.receiveShadows=false;mark.visual.lightProbeUsage=LightProbeUsage.Off;mark.visual.reflectionProbeUsage=ReflectionProbeUsage.Off;
        if(surface!=null)
        {
            var patch=new Mesh{name="Temporary supported wall blood"};var uv=new Vector2[25];var triangles=new int[96];int cursor=0;
            for(int z=0;z<5;z++)for(int x=0;x<5;x++){int i=z*5+x;uv[i]=new Vector2(x*.25f,z*.25f);if(x<4&&z<4){triangles[cursor++]=i;triangles[cursor++]=i+5;triangles[cursor++]=i+1;triangles[cursor++]=i+1;triangles[cursor++]=i+5;triangles[cursor++]=i+6;}}
            patch.vertices=surface;patch.uv=uv;patch.triangles=triangles;patch.RecalculateNormals();patch.RecalculateBounds();go.GetComponent<MeshFilter>().sharedMesh=patch;mark.ownedMesh=patch;
        }
        mark.started=Time.unscaledTimeAsDouble;live.Add(mark);SpawnedCount++;mark.Apply();return true;
    }
    private void Apply(){properties.SetColor(ColorId,new Color(.7f,.58f,.6f,Opacity));visual.SetPropertyBlock(properties);}
    private void Update(){float age=(float)(Time.unscaledTimeAsDouble-started);if(age>=Duration){Destroy(gameObject);return;}Opacity=.82f*(1-Mathf.InverseLerp(FadeStart,Duration,age));Apply();}
    private void OnDestroy(){live.Remove(this);if(ownedMesh!=null)Destroy(ownedMesh);}
}
