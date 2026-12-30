using UnityEngine;
using System.Collections.Generic;

/// <summary>Camera-space fit shared by the equipped weapon and its animated hands.</summary>
[System.Serializable]
public struct WeaponFit
{
    public const float YawLimit=24f;
    [Range(.8f,2.4f)] public float size;
    public Vector3 offset;
    [Range(-YawLimit,YawLimit)] public float yaw;
    public static WeaponFit Native => new WeaponFit { size=1 };
}

public sealed class WeaponLayouts : ScriptableObject
{
    [System.Serializable]
    sealed class Entry
    {
        public WeaponData weapon;
        public WeaponFit fit;
    }

    [SerializeField] List<Entry> layouts=new List<Entry>();

    public WeaponFit GetFit(WeaponData weapon)
    {
        foreach(var entry in layouts)
            if(entry.weapon==weapon) return entry.fit;
        return WeaponFit.Native;
    }

    public void SetFit(WeaponData weapon,WeaponFit fit)
    {
        foreach(var entry in layouts)
        {
            if(entry.weapon!=weapon) continue;
            entry.fit=fit;
            return;
        }
        layouts.Add(new Entry { weapon=weapon, fit=fit });
    }
}
