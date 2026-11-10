using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>Isolated proposal. Original combat validates contact; only its presentation is intercepted.</summary>
[DefaultExecutionOrder(-500)]
public sealed class BloodImpactDemo : MonoBehaviour
{
    public UniversalRenderPipelineAsset demoPipeline;
    public GameObject survivorTemplate;
    public MonsterAttack monster;
    public Material[] variants;
    public Material secondaryMaterial;
    public Transform effects;
    public TMP_Text caption;
    public Button impactButton,missButton;
    public Button[] variantButtons;
    private RenderPipelineAsset previousPipeline;
    private Func<GameObject,Vector3,Vector3,CombatBloodEffect.Kind,bool> previous,handler;
    private GameObject target;private LocalCombat combat;
    private bool pending,miss;private double attemptAt,lastRequest=-10;
    public int SelectedVariant {get;private set;}=2;
    public int ConfirmedImpacts {get;private set;}
    public int LastVariant {get;private set;}=-1;
    public LocalCombat Combat=>combat;
    public bool Busy=>pending||monster!=null&&monster.Presenting||Time.unscaledTimeAsDouble-lastRequest<1.8;
    private void OnEnable()
    {
        previousPipeline=QualitySettings.renderPipeline;QualitySettings.renderPipeline=demoPipeline;
        previous=CombatBloodEffect.PresentationOverride;handler=Present;CombatBloodEffect.PresentationOverride=handler;
    }
    private void Start()
    {
        NewTarget();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;SetCaption("ESPACIO · impacto    F · fallo    1–3 · variantes");
        if(impactButton!=null)impactButton.onClick.AddListener(ImpactButton);if(missButton!=null)missButton.onClick.AddListener(MissButton);
        if(variantButtons!=null)for(int i=0;i<variantButtons.Length;i++){int index=i;if(variantButtons[i]!=null)variantButtons[i].onClick.AddListener(()=>SelectVariant(index));}
    }
    public void SelectVariant(int index){if(index>=0&&index<variants.Length){SelectedVariant=index;SetCaption("Variante "+(index+1)+" · lista para probar");}}
    public bool RequestImpact(bool shouldMiss=false)
    {
        if(Busy)return false;
        foreach(Transform child in effects){child.gameObject.SetActive(false);Destroy(child.gameObject);}
        NewTarget();miss=shouldMiss;var body=monster.GetComponent<Rigidbody>();body.position=new Vector3(0,body.position.y,miss?-4:-1.2f);body.linearVelocity=Vector3.zero;
        pending=true;attemptAt=Time.timeAsDouble+.18;lastRequest=Time.unscaledTimeAsDouble;SetCaption(miss?"Comprobando fallo · no debe aparecer sangre":"Preparando impacto validado");return true;
    }
    public void ImpactButton()=>RequestImpact();
    public void MissButton()=>RequestImpact(true);
    private void NewTarget()
    {
        if(target!=null){target.SetActive(false);Destroy(target);}
        target=Instantiate(survivorTemplate,survivorTemplate.transform.parent,false);target.name="Duelista · demo";target.transform.position=new Vector3(0,1.06f,0);target.SetActive(true);
        combat=target.GetComponent<LocalCombat>();monster.Combat=combat;Physics.SyncTransforms();
    }
    private void Update()
    {
        var keys=Keyboard.current;
        if(keys!=null){if(keys.digit1Key.wasPressedThisFrame)SelectVariant(0);if(keys.digit2Key.wasPressedThisFrame)SelectVariant(1);if(keys.digit3Key.wasPressedThisFrame)SelectVariant(2);if(keys.spaceKey.wasPressedThisFrame)RequestImpact();if(keys.fKey.wasPressedThisFrame)RequestImpact(true);}
        if(pending&&Time.timeAsDouble>=attemptAt&&monster.TryAttack()){pending=false;SetCaption(miss?"Fallo solicitado · sin salpicadura":"Animación de golpe · esperando contacto real");}
    }
    private bool Present(GameObject victim,Vector3 impact,Vector3 outward,CombatBloodEffect.Kind kind)
    {
        if(victim!=target)return previous?.Invoke(victim,impact,outward,kind)??false;
        if(kind!=CombatBloodEffect.Kind.SurvivorHit)return true;
        ConfirmedImpacts++;LastVariant=SelectedVariant;var material=variants[SelectedVariant];float twist=(ConfirmedImpacts*37)%43-21;float scale=.95f+(ConfirmedImpacts%3)*.08f;
        // Rays use the actual impact/body positions. No saved mansion coordinates are introduced.
        Vector3 floorOrigin=target.GetComponent<Rigidbody>().position+Vector3.up*.2f;
        if(Physics.Raycast(floorOrigin,Vector3.down,out var floor,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            BloodImpactDecal.Create(effects,material,floor.point+Vector3.right*.18f,floor.normal,new Vector2(1.3f*scale,1.1f*scale),.22f,twist);
        Vector3 spray=Vector3.ProjectOnPlane(-outward,Vector3.up).normalized;
        RaycastHit? wall=null;
        foreach(var hit in Physics.RaycastAll(impact+Vector3.up*.1f,spray,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!hit.transform.IsChildOf(target.transform)&&!hit.transform.IsChildOf(monster.transform)&&hit.normal.y<.6f&&(!wall.HasValue||hit.distance<wall.Value.distance))wall=hit;
        if(wall.HasValue)BloodImpactDecal.Create(effects,material,wall.Value.point,wall.Value.normal,new Vector2(1.25f*scale,1.05f*scale),.18f,twist*.6f);
        EmitSecondary(impact,outward);SetCaption("Impacto confirmado · variante "+(SelectedVariant+1)+" · 4 gotas secundarias · desvanecimiento 7 s");return true;
    }
    private void EmitSecondary(Vector3 position,Vector3 outward)
    {
        var go=new GameObject("Four tiny secondary drops");go.transform.SetParent(effects,false);var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.playOnAwake=false;main.loop=false;main.duration=.1f;main.startLifetime=.5f;main.gravityModifier=1;main.maxParticles=4;main.simulationSpace=ParticleSystemSimulationSpace.World;main.useUnscaledTime=true;main.stopAction=ParticleSystemStopAction.Destroy;
        var emission=ps.emission;emission.enabled=false;var shape=ps.shape;shape.enabled=false;
        var color=ps.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});color.color=gradient;
        var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=secondaryMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        ps.Play();for(int i=0;i<4;i++)ps.Emit(new ParticleSystem.EmitParams{position=position,velocity=outward*.6f+new Vector3((i-1.5f)*.14f,.3f+i*.1f,0),startLifetime=.4f+i*.04f,startSize=.009f+i*.002f,startColor=new Color(.35f,.015f,.04f,.9f)},1);
    }
    private void SetCaption(string value){if(caption!=null)caption.text=value;}
    private void OnDisable()
    {
        if(CombatBloodEffect.PresentationOverride==handler)CombatBloodEffect.PresentationOverride=previous;
        if(QualitySettings.renderPipeline==demoPipeline)QualitySettings.renderPipeline=previousPipeline;
    }
}
