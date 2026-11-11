using UnityEngine;
using UnityEngine.Rendering;
/// <summary>One reusable cosmetic streak follows the already-resolved shot; never applies damage.</summary>
[RequireComponent(typeof(SurvivorAbilities))]
public sealed class PistolShotVisual : MonoBehaviour
{
    SurvivorAbilities ability;LineRenderer tracer,flash;Material material;
    Vector3 from,to;float started,duration;bool playing;
    public int Bursts {get;private set;}
    public bool Visible=>playing;
    public Vector3 LastStart=>from;
    public Vector3 LastEnd=>to;
    void Awake(){ability=GetComponent<SurvivorAbilities>();}
    void OnEnable(){ability.Shot+=OnShot;}
    LineRenderer MakeLine(string title,float width)
    {
        var child=new GameObject(title);child.transform.SetParent(transform,false);var line=child.AddComponent<LineRenderer>();
        line.sharedMaterial=material;line.positionCount=2;line.useWorldSpace=true;line.startWidth=width;line.endWidth=width*.15f;
        line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.enabled=false;return line;
    }
    void OnShot()
    {
        var muzzle=GetComponent<CharacterEquipment>()?.Muzzle;if(muzzle==null)return;
        var chest=transform.position+Vector3.up*.3f;var barrel=muzzle.position-chest;
        foreach(var hit in Physics.RaycastAll(chest,barrel.normalized,barrel.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!hit.collider.transform.IsChildOf(transform))return; // A protruding barrel must not paint through a wall.
        if(material==null)
        {
            var shader=Shader.Find("Universal Render Pipeline/Unlit");if(shader==null)return;
            material=new Material(shader){name="Transient pistol brass light"};material.SetColor("_BaseColor",new Color(1,.82f,.5f));
            tracer=MakeLine("Brief bullet streak",.018f);flash=MakeLine("Brief muzzle glint",.085f);
        }
        from=muzzle.position;to=ability.LastShotEnd;float distance=Vector3.Distance(from,to);if(distance<.02f)return;
        started=Time.time;duration=Mathf.Clamp(distance/150f,.035f,.18f);playing=true;Bursts++;
        flash.SetPosition(0,from);flash.SetPosition(1,from+(to-from).normalized*Mathf.Min(.11f,distance));flash.enabled=true;Draw();
    }
    void Draw()
    {
        float elapsed=Time.time-started,t=Mathf.Clamp01(elapsed/duration);var direction=(to-from).normalized;
        var head=Vector3.Lerp(from,to,t);var tail=head-direction*Mathf.Min(.35f,Vector3.Distance(from,head));
        tracer.SetPosition(0,tail);tracer.SetPosition(1,head);tracer.enabled=true;flash.enabled=elapsed<.04f;
        if(t>=1)Hide();
    }
    void Update(){if(playing)Draw();}
    void Hide(){playing=false;if(tracer!=null)tracer.enabled=false;if(flash!=null)flash.enabled=false;}
    void OnDisable(){if(ability!=null)ability.Shot-=OnShot;Hide();}
    void OnDestroy(){if(material!=null)Destroy(material);}
}
