using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
/// <summary>Read-only receiver audit on a temporary Play Mode round. Never saves the mansion.</summary>
[InitializeOnLoad]
public static class MansionWallBloodChecks
{
    const string Pending="WallBloodAudit.Pending";
    static MansionWallBloodChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Audit;}};}
    [MenuItem("Tools/Combat Blood/6 Audit Mansion Wall Receivers")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save scene edits and exit Play first");
        EditorSceneManager.OpenScene("Assets/Scenes/MansionEscapeScene.unity");SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    [MenuItem("Tools/Combat Blood/7 Validate Improved Wall Receivers")]
    public static void RunAfter(){SessionState.SetBool(Pending+".After",true);Run();}
    static string PathOf(Transform t)=>t.parent!=null?PathOf(t.parent)+"/"+t.name:t.name;
    static string OldProbe(GameObject victim,Vector3 origin,Vector3 direction,float size,out RaycastHit centre)
    {
        var hits=Physics.RaycastAll(origin,direction,3.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(victim.transform)&&h.rigidbody==null&&Mathf.Abs(h.normal.y)<.4f).OrderBy(h=>h.distance).ToArray();centre=default;if(hits.Length==0)return "No vertical hit";
        centre=hits[0];var c=centre;var rotation=Quaternion.FromToRotation(Vector3.up,c.normal)*Quaternion.Euler(0,0,0);
        foreach(var offset in new[]{new Vector3(-.5f,0,-.5f),new Vector3(.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f)})
        {
            Vector3 point=c.point+rotation*(offset*size);
            if(!Physics.Raycast(point+c.normal*.08f,-c.normal,out var edge,.14f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return "Corner misses support";
            if(edge.rigidbody!=null)return "Corner reaches actor";
            if(Vector3.Dot(edge.normal,c.normal)<.99f)return "Corner normal differs: "+edge.collider.name;
            if(Mathf.Abs(Vector3.Dot(edge.point-c.point,c.normal))>.02f)return "Corner plane differs: "+edge.collider.name;
        }
        return "Valid";
    }
    static void Audit()
    {
        var log=new StringBuilder();bool after=SessionState.GetBool(Pending+".After",false);SessionState.SetBool(Pending+".After",false);int improved=0,regained=0,photo=0;
        try
        {
            var session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();if(!session.Advance()||!session.Advance()||!session.Advance())throw new InvalidOperationException(session.Notice);
            var victim=session.Puzzles.player.gameObject;Physics.SyncTransforms();int sampled=0,accepted=0;var categories=new System.Collections.Generic.Dictionary<string,int>();
            foreach(var box in session.RoundInstance.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled&&c.attachedRigidbody==null))
            {
                var scale=box.transform.lossyScale;var dimensions=Vector3.Scale(box.size,new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)));
                if(dimensions.y<1.5f||Mathf.Min(dimensions.x,dimensions.z)>.8f||Mathf.Max(dimensions.x,dimensions.z)<.8f||Mathf.Abs(box.transform.up.y)<.98f)continue;
                bool x=dimensions.x<dimensions.z;var normal=box.transform.TransformVector(x?Vector3.right:Vector3.forward).normalized;float thickness=x?dimensions.x:dimensions.z;
                foreach(int side in new[]{-1,1})
                {
                    Vector3 centre=box.transform.TransformPoint(box.center);centre.y=box.bounds.min.y+Mathf.Min(1.25f,dimensions.y*.5f);var origin=centre+normal*side*(thickness*.5f+1.1f);
                    string reason=OldProbe(victim,origin,-normal*side,1.2f,out var hit);string comparison="";
                    if(after)
                    {
                        bool success=CombatBloodGroundMark.TryFindWall(victim,origin,-normal*side,1.2f,out var placement);
                        if(success){improved++;if(reason!="Valid")regained++;}
                        comparison=" new="+success+" fittedSize="+placement.size.ToString("F3");
                        if(success&&reason!="Valid"&&photo==0&&PathOf(box.transform).Contains("Rooms - provisional layout"))
                        {CombatBloodGroundMark.TryWall(victim,origin,-normal*side,1.2f);Capture(origin,placement.point);photo++;}
                    }
                    sampled++;if(reason=="Valid")accepted++;string key=reason.Split(':')[0];categories[key]=categories.TryGetValue(key,out int n)?n+1:1;
                    var owner=hit.collider!=null?hit.collider.transform:null;Renderer[] renderers=Array.Empty<Renderer>();
                    for(int level=0;owner!=null&&level<3;level++,owner=owner.parent){renderers=owner.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&r is MeshRenderer).ToArray();if(renderers.Length>0)break;}
                    string visibility="";
                    if(renderers.Length>0&&renderers.Length<15){var renderer=renderers.OrderBy(r=>r.bounds.SqrDistance(hit.point)).First();var mesh=renderer.GetComponent<MeshFilter>()?.sharedMesh;
                        visibility=" renderer="+renderer.name+" readable="+(mesh!=null&&mesh.isReadable)+" renderFrontDelta="+(Vector3.Dot(renderer.bounds.center-hit.point,hit.normal)+Mathf.Abs(hit.normal.x)*renderer.bounds.extents.x+Mathf.Abs(hit.normal.y)*renderer.bounds.extents.y+Mathf.Abs(hit.normal.z)*renderer.bounds.extents.z).ToString("F4");}
                    log.AppendLine(PathOf(box.transform)+" side="+side+" impact="+origin.ToString("F3")+" target="+(hit.collider!=null?PathOf(hit.collider.transform):"none")+" result="+reason+visibility+comparison);
                }
            }
            log.Insert(0,"Read-only actual MansionEscapeScene receiver audit; no manual match.\nSamples="+sampled+" accepted="+accepted+" improved="+improved+" recovered="+regained+"\n"+string.Join("\n",categories.Select(p=>p.Key+"="+p.Value))+"\n");
            Directory.CreateDirectory("Logs/WallBlood");File.WriteAllText("Logs/WallBlood/"+(after?"After":"Before")+".txt",log.ToString());Debug.Log("Wall receiver audit completed: "+sampled+" samples");
        }
        catch(Exception e){Directory.CreateDirectory("Logs/WallBlood");File.WriteAllText("Logs/WallBlood/"+(after?"After":"Before")+".txt",log+"\nEXCEPTION "+e);Debug.LogException(e);}
        finally{EditorApplication.isPlaying=false;}
    }
    static void Capture(Vector3 position,Vector3 target)
    {
        Directory.CreateDirectory("Logs/WallBlood");var camera=Camera.main;camera.GetComponent<FollowCamera>().enabled=false;camera.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));camera.nearClipPlane=.03f;
        var texture=new RenderTexture(1280,720,24);var old=camera.targetTexture;var active=RenderTexture.active;
        try{camera.targetTexture=texture;camera.Render();RenderTexture.active=texture;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes("Logs/WallBlood/Mansion-wall.png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);}
        finally{camera.targetTexture=old;RenderTexture.active=active;texture.Release();UnityEngine.Object.DestroyImmediate(texture);}
    }

}
