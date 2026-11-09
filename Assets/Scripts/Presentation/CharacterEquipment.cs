using UnityEngine;

/// <summary>Binds imported props to the active rig, including runtime survivor profile swaps.</summary>
public sealed class CharacterEquipment : MonoBehaviour
{
    private CombatEquipmentLibrary library;
    private Animator bound;
    private GameObject held,portal;
    private SurvivorAbilities survivor;
    private MonsterAbilities monster;
    private SurvivorAbilityState.Kind kind;
    public bool HasPortalVisual => library!=null && library.portal!=null;
    public Transform Muzzle {get;private set;}
    private void Awake(){library=Resources.Load<CombatEquipmentLibrary>("CombatEquipment");survivor=GetComponent<SurvivorAbilities>();monster=GetComponent<MonsterAbilities>();}
    private void LateUpdate()
    {
        if(library==null)return;
        var current=GetComponentInChildren<Animator>();
        var selected=survivor!=null?survivor.State.Ability:SurvivorAbilityState.Kind.Parry;
        if(current!=bound || selected!=kind)
        {
            if(held!=null)Destroy(held);held=null;Muzzle=null;bound=current;kind=selected;
            if(bound!=null && bound.isHuman)
            {
                var hand=bound.GetBoneTransform(HumanBodyBones.RightHand);
                var prefab=monster!=null?library.machete:selected==SurvivorAbilityState.Kind.Parry?library.dagger:selected==SurvivorAbilityState.Kind.Pistol?library.pistol:null;
                if(hand!=null && prefab!=null){held=Instantiate(prefab,hand,false);
                    var scale=hand.lossyScale;held.transform.localScale=Vector3.Scale(prefab.transform.localScale,new Vector3(1/Mathf.Abs(scale.x),1/Mathf.Abs(scale.y),1/Mathf.Abs(scale.z)));
                    Muzzle=held.transform.Find("Muzzle");}
            }
        }
        if(held!=null)held.SetActive(!(GetComponent<TrapCharacterPresentation>()?.HandBusy??false) && (survivor==null || kind!=SurvivorAbilityState.Kind.Pistol || survivor.Aiming));
        if(monster!=null && library.portal!=null)
        {
            if(portal==null){portal=Instantiate(library.portal,transform,false);var capsule=GetComponent<CapsuleCollider>();portal.transform.localPosition=capsule.center-Vector3.up*(capsule.height*.5f-.03f);}
            portal.SetActive(monster.IsPortalCasting);
        }
    }
    private void OnDisable(){if(held!=null)held.SetActive(false);if(portal!=null)portal.SetActive(false);}
    private void OnDestroy(){if(held!=null)Destroy(held);}
}
