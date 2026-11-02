using UnityEngine;

/// <summary>Scene reference bridge; prefabs do not own a match or an opponent.</summary>
[RequireComponent(typeof(MonsterMotor))]
public sealed class MonsterCombatBinding : MonoBehaviour
{
    [SerializeField] private LocalCombat target;
    private void Start() => Bind(target);
    public void Bind(LocalCombat combat)
    {
        target = combat; GetComponent<MonsterMotor>().Combat = target;
        if (target != null) target.BindMonster(transform);
    }
}
