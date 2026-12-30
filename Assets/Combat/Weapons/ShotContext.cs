using System;
using UnityEngine;

/// <summary>Aim at the instant of firing and the shooter's feedback and projectile destinations.</summary>
public readonly struct ShotContext
{
    public readonly Transform Shooter;
    public readonly Vector3 Origin;
    public readonly Quaternion Rotation;
    public readonly int LayerMask;
    public readonly ShotEvents Events;
    public readonly Action<Projectile> Launch;

    public ShotContext(Transform shooter,Vector3 origin,Quaternion rotation,Action<Projectile> launch,
        ShotEvents events=null,int layerMask=Physics.DefaultRaycastLayers)
    {
        Shooter=shooter;
        Origin=origin;
        Rotation=rotation;
        Launch=launch ?? throw new ArgumentNullException(nameof(launch));
        Events=events;
        LayerMask=layerMask;
    }
}

/// <summary>Feedback follows the shooter across weapon changes. Listeners never apply damage.</summary>
public sealed class ShotEvents
{
    public event Action<WeaponData,Vector3> ShotResolved;
    public event Action<Projectile> ProjectileLaunched;
    public event Action<WeaponData,RaycastHit> ImpactOccurred;
    public event Action<RaycastHit,float> DamageDealt;

    internal void Resolve(WeaponData data,Vector3 end) => ShotResolved?.Invoke(data,end);
    internal void ReportLaunch(Projectile projectile) => ProjectileLaunched?.Invoke(projectile);

    internal void ReportImpact(WeaponData data,RaycastHit hit,bool damaged)
    {
        ImpactOccurred?.Invoke(data,hit);
        if(damaged) DamageDealt?.Invoke(hit,data.Damage);
    }
}
