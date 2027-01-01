using UnityEngine;

/// <summary>The starting loadout is the only place that specifies weapon order.</summary>
public class WeaponFactory
{
    public virtual WeaponInventory Create()
    {
        var inventory=new WeaponInventory();
        inventory.AddWeapon(Create(Resources.Load<WeaponData>("Weapons/Revolver")),0);
        inventory.AddWeapon(Create(Resources.Load<WeaponData>("Weapons/Shotgun")),0);
        return inventory;
    }

    public virtual Weapon Create(WeaponData data)
    {
        if(!data) throw new System.ArgumentNullException(nameof(data));
        var ammo=new WeaponAmmo(data.Capacity,data.ReserveLimit,data.UsesReload);
        return new Weapon(data.CreateManager(ammo),data.CreateFireBehaviour());
    }
}
