using UnityEngine;

[CreateAssetMenu(menuName="maidgame/Weapons/Shotgun")]
public sealed class ShotgunData : WeaponData
{
    [SerializeField, Min(1)] int pelletCount=12;
    [SerializeField, Min(.01f)] float pelletSpeed=105;
    [SerializeField, Min(0)] float spread=.09f;

    public override bool UsesReload => true;
    public override IWeaponManager CreateManager(WeaponAmmo ammo) => new ShotgunWeaponManager(this,ammo);
    public override IFireBehaviour CreateFireBehaviour() =>
        new ProjectileFireBehaviour(this,pelletCount,pelletSpeed,spread);
    public override AnimatedWeapon CreateView(Transform mount) => new ShotgunView(mount);
}
