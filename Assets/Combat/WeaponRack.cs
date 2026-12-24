using System;
using UnityEngine;

/// <summary>Applies trigger and reload timing to the equipped weapon.</summary>
public sealed class WeaponRack
{
    readonly Weapon revolver, shotgun;
    public WeaponSlot Current { get; private set; }
    public Weapon Equipped => Current==WeaponSlot.Shotgun ? shotgun : revolver;
    public event Action Fired;
    public event Action ReloadStarted;
    public event Action ReloadCompleted;
    float reloadEnd, drawEnd;
    bool reloadQueued;

    public int Rounds => Equipped.Rounds;
    public int Capacity => Equipped.Capacity;
    public int Reserve => Equipped.Reserve;
    public bool Reloading => reloadEnd>0;
    public float ReloadProgress(float now) => Reloading ? Mathf.Clamp01(1-(reloadEnd-now)/Equipped.ReloadTime) : 0;
    public float Remaining(float now) => Mathf.Max(0,Mathf.Max(Equipped.ReadyAt,drawEnd)-now);

    internal WeaponRack(Weapon revolver, Weapon shotgun)
    {
        this.revolver=revolver ?? throw new ArgumentNullException(nameof(revolver));
        this.shotgun=shotgun ?? throw new ArgumentNullException(nameof(shotgun));
    }

    public void Select(WeaponSlot slot,float now)
    {
        if(Current==slot) return;
        CancelAction();
        Current=slot;
        drawEnd=now+(slot==WeaponSlot.Shotgun ? 25f/60f : 0f);
    }

    public void CancelAction()
    {
        reloadEnd=0;
        reloadQueued=false;
    }

    public void Reload(float now)
    {
        if(Reloading || Reserve==0 || Rounds==Capacity) return;
        // Let the last shell finish its kick before breaking the barrels open.
        if(Current==WeaponSlot.Shotgun && Remaining(now)>0)
        {
            reloadQueued=true;
            return;
        }
        reloadQueued=false;
        reloadEnd=now+Equipped.ReloadTime;
        ReloadStarted?.Invoke();
    }

    public bool Collect() => Equipped.Collect();

    public void Tick(float now,bool pressed)
    {
        // Picking up ammunition while empty also starts a reload.
        if((Rounds==0 || reloadQueued) && !Reloading) Reload(now);
        if(Reloading)
        {
            if(now<reloadEnd) return;
            Equipped.Refill();
            reloadEnd=0;
            ReloadCompleted?.Invoke();
        }
        if(!pressed || Rounds==0 || Remaining(now)>0) return;
        Equipped.Shoot(now);
        Fired?.Invoke();
        if(Rounds==0) Reload(now);
    }
}
