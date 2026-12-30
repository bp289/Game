using UnityEngine;

[CreateAssetMenu(menuName="Slipway/Weapons/Revolver")]
public sealed class RevolverData : WeaponData
{
    public override IFireBehaviour CreateFireBehaviour() => new HitscanFireBehaviour(this);
    public override AnimatedWeapon CreateView(Transform mount) => new PistolView(mount);
}
