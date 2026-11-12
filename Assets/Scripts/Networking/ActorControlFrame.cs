using UnityEngine;

/// <summary>Transport-neutral input adapter. Continuous values and consumable action edges.</summary>
public sealed class ActorControlFrame
{
    public Vector2 Move, Look;
    public Vector3 Forward = Vector3.forward;
    public bool Sprint, Crouch, Held, Shoulder;
    public int Zone = -1;
    public Ray Aim;
    public bool Ability, Attack, Portal, Trap;
    public Vector3 Direction => Vector3.ClampMagnitude(Forward * Move.y + Vector3.Cross(Vector3.up,Forward) * Move.x,1);
    public bool TakeAbility() {bool value=Ability;Ability=false;return value;}
    public bool TakeAttack() {bool value=Attack;Attack=false;return value;}
    public bool TakePortal() {bool value=Portal;Portal=false;return value;}
    public bool TakeTrap() {bool value=Trap;Trap=false;return value;}
    public int TakeZone() {int value=Zone;Zone=-1;return value;}
}
