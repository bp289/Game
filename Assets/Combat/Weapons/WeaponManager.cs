using System;
using UnityEngine;

public interface IWeaponStatus
{
    WeaponData Data { get; }
    int Capacity { get; }
    int Rounds { get; }
    int Reserve { get; }
    float Interval { get; }
    /// <summary>Normalized time through the last shot. One when settled or before firing.</summary>
    float FireProgress(float now);
    bool Reloading { get; }
    float ReloadProgress(float now);
    float Remaining(float now);
}

public interface IWeaponEvents
{
    event Action Fired;
    event Action DryFired;
    event Action ReloadStarted;
    event Action ReloadCompleted;
    event Action ReloadCancelled;
    event Action AmmoChanged;
    event Action AmmoCollected;
}

// Presentation can read state and subscribe without receiving command methods.
public interface IWeaponObservable : IWeaponStatus, IWeaponEvents { }

public interface IWeaponManager : IWeaponObservable
{
    void Equip(float now);
    void CancelAction();
    void SetFireDelay(float seconds);
    void Reload(float now);
    bool Collect();
    bool Tick(float now,bool pressed,bool held);
}

/// <summary>One clock per weapon. Draw and shot deadlines are independent of the reload clock.</summary>
public class DefaultWeaponManager : IWeaponManager
{
    readonly WeaponAmmo ammo;
    float firedAt, readyAt, drawEnd, reloadEnd;
    float? fireDelayOverride;
    bool reloadQueued;

    public WeaponData Data { get; }
    public int Capacity => ammo.Capacity;
    public int Rounds => ammo.Rounds;
    public int Reserve => ammo.Reserve;
    public float Interval => fireDelayOverride ?? Data.FireDelay;
    public float FireProgress(float now) =>
        readyAt > firedAt ? Mathf.InverseLerp(firedAt,readyAt,now) : 1f;
    public bool Reloading => reloadEnd>0;
    public float ReloadProgress(float now) => Reloading ? Mathf.Clamp01(1-(reloadEnd-now)/Data.ReloadTime) : 0;
    public float Remaining(float now) => Mathf.Max(0,Mathf.Max(readyAt,drawEnd)-now);

    public event Action Fired;
    public event Action DryFired;
    public event Action ReloadStarted;
    public event Action ReloadCompleted;
    public event Action ReloadCancelled;
    public event Action AmmoChanged;
    public event Action AmmoCollected;

    public DefaultWeaponManager(WeaponData data,WeaponAmmo ammo)
    {
        Data=data ? data : throw new ArgumentNullException(nameof(data));
        this.ammo=ammo ?? throw new ArgumentNullException(nameof(ammo));
    }

    public void Equip(float now) => drawEnd=now+Data.DrawTime;

    // An already fired shot keeps its original deadline.
    public void SetFireDelay(float seconds)
    {
        if(float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds<0)
            throw new ArgumentOutOfRangeException(nameof(seconds));
        fireDelayOverride=seconds;
    }

    public void CancelAction()
    {
        reloadQueued=false;
        if(!Reloading) return;
        reloadEnd=0;
        ReloadCancelled?.Invoke();
    }

    protected virtual bool WaitToReload(float now) => now<readyAt;
    protected virtual bool WantsShot(bool pressed,bool held) => pressed;

    public void Reload(float now)
    {
        if(!Data.UsesReload || Reloading || Reserve==0 || Rounds==Capacity) return;
        reloadQueued=WaitToReload(now);
        if(reloadQueued) return;
        reloadEnd=now+Data.ReloadTime;
        ReloadStarted?.Invoke();
    }

    public bool Collect()
    {
        if(!ammo.Collect()) return false;
        AmmoChanged?.Invoke();
        AmmoCollected?.Invoke();
        return true;
    }

    /// <returns>True exactly once per authorised shot, even with no listeners.</returns>
    public bool Tick(float now,bool pressed,bool held)
    {
        if(Rounds==0 || reloadQueued) Reload(now);
        if(Reloading)
        {
            if(now<reloadEnd) return false;
            ammo.Refill();
            reloadEnd=0;
            AmmoChanged?.Invoke();
            ReloadCompleted?.Invoke();
        }

        if(!WantsShot(pressed,held) || Remaining(now)>0) return false;
        if(!ammo.TrySpend())
        {
            if(pressed) DryFired?.Invoke();
            return false;
        }
        // Both the firing gate and the animation use this shot's fixed start and end.
        firedAt=now;
        readyAt=now+Interval;
        AmmoChanged?.Invoke();
        Fired?.Invoke();
        if(Rounds==0) Reload(now);
        return true;
    }
}

public sealed class ShotgunWeaponManager : DefaultWeaponManager
{
    public ShotgunWeaponManager(WeaponData data,WeaponAmmo ammo) : base(data,ammo) {}

    // Wait for the support hand or the last kick before opening the barrels.
    protected override bool WaitToReload(float now) => Remaining(now)>0;
}
