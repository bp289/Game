using System;
using System.Collections.Generic;

/// <summary>Owns the ordered loadout. Only the equipped weapon receives pickups and player commands.</summary>
public sealed class WeaponInventory
{
    readonly List<Weapon> weapons=new List<Weapon>();
    public IReadOnlyList<Weapon> Weapons { get; }
    public Weapon EquippedWeapon { get; private set; }
    public event Action<Weapon> WeaponAdded;
    public event Action<Weapon> WeaponRemoved;
    public event Action<Weapon,Weapon> EquippedWeaponChanged;

    // A synchronous callback cannot start a nested switch in the middle of a shot or selection.
    internal bool Changing { get; private set; }
    bool Busy => Changing || EquippedWeapon?.Executing==true;

    public WeaponInventory() => Weapons=weapons.AsReadOnly();

    public bool AddWeapon(Weapon weapon,float now)
    {
        if(Busy || weapon==null || weapon.Owner!=null) return false;
        Changing=true;
        try
        {
            weapons.Add(weapon);
            weapon.Owner=this;
            if(EquippedWeapon==null) Select(weapon,now);
            WeaponAdded?.Invoke(weapon);
            return true;
        }
        finally { Changing=false; }
    }

    public bool RemoveWeapon(Weapon weapon,float now)
    {
        if(Busy || weapon==null || weapon.Owner!=this) return false;
        Changing=true;
        try
        {
            int index=weapons.IndexOf(weapon);
            bool selected=EquippedWeapon==weapon;
            if(selected) weapon.CancelAction();
            weapons.RemoveAt(index);
            weapon.Owner=null;
            if(selected) Select(weapons.Count==0 ? null : weapons[index%weapons.Count],now);
            WeaponRemoved?.Invoke(weapon);
            return true;
        }
        finally { Changing=false; }
    }

    public bool EquipWeapon(int index,float now) =>
        index>=0 && index<weapons.Count && EquipWeapon(weapons[index],now);

    public bool EquipWeapon(Weapon weapon,float now)
    {
        if(Busy || weapon==null || weapon.Owner!=this || EquippedWeapon==weapon) return false;
        Changing=true;
        try
        {
            EquippedWeapon.CancelAction();
            Select(weapon,now);
            return true;
        }
        finally { Changing=false; }
    }

    public bool Cycle(int steps,float now)
    {
        if(weapons.Count<2) return false;
        int index=weapons.IndexOf(EquippedWeapon);
        return EquipWeapon((index+steps%weapons.Count+weapons.Count)%weapons.Count,now);
    }

    public bool CollectAmmo() => EquippedWeapon?.Collect()==true;

    void Select(Weapon next,float now)
    {
        var previous=EquippedWeapon;
        EquippedWeapon=next;
        next?.Equip(now);
        EquippedWeaponChanged?.Invoke(previous,next);
    }
}
