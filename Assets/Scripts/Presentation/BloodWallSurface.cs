using System.Collections.Generic;
using UnityEngine;
/// <summary>Read-only visible-mesh probes for cosmetic wall marks. No colliders or mesh edits.</summary>
public static class BloodWallSurface
{
    sealed class Geometry {public Vector3[] vertices;public int[] triangles;}
    static readonly Dictionary<Mesh,Geometry> meshes=new();
    static readonly Dictionary<Collider,MeshFilter[]> owners=new();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){meshes.Clear();owners.Clear();}
    static MeshFilter[] Receivers(Collider collider,Vector3 point)
    {
        if(owners.TryGetValue(collider,out var cached))return cached;
        var list=new List<MeshFilter>();var parent=collider.transform;
        for(int level=0;parent!=null&&level<3;level++,parent=parent.parent)
        {
            var candidates=parent.GetComponentsInChildren<MeshFilter>();
            if(candidates.Length>32)break;
            foreach(var filter in candidates){var renderer=filter.GetComponent<MeshRenderer>();if(renderer!=null&&renderer.enabled&&filter.GetComponent<CombatBloodGroundMark>()==null&&filter.GetComponentInParent<Rigidbody>()==null)list.Add(filter);}
            if(list.Count>0)break;
        }
        // A repaired mirrored collider can live separately from its original visual.
        if(list.Count==0)foreach(var filter in collider.transform.root.GetComponentsInChildren<MeshFilter>())
        {var renderer=filter.GetComponent<MeshRenderer>();if(renderer!=null&&renderer.enabled&&renderer.bounds.SqrDistance(point)<.12f&&filter.GetComponent<CombatBloodGroundMark>()==null&&filter.GetComponentInParent<Rigidbody>()==null)list.Add(filter);}
        if(owners.Count>=256)owners.Clear();var result=list.ToArray();owners[collider]=result;return result;
    }
    public static bool Resolve(RaycastHit proxy,out Vector3 point,out Vector3 normal)
    {
        point=proxy.point;normal=proxy.normal;if(proxy.collider==null)return false;bool found=false;float nearest=.7f;
        var origin=proxy.point+proxy.normal*.35f;var direction=-proxy.normal;
        foreach(var filter in Receivers(proxy.collider,proxy.point))
        {
            if(filter==null||!filter.gameObject.activeInHierarchy)continue;var renderer=filter.GetComponent<MeshRenderer>();if(renderer==null||!renderer.enabled)continue;
            var mesh=filter.sharedMesh;if(mesh==null||!mesh.isReadable)continue;
            if(!meshes.TryGetValue(mesh,out var geometry)){geometry=new Geometry{vertices=mesh.vertices,triangles=mesh.triangles};meshes[mesh]=geometry;}
            var matrix=filter.transform.worldToLocalMatrix;var rayOrigin=matrix.MultiplyPoint3x4(origin);var rayDirection=matrix.MultiplyVector(direction);
            if(!mesh.bounds.IntersectRay(new Ray(rayOrigin,rayDirection)))continue;
            var normalMatrix=matrix.transpose;var vertices=geometry.vertices;var indices=geometry.triangles;
            for(int i=0;i<indices.Length;i+=3)
            {
                var a=vertices[indices[i]];var e1=vertices[indices[i+1]]-a;var e2=vertices[indices[i+2]]-a;var h=Vector3.Cross(rayDirection,e2);float determinant=Vector3.Dot(e1,h);if(Mathf.Abs(determinant)<1e-8f)continue;
                float inv=1/determinant;var s=rayOrigin-a;float u=Vector3.Dot(s,h)*inv;if(u<0||u>1)continue;
                var q=Vector3.Cross(s,e1);float v=Vector3.Dot(rayDirection,q)*inv;if(v<0||u+v>1)continue;
                float distance=Vector3.Dot(e2,q)*inv;if(distance<0||distance>=nearest)continue;
                var faceNormal=normalMatrix.MultiplyVector(Vector3.Cross(e1,e2)).normalized;float alignment=Vector3.Dot(faceNormal,proxy.normal);if(Mathf.Abs(alignment)<.8f)continue;if(alignment<0)faceNormal=-faceNormal;
                nearest=distance;point=origin+direction*distance;normal=faceNormal;found=true;
            }
        }
        return found;
    }
}
