using System;
using UnityEngine;

/// <summary>Weapon-specific magazines, reserves and trigger behaviour.</summary>
public sealed class WeaponRack
{
    public enum Gun { Revolver, Rocket, Rail, Mini, Pulse }
    public static readonly string[] Names = { "REVOLVER", "ROCKET", "RAILGUN", "MINIGUN", "PULSE" };
    readonly Weapon[] weapons;
    Weapon Equipped => weapons[(int)Current];
    public event Action<Gun,float> Fired;
    public event Action ReloadStarted;
    public event Action ReloadCompleted;
    public int Count => weapons.Length;
    float started, spin, reloadEnd;
    bool charging;
    public Gun Current { get; private set; }
    public IShotAnimation ShotAnimation => Equipped.ShotAnimation;
    public int Rounds => Equipped.Rounds;
    public int Capacity => Equipped.Capacity;
    public int Reserve => Equipped.Reserve;
    public float Spin => spin;
    public float Charge { get; private set; }
    public bool Charging => charging;
    public bool Reloading => reloadEnd>0;
    public float ReloadProgress(float now) => Reloading ? Mathf.Clamp01(1-(reloadEnd-now)/Equipped.ReloadTime) : 0;
    public float Remaining(float now) => Mathf.Max(0,Equipped.ReadyAt-now);

    internal WeaponRack(Weapon[] weapons) => this.weapons=weapons;

    public void CancelAction()
    {
        charging=false;
        Charge=spin=reloadEnd=0;
    }

    public void Select(int index)
    {
        var next=(Gun)((index+Count)%Count);
        if(Current==next) return;
        CancelAction();
        Current=next;
    }

    public void Reload(float now)
    {
        if(Reloading || Reserve==0 || Rounds==Capacity) return;
        CancelAction();
        reloadEnd=now+Equipped.ReloadTime;
        ReloadStarted?.Invoke();
    }

    // Field packs carry one magazine of every type. Never consume one at full reserves.
    public bool Collect()
    {
        bool gained=false;
        foreach(var weapon in weapons) gained|=weapon.Collect();
        return gained;
    }

    public void Tick(float now,float dt,bool pressed,bool held,bool released)
    {
        // Covers returning to an empty slot and picking up reserves while dry.
        if(Rounds==0 && !Reloading) Reload(now);
        if(Reloading)
        {
            if(now<reloadEnd) return;
            Equipped.Refill();
            reloadEnd=0;
            ReloadCompleted?.Invoke();
        }
        bool automatic=Current==Gun.Mini;
        spin=Mathf.MoveTowards(spin,automatic && held && Rounds>0 ? 1 : 0,dt*4);
        if(Rounds==0 || Remaining(now)>0) return;
        float power=1;
        if(Current==Gun.Pulse)
        {
            if(pressed) {started=now;charging=true;}
            if(!charging) return;
            Charge=Mathf.Clamp01((now-started)/1.2f);
            if(!released) return;
            power=Charge;
            charging=false;
            Charge=0;
        }
        else if(automatic ? !held || spin<.5f : !pressed) return;

        Equipped.Shoot(now);
        Fired?.Invoke(Current,power);
        if(Rounds==0) Reload(now);
    }
}
