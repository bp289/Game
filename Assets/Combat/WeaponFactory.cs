using System;

public enum WeaponSlot { Revolver, Shotgun }

/// <summary>Creates a fresh loadout for each player.</summary>
public class WeaponFactory
{
    public WeaponRack Create() => new WeaponRack(CreateWeapon(), CreateShotgun());

    protected virtual Weapon CreateWeapon() => new Weapon(6, .23f, 1.15f);
    protected virtual Weapon CreateShotgun() => new Weapon(2, .55f, 111f / 60f);
}

/// <summary>A single weapon's magazine, reserve, cooldown and reload timing.</summary>
public sealed class Weapon
{
    public int Capacity { get; }
    public float Interval { get; private set; }
    public float ReloadTime { get; }
    public int Rounds { get; private set; }
    public int Reserve { get; private set; }
    public float ReadyAt { get; private set; }

    public Weapon(int capacity,float interval,float reloadTime)
    {
        if(capacity<=0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if(reloadTime<=0) throw new ArgumentOutOfRangeException(nameof(reloadTime));
        Capacity=Rounds=Reserve=capacity;
        SetFireDelay(interval);
        ReloadTime=reloadTime;
    }

    /// <summary>Sets seconds between shots. An already fired shot keeps its original deadline and animation.</summary>
    public void SetFireDelay(float seconds)
    {
        if(float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds<0)
            throw new ArgumentOutOfRangeException(nameof(seconds),"Use a finite, non-negative delay in seconds.");
        Interval=seconds;
    }

    internal void Shoot(float now)
    {
        Rounds--;
        ReadyAt=now+Interval;
    }

    internal void Refill()
    {
        int count=Math.Min(Reserve,Capacity-Rounds);
        Rounds+=count;
        Reserve-=count;
    }

    internal bool Collect()
    {
        int before=Reserve;
        Reserve=Math.Min(Reserve+Capacity,Capacity*3);
        return Reserve>before;
    }
}
