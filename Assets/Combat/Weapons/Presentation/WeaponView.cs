using UnityEngine;
using System.Collections.Generic;
using static CombatShapes;

public interface IWeaponView : System.IDisposable
{
    Vector3 PositionOffset { get; set; }
    float Size { get; set; }
    float Yaw { get; set; }
    IWeaponMotion Motion { get; set; }
    void ResetFit();
    void Observe(IWeaponObservable weapon);
    Vector3 Muzzle { get; }
    bool TryGetBarrelGuide(out Vector2 origin, out Vector2 vanishingPoint);
    Material Accent { get; }
    void Tick(float dt);
}

/// <summary>Renders the player's animated weapon and arms on a separate camera.</summary>
public sealed class WeaponView : IWeaponView
{
    readonly Camera world, overlay;
    readonly int originalMask;
    readonly Transform root, flash;
    readonly WeaponLayouts layouts;
    readonly Dictionary<WeaponData,AnimatedWeapon> models=new Dictionary<WeaponData,AnimatedWeapon>();
    AnimatedWeapon weaponModel;
    IWeaponObservable weapon;
    readonly System.Func<float> horizontalOffset;
    readonly System.Func<bool> editingWeapon;
    IWeaponMotion motion;
    const float ViewScale=.5f, FlashDuration=.08f;
    float firedAt, flashSide=1;

    // Map the muzzle to its screen position on the world camera.
    public Vector3 Muzzle => weaponModel==null ? world.transform.position :
        world.ViewportToWorldPoint(overlay.WorldToViewportPoint(weaponModel.Muzzle.position));
    public Material Accent { get; }

    /// <summary>Projects the barrel ray into the weapon camera's normalized viewport.</summary>
    public bool TryGetBarrelGuide(out Vector2 origin, out Vector2 vanishingPoint)
    {
        origin=vanishingPoint=default;
        if(weaponModel==null) return false;

        var socket=weaponModel.Muzzle;
        var start=overlay.WorldToViewportPoint(socket.position);
        // A parallel ray through the eye projects to the barrel's vanishing point.
        var end=overlay.WorldToViewportPoint(overlay.transform.position+socket.forward);
        if(start.z<overlay.nearClipPlane || end.z<=0) return false;
        origin=start;
        vanishingPoint=end;
        return true;
    }

    WeaponFit DefaultFit
    {
        get
        {
            var fit=layouts && weapon!=null ? layouts.GetFit(weapon.Data) : WeaponFit.Native;
            return fit.size>0 ? fit : WeaponFit.Native;
        }
    }

    AnimatedWeapon ActiveModel => weaponModel ??
        throw new System.InvalidOperationException("Equip a weapon before overriding its fit.");

    /// <summary>Camera-space offset before Runner's horizontal adjustment and movement sway.</summary>
    public Vector3 PositionOffset
    {
        get => weaponModel?.PositionOverride ?? DefaultFit.offset;
        set => ActiveModel.PositionOverride=value;
    }

    /// <summary>Uniform scale around the grip. A value of 1 uses the original size.</summary>
    public float Size
    {
        get => weaponModel?.SizeOverride ?? DefaultFit.size;
        set
        {
            if(!(value>0) || float.IsInfinity(value))
                throw new System.ArgumentOutOfRangeException(nameof(value), "Size must be positive and finite.");
            ActiveModel.SizeOverride=value;
        }
    }

    /// <summary>Horizontal rotation around the grip in degrees.</summary>
    public float Yaw
    {
        get => weaponModel?.YawOverride ?? DefaultFit.yaw;
        set => ActiveModel.YawOverride=value;
    }

    public IWeaponMotion Motion
    {
        get => motion;
        set => motion=value ?? throw new System.ArgumentNullException(nameof(value));
    }

    /// <summary>Return position, size and yaw to the live layout on the next tick.</summary>
    public void ResetFit()
    {
        if(weaponModel==null) return;
        weaponModel.PositionOverride=null;
        weaponModel.SizeOverride=weaponModel.YawOverride=null;
    }

    static Transform Node(string name, Transform parent)
    {
        var node = new GameObject(name).transform;
        node.gameObject.layer=parent.gameObject.layer;
        node.SetParent(parent,false);
        return node;
    }

    public WeaponView(Camera eye, System.Func<float> horizontalOffset, IWeaponMotion motion,
        WeaponLayouts layouts=null, System.Func<bool> editingWeapon=null)
    {
        Motion=motion;
        this.horizontalOffset=horizontalOffset;
        this.editingWeapon=editingWeapon;
        this.layouts=layouts;
        world=eye;
        originalMask=world.cullingMask;

        overlay=CreateWeaponCamera();
        root=Node("Loadout",overlay.transform);
        Accent=new Material(Resources.Load<Shader>("Signal")) { color=new Color(.92f,.86f,.72f) };
        flash=CreateMuzzleFlash(root,Accent);
    }

    public void Observe(IWeaponObservable next)
    {
        if(weapon==next) return;
        if(weapon!=null) weapon.Fired-=Recoil;
        flash.gameObject.SetActive(false);
        if(weaponModel!=null) weaponModel.Mount.gameObject.SetActive(false);
        weaponModel=null;
        weapon=next;
        if(weapon==null) return;

        var data=weapon.Data;
        if(!models.TryGetValue(data,out weaponModel))
        {
            weaponModel=data.CreateView(Node(data.DisplayName,root));
            models.Add(data,weaponModel);
        }
        overlay.fieldOfView=weaponModel.FieldOfView;
        weaponModel.Mount.gameObject.SetActive(true);
        flash.SetParent(weaponModel.Muzzle,false);
        ApplyWeaponFit();
        weaponModel.Equip(Time.time);
        if(weapon.Reloading) weaponModel.Tick(Time.time,weapon);
        weapon.Fired+=Recoil;
    }

    static int ResolveViewmodelLayer()
    {
        int layer=LayerMask.NameToLayer("Viewmodel");
        if(layer>=0) return layer;

        const int firstUserLayer=8;
        for(int slot=firstUserLayer;slot<32;slot++)
            if(string.IsNullOrEmpty(LayerMask.LayerToName(slot))) return slot;
        throw new System.InvalidOperationException("Assign a Viewmodel layer in Tags and Layers.");
    }

    Camera CreateWeaponCamera()
    {
        int layer=ResolveViewmodelLayer();
        int weaponMask=1<<layer;
        world.cullingMask=originalMask & ~weaponMask;

        var camera=Node("Weapon camera",world.transform).gameObject.AddComponent<Camera>();
        camera.CopyFrom(world);
        camera.clearFlags=CameraClearFlags.Depth;
        camera.cullingMask=weaponMask;
        camera.depth=world.depth+1;
        camera.nearClipPlane=.01f;
        camera.farClipPlane=3;
        camera.useOcclusionCulling=false;
        camera.gameObject.layer=layer;
        return camera;
    }

    static Transform CreateMuzzleFlash(Transform muzzle, Material accent)
    {
        var flash=Node("Flash",muzzle);
        Shape(flash,accent,Vector3.forward*.05f,new Vector3(.092f,.092f,.22f),PrimitiveType.Sphere);
        for(int j=0;j<3;j++)
        {
            var spark=Shape(flash,accent,Vector3.forward*.035f,new Vector3(.196f,.012f,.02f));
            spark.localRotation=Quaternion.Euler(0,0,60*j);
        }
        foreach(var part in flash.GetComponentsInChildren<Renderer>())
            part.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        flash.gameObject.SetActive(false);
        return flash;
    }

    void Recoil()
    {
        // Sample the authored kick before the tracer reads the muzzle position.
        firedAt=Time.time;
        weaponModel.Fire();
        flashSide=-flashSide;
        flash.gameObject.SetActive(true);
    }

    void UpdateFlash()
    {
        if(!flash.gameObject.activeSelf) return;
        float life=(Time.time-firedAt)/FlashDuration;
        if(life>=1) { flash.gameObject.SetActive(false); return; }
        float pulse=life/.20f;
        float width=(1.05f+.68f*pulse*Mathf.Exp(1-pulse))*(1-life);
        float scale=weaponModel.FlashScale;
        flash.localScale=new Vector3(width,width,1.28f*(1-life))*scale;
        flash.localRotation=Quaternion.Euler(0,0,flashSide*(14+45*life));
    }

    void ApplyWeaponFit()
    {
        float size=Size;
        root.localScale=Vector3.one*size;
        // Scale around the grip instead of the eye so the size slider changes framing.
        Vector3 pivot=weaponModel.GripPivot;
        var rotation=Quaternion.Euler(0,Yaw,0);
        root.localPosition=PositionOffset+Vector3.right*(horizontalOffset()-.275f)
            +pivot-rotation*(pivot*size);
        root.localRotation=rotation;
    }

    public void Tick(float dt)
    {
        Motion.Advance(dt);
        if(weaponModel==null) return;
        ApplyWeaponFit();
        // The game clock is stopped here, including a newly selected weapon's draw clip.
        if(editingWeapon?.Invoke()==true)
        {
            weaponModel.ShowReady();
            flash.gameObject.SetActive(false);
            return;
        }
        weaponModel.Tick(Time.time,weapon);
        UpdateFlash();
        root.localPosition+=Motion.Offset*ViewScale;
        root.localRotation*=Quaternion.Euler(Motion.Angles*ViewScale);
    }

    public void Dispose()
    {
        if(weapon!=null) weapon.Fired-=Recoil;
        if(world) world.cullingMask=originalMask;
        if(overlay)
        {
            overlay.enabled=false;
            Object.Destroy(overlay.gameObject);
        }
        foreach(var model in models.Values) model.Dispose();
        Object.Destroy(Accent);
    }
}
