using UnityEngine;

/// <summary>Attach to the collider that should receive weapon damage. Return true for a confirmed hit.</summary>
public interface IShotTarget
{
    bool TakeHit(float damage,Vector3 direction);
}

/// <summary>Shared collision filtering for a single ray or one swept segment of a flight.</summary>
internal static class ShotTrace
{
    // Main thread only. Finish scanning before calling any target or listener.
    static RaycastHit[] hits=new RaycastHit[16];

    public static bool TryHit(Transform shooter,int mask,Vector3 origin,Vector3 direction,
        float range,out RaycastHit hit)
    {
        hit=default;
        bool found=false;
        // A full buffer may omit the closest collider. Grow and retry on crowded paths.
        int count;
        while((count=Physics.RaycastNonAlloc(origin,direction,hits,range,mask,
            QueryTriggerInteraction.Collide))==hits.Length)
            System.Array.Resize(ref hits,hits.Length*2);
        for(int i=0;i<count;i++)
        {
            var candidate=hits[i];
            if(candidate.distance>range || (shooter && candidate.transform.IsChildOf(shooter))) continue;
            if(candidate.collider.isTrigger && !candidate.collider.TryGetComponent<IShotTarget>(out _)) continue;
            hit=candidate;
            range=hit.distance;
            found=true;
        }
        return found;
    }

    public static void ApplyHit(RaycastHit hit,Vector3 direction,WeaponData data,ShotEvents events)
    {
        bool damaged=hit.collider.TryGetComponent<IShotTarget>(out var target) &&
            target.TakeHit(data.Damage,direction);
        events?.ReportImpact(data,hit,damaged);
    }
}
