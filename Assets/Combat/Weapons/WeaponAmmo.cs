using System;

/// <summary>One magazine and its reserve. Changes are announced by the manager after it commits its timers.</summary>
public sealed class WeaponAmmo
{
    public int Capacity { get; }
    public int Rounds { get; private set; }
    public int Reserve { get; private set; }
    readonly int limit;

    public WeaponAmmo(int capacity,int reserveLimit)
    {
        if(capacity<=0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if(reserveLimit<0) throw new ArgumentOutOfRangeException(nameof(reserveLimit));
        Rounds=Capacity=capacity;
        Reserve=Math.Min(capacity,reserveLimit);
        limit=reserveLimit;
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
        if(Reserve==limit) return false;
        Reserve+=Math.Min(Capacity,limit-Reserve);
        return true;
    }
}
