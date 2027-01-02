using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Optional lighting supplied by the world camera for its own weapon materials.</summary>
public interface IWeaponLighting
{
    void RegisterWeaponMaterial(Material material);
    void UnregisterWeaponMaterial(Material material);
}

/// <summary>
/// Samples the Blender viewmodel on the weapon clock. All clips use the same
/// camera space, including the fingers, the hinge and the muzzle socket.
/// </summary>
public abstract class AnimatedWeapon : System.IDisposable
{
    readonly System.Collections.Generic.List<Material> materials = new System.Collections.Generic.List<Material>();
    readonly IWeaponLighting lighting;
    readonly SkinnedMeshRenderer[] skins;
    public abstract float FieldOfView { get; }
    public abstract Vector3 GripPivot { get; }
    public abstract float FlashScale { get; }
    public Transform Mount { get; }
    public Vector3? PositionOverride { get; set; }
    public float? SizeOverride { get; set; }
    public float? YawOverride { get; set; }
    public Transform Muzzle { get; }
    readonly Animation rig;
    readonly AnimationState ready, deploy, shot, reload;
    AnimationState action;
    float equippedAt;

    protected AnimatedWeapon(Transform mount, string modelName, Vector3 flashDirection)
    {
        Mount = mount;
        lighting = mount.GetComponentInParent<IWeaponLighting>(true);
        var model = Object.Instantiate(Resources.Load<GameObject>(modelName), mount, false);
        model.name = modelName;
        foreach (var child in model.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = mount.gameObject.layer;
        skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
        foreach (var skin in skins)
        {
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.updateWhenOffscreen = true;
        }

        rig = model.GetComponent<Animation>();
        rig.playAutomatically = false;
        rig.enabled = false;
        ready = rig["Ready"];
        deploy = rig["Deploy"];
        shot = rig["Fire"];
        reload = rig["Reload"];
        foreach (AnimationState state in rig)
        {
            state.wrapMode = WrapMode.ClampForever;
            state.speed = 0;
            state.enabled = false;
        }

        // The exported bone points along its rig axis. Orient the game's flash
        // along the ready bore while retaining the socket's animated position.
        var socket = System.Array.Find(model.GetComponentsInChildren<Transform>(), t => t.name == "Muzzle");
        Muzzle = new GameObject("Flash mount").transform;
        Muzzle.gameObject.layer = mount.gameObject.layer;
        Muzzle.SetParent(socket, false);
        ready.enabled = true;
        ready.weight = 1;
        rig.Sample();
        ready.enabled = false;
        Muzzle.rotation = mount.rotation * Quaternion.Euler(flashDirection);
    }

    protected Material Paint(string textureName = null)
    {
        var material = new Material(Resources.Load<Shader>(textureName == null ? "HunterMetal" : "PistolPaint"));
        if (textureName != null) material.mainTexture = Resources.Load<Texture2D>(textureName);
        materials.Add(material);
        lighting?.RegisterWeaponMaterial(material);
        return material;
    }

    protected SkinnedMeshRenderer Bind(string name, Material material)
    {
        var skin = System.Array.Find(skins, s => s.name == name);
        if (!skin) throw new System.InvalidOperationException("Missing viewmodel part " + name);
        skin.sharedMaterial = material;
        return skin;
    }

    public void Equip(float now)
    {
        equippedAt = now;
        action = deploy;
        Sample(deploy, 0);
    }

    public void Fire()
    {
        // WeaponEffects samples the tracer origin immediately after firing.
        action = shot;
        Sample(shot, 0);
    }

    public void Tick(float now, IWeaponStatus weapon)
    {
        if (weapon.Reloading)
        {
            action = reload;
            Sample(reload, weapon.ReloadProgress(now) * reload.length);
            return;
        }
        if (action == shot)
        {
            float progress = weapon.FireProgress(now);
            if (progress < 1)
            {
                Sample(shot, progress * shot.length);
                return;
            }
        }
        if (action == deploy && now - equippedAt < deploy.length)
        {
            Sample(deploy, now - equippedAt);
            return;
        }
        action = ready;
        ShowReady();
    }

    public void ShowReady() => Sample(ready, 0);

    void Sample(AnimationState clip, float time)
    {
        clip.enabled = true;
        clip.time = time;
        clip.weight = 1;
        rig.Sample();
        clip.enabled = false;

        SetReloadParts(clip == reload ? time * reload.clip.frameRate + 1 : 0);
    }

    protected abstract void SetReloadParts(float frame);

    public void Dispose()
    {
        foreach (var material in materials)
        {
            lighting?.UnregisterWeaponMaterial(material);
            Object.Destroy(material);
        }
    }
}
