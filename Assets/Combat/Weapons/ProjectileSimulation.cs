using System.Collections.Generic;
using UnityEngine;

/// <summary>Advances live rounds independently of the currently equipped weapon and its observers.</summary>
[DisallowMultipleComponent]
public sealed class ProjectileSimulation : MonoBehaviour
{
    readonly List<Projectile> active=new List<Projectile>();

    public void Launch(Projectile projectile) => active.Add(projectile);

    // Runs before PlayerCombat.LateUpdate, so new rounds start moving on the following frame.
    void LateUpdate()
    {
        for(int i=active.Count-1;i>=0;i--)
        {
            var projectile=active[i];
            projectile.Tick(Time.deltaTime);
            if(projectile.Finished) active.RemoveAt(i);
        }
    }
}
