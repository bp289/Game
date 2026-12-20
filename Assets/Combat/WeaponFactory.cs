using System;
using Gun = WeaponRack.Gun;

/// <summary>Creates fresh state for each character. Override CreateWeapon to tune individual slots.</summary>
public class WeaponFactory
{
    public WeaponRack Create()
    {
        var slots=new Weapon[Enum.GetValues(typeof(Gun)).Length];
        for(int i=0;i<slots.Length;i++)
            slots[i]=CreateWeapon((Gun)i);
        return new WeaponRack(slots);
    }

    // Replace just this method to supply an entirely different shot script.
    protected virtual IShotAnimation CreateShotAnimation(Gun gun)
    {
        // Wrist rise (seconds), muzzle lift (degrees), pullback (metres), roll (degrees).
        switch(gun)
        {
            case Gun.Revolver: return new ScriptedShotAnimation(.064f,41,.094f,-12);
            case Gun.Rocket:   return new ScriptedShotAnimation(.092f,17,.101f,7);
            case Gun.Rail:     return new ScriptedShotAnimation(.058f,12,.092f,-5);
            case Gun.Mini:     return new ScriptedShotAnimation(.027f,3,.023f,1,.052f,.04f,.35f);
            case Gun.Pulse:    return new ScriptedShotAnimation(.076f,15,.073f,6);
            default: throw new ArgumentOutOfRangeException(nameof(gun));
        }
    }

    protected virtual Weapon CreateWeapon(Gun gun)
    {
        var shot=CreateShotAnimation(gun);
        switch(gun)
        {
            case Gun.Revolver: return new Weapon(6, .23f, 1.15f, shot);
            case Gun.Rocket:   return new Weapon(4, .8f, 1.65f, shot);
            case Gun.Rail:     return new Weapon(5, 1.35f, 1.45f, shot);
            case Gun.Mini:     return new Weapon(90, .055f, 2.1f, shot);
            case Gun.Pulse:    return new Weapon(8, .48f, 1.3f, shot);
            default: throw new ArgumentOutOfRangeException(nameof(gun));
        }
    }
}

/// <summary>A single weapon's magazine, reserve, cooldown and reload timing.</summary>
public sealed class Weapon
{
    public IShotAnimation ShotAnimation { get; }
    public int Capacity { get; }
    public float Interval { get; }
    public float ReloadTime { get; }
    public int Rounds { get; private set; }
    public int Reserve { get; private set; }
    public float ReadyAt { get; private set; }

    public Weapon(int capacity,float interval,float reloadTime,IShotAnimation shotAnimation)
    {
        if(capacity<=0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if(interval<0) throw new ArgumentOutOfRangeException(nameof(interval));
        if(reloadTime<=0) throw new ArgumentOutOfRangeException(nameof(reloadTime));
        ShotAnimation=shotAnimation ?? throw new ArgumentNullException(nameof(shotAnimation));
        Capacity=Rounds=Reserve=capacity;
        Interval=interval;
        ReloadTime=reloadTime;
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
