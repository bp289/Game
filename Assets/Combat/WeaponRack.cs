using System;
using UnityEngine;

/// <summary>Applies trigger and reload timing to the player's revolver.</summary>
public sealed class WeaponRack
{
    public Weapon Equipped { get; }
    public event Action Fired;
    public event Action ReloadStarted;
    public event Action ReloadCompleted;
    float reloadEnd;

    public int Rounds => Equipped.Rounds;
    public int Capacity => Equipped.Capacity;
    public int Reserve => Equipped.Reserve;
    public bool Reloading => reloadEnd>0;
    public float ReloadProgress(float now) => Reloading ? Mathf.Clamp01(1-(reloadEnd-now)/Equipped.ReloadTime) : 0;
    public float Remaining(float now) => Mathf.Max(0,Equipped.ReadyAt-now);

    internal WeaponRack(Weapon revolver) => Equipped=revolver ?? throw new ArgumentNullException(nameof(revolver));

    public void CancelAction() => reloadEnd=0;

    public void Reload(float now)
    {
        if(Reloading || Reserve==0 || Rounds==Capacity) return;
        reloadEnd=now+Equipped.ReloadTime;
        ReloadStarted?.Invoke();
    }

    public bool Collect() => Equipped.Collect();

    public void Tick(float now,bool pressed)
    {
        // Picking up ammunition while empty also starts a reload.
        if(Rounds==0 && !Reloading) Reload(now);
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
