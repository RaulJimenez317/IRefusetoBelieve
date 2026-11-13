using Fusion;
using UnityEngine;

/// <summary>Fusion 2.0.13 interpolates Host roots too. Only remote roots may be rendered:
/// writing an interpolated root into the authoritative Rigidbody rewinds its next physics step.</summary>
public sealed class OnlinePhysicsTransform : NetworkTRSP, IAfterAllTicks, INetworkTRSPTeleport
{
    private Rigidbody body;
    private Tick initial;
    public override void Spawned()
    {
        body=GetComponent<Rigidbody>();
        if(HasStateAuthority)
        {
            if(body!=null){body.position=transform.position;body.rotation=transform.rotation;}
            Capture();
        }
    }
    private void Capture()
    {State.Position=body!=null?body.position:transform.position;State.Rotation=body!=null?body.rotation:transform.rotation;}
    public void AfterAllTicks(bool resimulation,int tickCount){if(HasStateAuthority)Capture();}
    public override void Render()
    {
        if(!HasStateAuthority)NetworkTRSP.Render(this,transform,false,false,true,ref initial);
    }
    public void Teleport(Vector3? position=null,Quaternion? rotation=null)
    {
        if(!HasStateAuthority)return;
        if(body!=null){if(position.HasValue)body.position=position.Value;if(rotation.HasValue)body.rotation=rotation.Value;}
        NetworkTRSP.Teleport(this,transform,position,rotation);
    }
}
