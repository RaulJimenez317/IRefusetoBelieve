using System;
using UnityEngine;

/// <summary>Level authoring data only. These sockets do not run puzzles or assign network roles.</summary>
public sealed class CemeteryStructure : MonoBehaviour
{
    [Serializable] public sealed class Area { public string name; public Bounds bounds; public Transform approach; }
    [Serializable] public sealed class Route { public string name; public bool crouchOnly; public Transform[] points; }
    public Bounds navigationBounds=new(new Vector3(0,2,0),new Vector3(84,22,82));
    public Transform survivorStart,monsterStart;
    public Area[] areas;
    public Route[] routes;
    public Transform[] mechanismReservations;
    public GameObject[] exitDoors;
    private void OnDrawGizmosSelected()
    {
        if(areas!=null)foreach(var a in areas){Gizmos.color=new Color(.65f,.52f,.29f,.55f);Gizmos.DrawWireCube(a.bounds.center,a.bounds.size);}
        if(routes!=null)foreach(var r in routes){Gizmos.color=r.crouchOnly?Color.cyan:Color.green;for(int i=1;i<r.points.Length;i++)if(r.points[i-1]!=null&&r.points[i]!=null)Gizmos.DrawLine(r.points[i-1].position+Vector3.up*.15f,r.points[i].position+Vector3.up*.15f);}
        Gizmos.color=Color.magenta;if(mechanismReservations!=null)foreach(var p in mechanismReservations)if(p!=null)Gizmos.DrawWireSphere(p.position,.35f);
    }
}
