using UnityEngine;

/// <summary>Foot sole samples, not the survivor's wide body capsule.</summary>
public static class TrapFootContact
{
    public struct Feet { public Vector3 left,right,ground; public bool grounded; }
    public static Feet Read(GameObject actor)
    {
        var body=actor.GetComponent<Rigidbody>();var capsule=actor.GetComponent<CapsuleCollider>();
        var animator=actor.GetComponentInChildren<Animator>();
        Vector3 correction=body!=null?body.position-actor.transform.position:Vector3.zero;
        Vector3 fallback=actor.transform.TransformPoint(capsule.center-Vector3.up*capsule.height*.5f)+correction;
        Vector3 Sole(HumanBodyBones bone,HumanBodyBones toes)
        {
            if(animator==null || !animator.isHuman)return fallback;
            var foot=animator.GetBoneTransform(bone);if(foot==null)return fallback;
            var toe=animator.GetBoneTransform(toes);
            float bottom=bone==HumanBodyBones.LeftFoot?animator.leftFeetBottomHeight:animator.rightFeetBottomHeight;
            // Humanoid's calibrated foot bottom belongs to this Avatar, rather than a guessed ankle offset.
            Vector3 sole=(toe!=null?Vector3.Lerp(foot.position,toe.position,.55f):foot.position)
                -Vector3.up*(bottom*Mathf.Abs(animator.transform.lossyScale.y));
            return sole+correction;
        }
        bool grounded=Physics.Raycast(fallback+Vector3.up*.08f,Vector3.down,.18f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        return new Feet{left=Sole(HumanBodyBones.LeftFoot,HumanBodyBones.LeftToes),right=Sole(HumanBodyBones.RightFoot,HumanBodyBones.RightToes),ground=fallback,grounded=grounded};
    }
    public static bool Touches(Vector3 from,Vector3 to,Vector3 center,Vector2 halfSize,float corner,float soleRadius,float height)
    {
        // Closest point of the short sole sweep in XZ; long discontinuities are teleports, not steps.
        if((to-from).sqrMagnitude>1)from=to;
        // Clip the segment to the contact-height slab before testing XZ, including landing steps.
        float lo=0,hi=1,dy=to.y-from.y;
        if(Mathf.Abs(dy)<.000001f){if(from.y-center.y<-.10f||from.y-center.y>height)return false;}
        else{float a=(center.y-.10f-from.y)/dy,b=(center.y+height-from.y)/dy;lo=Mathf.Max(0,Mathf.Min(a,b));hi=Mathf.Min(1,Mathf.Max(a,b));if(lo>hi)return false;}
        float Distance(float t)
        {
            Vector3 p=Vector3.Lerp(from,to,t)-center;
            Vector2 q=new Vector2(Mathf.Abs(p.x),Mathf.Abs(p.z))-(halfSize-Vector2.one*corner);
            return new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-corner;
        }
        if(Distance(lo)<=soleRadius||Distance(hi)<=soleRadius)return true;
        // The rounded rectangle is convex. Minimize distance along the whole valid segment,
        // rather than sampling the point closest to the rectangle's centre.
        for(int i=0;i<18;i++){float a=Mathf.Lerp(lo,hi,1f/3),b=Mathf.Lerp(lo,hi,2f/3);if(Distance(a)<Distance(b))hi=b;else lo=a;}
        return Distance((lo+hi)*.5f)<=soleRadius;
    }
}
