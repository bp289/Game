using UnityEngine;

/// <summary>A round keeps its original aim and owner, even when the player changes weapons.</summary>
public sealed class Projectile
{
    readonly Transform shooter;
    readonly int mask;
    readonly ShotEvents events;
    public WeaponData Data { get; }
    public Vector3 Origin { get; }
    public Vector3 Direction { get; }
    public float Speed { get; }
    public float Distance { get; private set; }
    public Vector3 Position => Origin+Direction*Distance;
    public bool Finished { get; private set; }

    internal Projectile(in ShotContext shot,WeaponData data,Vector3 direction,float speed)
    {
        shooter=shot.Shooter;
        mask=shot.LayerMask;
        events=shot.Events;
        Origin=shot.Origin;
        Data=data;
        Direction=direction;
        Speed=speed;
    }

    public void Tick(float dt)
    {
        if(Finished || dt<=0) return;
        float step=Mathf.Min(Speed*dt,Data.Range-Distance);
        // Sweep the whole segment so a fast round cannot skip thin colliders.
        if(ShotTrace.TryHit(shooter,mask,Position,Direction,step,out var hit))
        {
            Distance+=hit.distance;
            Finished=true;
            ShotTrace.ApplyHit(hit,Direction,Data,events);
            return;
        }
        Distance+=step;
        Finished=Distance>=Data.Range;
    }
}
