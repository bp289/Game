using UnityEngine;

public interface IFireBehaviour
{
    void Fire(in ShotContext shot);
}

public sealed class HitscanFireBehaviour : IFireBehaviour
{
    readonly WeaponData data;

    public HitscanFireBehaviour(WeaponData data) => this.data=data;

    public void Fire(in ShotContext shot)
    {
        var direction=shot.Rotation*Vector3.forward;
        var end=shot.Origin+direction*data.Range;
        if(ShotTrace.TryHit(shot.Shooter,shot.LayerMask,shot.Origin,direction,data.Range,out var hit))
        {
            end=hit.point;
            ShotTrace.ApplyHit(hit,direction,data,shot.Events);
        }
        shot.Events?.Resolve(data,end);
    }
}

public sealed class ProjectileFireBehaviour : IFireBehaviour
{
    readonly WeaponData data;
    readonly int count;
    readonly float speed, spread;

    public ProjectileFireBehaviour(WeaponData data,int count,float speed,float spread)
    {
        this.data=data;
        this.count=count;
        this.speed=speed;
        this.spread=spread;
    }

    public void Fire(in ShotContext shot)
    {
        // The first pellet stays on the crosshair. Distribute the rest over a disc.
        float phase=Random.Range(0f,2*Mathf.PI);
        for(int i=0;i<count;i++)
        {
            float radius=spread*Mathf.Sqrt(i/Mathf.Max(1f,count-1f));
            float angle=phase+i*2.399963f;
            var local=new Vector3(radius*Mathf.Cos(angle),radius*Mathf.Sin(angle),1);
            var projectile=new Projectile(shot,data,shot.Rotation*local.normalized,speed);
            shot.Launch(projectile);
            shot.Events?.ReportLaunch(projectile);
        }
    }
}
