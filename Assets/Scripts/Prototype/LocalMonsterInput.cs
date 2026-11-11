using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LocalMonsterInput : MonoBehaviour
{
    [SerializeField] private LocalCombat combat;
    private InputAction _attack;

    private void Awake() => _attack = new InputAction("PrototypeMonsterAttack", InputActionType.Button, "<Keyboard>/enter");
    private void OnEnable() => _attack?.Enable();
    private void OnDisable() => _attack?.Disable();
    private void OnDestroy() => _attack?.Dispose();
    private void Update()
    {
        if (!InGameMenu.BlocksGameplay && combat != null && _attack.WasPressedThisFrame())
        {
            var animated=combat.MonsterStatus!=null?combat.MonsterStatus.GetComponent<MonsterAttack>():null;
            if(animated!=null)animated.TryAttack();else combat.TryAttack();
        }
    }
}
