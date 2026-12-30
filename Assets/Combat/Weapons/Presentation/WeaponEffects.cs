using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Object;
using static CombatShapes;

/// <summary>Draws shots from the muzzle while the weapon aims from the camera.</summary>
public sealed class WeaponEffects : System.IDisposable
{
    struct Trail
    {
        public Projectile round;
        public Vector3 muzzle;
        public Transform line;
    }

    readonly ShotEvents shots;
    readonly IWeaponView view;
    readonly Transform root=new GameObject("Shot effects").transform;
    readonly List<Trail> trails=new List<Trail>();

    public WeaponEffects(ShotEvents shots,IWeaponView view)
    {
        this.shots=shots;
        this.view=view;
        shots.ShotResolved+=DrawBeam;
        shots.ProjectileLaunched+=StartTrail;
        shots.ImpactOccurred+=DrawImpact;
    }

    static void PlaceLine(Transform line,Vector3 start,Vector3 end,float width)
    {
        var delta=end-start;
        line.position=(start+end)*.5f;
        if(delta.sqrMagnitude>.000001f) line.rotation=Quaternion.LookRotation(delta);
        line.localScale=new Vector3(width,width,delta.magnitude);
    }

    void DrawBeam(WeaponData data,Vector3 end)
    {
        if(data.TracerWidth<=0) return;
        var line=Shape(root,view.Accent,Vector3.zero,Vector3.zero);
        PlaceLine(line,view.Muzzle,end,data.TracerWidth);
        Destroy(line.gameObject,.035f);
    }

    void DrawImpact(WeaponData data,RaycastHit hit)
    {
        if(data.ImpactSize<=0 || data.ImpactDuration<=0) return;
        var flash=Shape(root,view.Accent,hit.point,Vector3.one*data.ImpactSize,PrimitiveType.Sphere);
        Destroy(flash.gameObject,data.ImpactDuration);
    }

    void StartTrail(Projectile round)
    {
        if(round.Data.TracerWidth<=0) return;
        var muzzle=view.Muzzle;
        trails.Add(new Trail
        {
            round=round, muzzle=muzzle, line=Shape(root,view.Accent,muzzle,Vector3.zero)
        });
    }

    // Converge on the camera ray over the first three metres.
    static Vector3 TrailPoint(Trail trail,float distance)
    {
        var path=trail.round.Origin+trail.round.Direction*distance;
        return Vector3.Lerp(trail.muzzle,path,distance/3f);
    }

    public void Tick()
    {
        for(int i=trails.Count-1;i>=0;i--)
        {
            var trail=trails[i];
            var round=trail.round;
            var tip=round.Finished ? round.Position : TrailPoint(trail,round.Distance);
            var tail=TrailPoint(trail,Mathf.Max(0,round.Distance-2.5f));
            PlaceLine(trail.line,tail,tip,round.Data.TracerWidth);
            if(!round.Finished) continue;
            Destroy(trail.line.gameObject,.03f);
            trails.RemoveAt(i);
        }
    }

    public void Dispose()
    {
        shots.ShotResolved-=DrawBeam;
        shots.ProjectileLaunched-=StartTrail;
        shots.ImpactOccurred-=DrawImpact;
        if(root) Destroy(root.gameObject);
    }
}
