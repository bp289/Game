using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Camera-space fit shared by the equipped weapon and its animated hands.</summary>
[System.Serializable]
public struct WeaponFit
{
    [Range(.8f,2.4f)] public float size;
    public Vector3 offset;
    [Range(-24,4)] public float yaw;
    public static WeaponFit Native => new WeaponFit { size=1 };
}

public sealed class WeaponLayouts : ScriptableObject
{
    [FormerlySerializedAs("revolver")]
    public WeaponFit weaponFit=WeaponFit.Native;
    public WeaponFit shotgunFit=WeaponFit.Native;

    public WeaponFit GetFit(WeaponSlot slot) => slot==WeaponSlot.Shotgun ? shotgunFit : weaponFit;

    public void SetFit(WeaponSlot slot,WeaponFit fit)
    {
        if(slot==WeaponSlot.Shotgun) shotgunFit=fit;
        else weaponFit=fit;
    }
}
