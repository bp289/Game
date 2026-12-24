using UnityEngine;

/// <summary>Camera-space fit shared by the revolver and its animated hands.</summary>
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
    public WeaponFit revolver=WeaponFit.Native;
}
