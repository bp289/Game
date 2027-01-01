using System;

/// <summary>Ready rounds and an optional reserve for weapons that reload.</summary>
public sealed class WeaponAmmo
{
    public int Capacity { get; }
    public int Rounds { get; private set; }
    public int Reserve { get; private set; }
    readonly int pickupSize, reserveLimit;
    readonly bool usesReload;

    public WeaponAmmo(int capacity,int reserveLimit,bool usesReload)
    {
        if(capacity<=0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if(reserveLimit<0) throw new ArgumentOutOfRangeException(nameof(reserveLimit));
        this.usesReload=usesReload;
        this.reserveLimit=reserveLimit;
        pickupSize=capacity;
        int spare=Math.Min(capacity,reserveLimit);
        Capacity=usesReload ? capacity : capacity+reserveLimit;
        Rounds=usesReload ? capacity : capacity+spare;
        Reserve=usesReload ? spare : 0;
    }

    public bool TrySpend()
    {
        if(Rounds==0) return false;
        Rounds--;
        return true;
    }

    public void Refill()
    {
        int count=Math.Min(Reserve,Capacity-Rounds);
        Rounds+=count;
        Reserve-=count;
    }

    public bool Collect()
    {
        if(usesReload)
        {
            if(Reserve==reserveLimit) return false;
            Reserve+=Math.Min(pickupSize,reserveLimit-Reserve);
        }
        else
        {
            if(Rounds==Capacity) return false;
            Rounds+=Math.Min(pickupSize,Capacity-Rounds);
        }
        return true;
    }
}
