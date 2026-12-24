using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Samples the Blender viewmodel on the weapon clock. All clips use the same
/// camera space, including the fingers, the hinge and the muzzle socket.
/// </summary>
public sealed class PistolView : System.IDisposable
{
    public const string ModelName = "Player-Pistol";
    public const string TextureName = ModelName + "-PSX";
    public const float FieldOfView = 47f;
    public Transform Muzzle { get; }
    readonly Animation rig;
    readonly AnimationState ready, deploy, shot, previousShot, reload;
    readonly SkinnedMeshRenderer loader, cartridges;
    readonly Material paint;
    float equippedAt, firedAt, priorAt;
    bool wasReloading;
    const float NoShot = float.NegativeInfinity;

    public PistolView(Transform mount)
    {
        var model = Object.Instantiate(Resources.Load<GameObject>(ModelName), mount, false);
        model.name = ModelName;
        foreach (var child in model.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = mount.gameObject.layer;
        paint = new Material(Resources.Load<Shader>("PistolPaint"))
        {
            mainTexture = Resources.Load<Texture2D>(TextureName)
        };
        foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            skin.sharedMaterial = paint;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.updateWhenOffscreen = true;
            if (skin.name == "Loader") loader = skin;
            if (skin.name == "Cartridges") cartridges = skin;
        }

        rig = model.GetComponent<Animation>();
        rig.playAutomatically = false;
        rig.enabled = false;
        rig.AddClip(rig.GetClip("Fire"), "Previous shot");
        ready = rig["Ready"];
        deploy = rig["Deploy"];
        shot = rig["Fire"];
        previousShot = rig["Previous shot"];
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
        Sample(ready, 0);
        Muzzle.rotation = mount.rotation * Quaternion.Euler(-2, -12, 0);
    }

    public void Equip(float now)
    {
        equippedAt = now;
        firedAt = priorAt = NoShot;
        wasReloading = false;
        Sample(deploy, 0);
    }

    public void Fire(float now)
    {
        priorAt = firedAt;
        firedAt = now;
        equippedAt = NoShot;
        wasReloading = false;
        // PlayerWeapons queries the tracer origin immediately after firing.
        Tick(now, false, 0);
    }

    public void Tick(float now, bool reloading, float progress)
    {
        float age = now - firedAt;
        if (reloading)
        {
            equippedAt = NoShot;
            wasReloading = true;
            // On an empty magazine the reload starts on the firing frame.
            // Give the shot its initial kick, then blend into the opening hinge.
            float weight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.10f, .21f, age));
            Sample(reload, progress * reload.length, shot, age, 1 - weight);
            return;
        }
        if (wasReloading)
        {
            wasReloading = false;
            firedAt = priorAt = NoShot;
        }
        if (age < shot.length)
        {
            // A quick second click should carry the wrist into the next kick.
            float carry = firedAt - priorAt < shot.length
                ? 1 - Mathf.SmoothStep(0, 1, age / .025f) : 0;
            Sample(shot, age, previousShot, firedAt - priorAt, carry);
        }
        else if (now - equippedAt < deploy.length) Sample(deploy, now - equippedAt);
        else Sample(ready, 0);
    }

    void Sample(AnimationState clip, float time, AnimationState other = null,
        float otherTime = 0, float mix = 0)
    {
        clip.enabled = true;
        clip.time = time;
        clip.weight = 1 - mix;
        if (mix > 0)
        {
            other.enabled = true;
            other.time = otherTime;
            other.weight = mix;
        }
        rig.Sample();
        clip.enabled = false;
        if (mix > 0) other.enabled = false;

        // Blender visibility drivers do not travel in FBX. These are their
        // inclusive frame ranges, with the rounds staying after the loader leaves.
        float frame = clip == reload ? time * reload.clip.frameRate + 1 : 0;
        loader.enabled = frame >= 17 && frame <= 69;
        cartridges.enabled = frame >= 17 && frame <= 111;
    }

    public void Dispose() => Object.Destroy(paint);
}
