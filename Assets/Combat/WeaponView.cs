using UnityEngine;

public interface IWeaponView : System.IDisposable
{
    Vector3 PositionOffset { get; set; }
    float Size { get; set; }
    float Yaw { get; set; }
    IWeaponMotion Motion { get; set; }
    void ResetFit();
    void Select(WeaponSlot slot);
    Vector3 Muzzle { get; }
    Material Accent { get; }
    void Recoil();
    void Tick(WeaponRack rack,float dt);
}

/// <summary>Renders the player's animated weapon and arms on a separate camera.</summary>
public sealed class WeaponView : IWeaponView
{
    readonly Camera world, overlay;
    readonly int originalMask;
    readonly Transform root, flash;
    readonly WeaponLayouts layouts;
    readonly PistolView pistol;
    readonly ShotgunView shotgun;
    AnimatedWeapon weaponModel;
    WeaponSlot slot;
    readonly System.Func<float> horizontalOffset;
    IWeaponMotion motion;
    const float ViewScale=.5f, FlashDuration=.08f;
    float firedAt, flashSide=1;

    // Map the muzzle to its screen position on the world camera.
    public Vector3 Muzzle => world.ViewportToWorldPoint(overlay.WorldToViewportPoint(weaponModel.Muzzle.position));
    public Material Accent { get; }

    WeaponFit DefaultFit
    {
        get
        {
            var fit=layouts ? layouts.GetFit(slot) : WeaponFit.Native;
            return fit.size>0 ? fit : WeaponFit.Native;
        }
    }

    /// <summary>Camera-space offset before Runner's horizontal adjustment and movement sway.</summary>
    public Vector3 PositionOffset
    {
        get => weaponModel.PositionOverride ?? DefaultFit.offset;
        set => weaponModel.PositionOverride=value;
    }

    /// <summary>Uniform scale around the grip. A value of 1 uses the original size.</summary>
    public float Size
    {
        get => weaponModel.SizeOverride ?? DefaultFit.size;
        set
        {
            if(!(value>0) || float.IsInfinity(value))
                throw new System.ArgumentOutOfRangeException(nameof(value), "Size must be positive and finite.");
            weaponModel.SizeOverride=value;
        }
    }

    /// <summary>Horizontal rotation around the grip in degrees.</summary>
    public float Yaw
    {
        get => weaponModel.YawOverride ?? DefaultFit.yaw;
        set => weaponModel.YawOverride=value;
    }

    public IWeaponMotion Motion
    {
        get => motion;
        set => motion=value ?? throw new System.ArgumentNullException(nameof(value));
    }

    /// <summary>Return position, size and yaw to the live layout on the next tick.</summary>
    public void ResetFit()
    {
        weaponModel.PositionOverride=null;
        weaponModel.SizeOverride=weaponModel.YawOverride=null;
    }

    public static Transform Shape(Transform parent, Material paint, Vector3 pos, Vector3 size,
        PrimitiveType type = PrimitiveType.Cube)
    {
        var part = GameObject.CreatePrimitive(type);
        var collider = part.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        part.layer=parent.gameObject.layer;
        part.transform.SetParent(parent,false);
        part.transform.localPosition = pos;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = paint;
        return part.transform;
    }

    static Transform Node(string name, Transform parent)
    {
        var node = new GameObject(name).transform;
        node.gameObject.layer=parent.gameObject.layer;
        node.SetParent(parent,false);
        return node;
    }

    public WeaponView(Camera eye, System.Func<float> horizontalOffset, IWeaponMotion motion,
        WeaponLayouts layouts=null)
    {
        Motion=motion;
        this.horizontalOffset=horizontalOffset;
        this.layouts=layouts;
        world=eye;
        originalMask=world.cullingMask;

        overlay=CreateWeaponCamera();
        root=Node("Loadout",overlay.transform);
        Accent=new Material(Resources.Load<Shader>("Signal")) { color=new Color(.92f,.86f,.72f) };
        pistol=new PistolView(Node("Revolver",root));
        shotgun=new ShotgunView(Node("Shotgun",root));
        shotgun.Mount.gameObject.SetActive(false);
        weaponModel=pistol;
        flash=CreateMuzzleFlash(weaponModel.Muzzle,Accent);

        ApplyWeaponFit();
        weaponModel.Equip(Time.time);
    }

    public void Select(WeaponSlot next)
    {
        if(slot==next) return;
        flash.gameObject.SetActive(false);
        weaponModel.Mount.gameObject.SetActive(false);
        slot=next;
        weaponModel=slot==WeaponSlot.Shotgun ? shotgun : pistol;
        overlay.fieldOfView=slot==WeaponSlot.Shotgun ? ShotgunView.FieldOfView : PistolView.FieldOfView;
        weaponModel.Mount.gameObject.SetActive(true);
        flash.SetParent(weaponModel.Muzzle,false);
        ApplyWeaponFit();
        weaponModel.Equip(Time.time);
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
        camera.fieldOfView=PistolView.FieldOfView;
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

    public void Recoil()
    {
        // Sample the authored kick before the tracer reads the muzzle position.
        firedAt=Time.time;
        weaponModel.Fire(firedAt);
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
        float scale=slot==WeaponSlot.Shotgun ? .76f : ViewScale;
        flash.localScale=new Vector3(width,width,1.28f*(1-life))*scale;
        flash.localRotation=Quaternion.Euler(0,0,flashSide*(14+45*life));
    }

    void ApplyWeaponFit()
    {
        float size=Size;
        root.localScale=Vector3.one*size;
        // Scale around the grip instead of the eye so the size slider changes framing.
        Vector3 pivot=slot==WeaponSlot.Shotgun
            ? new Vector3(.091f,-.152f,.263f) : new Vector3(.14f,-.09f,.42f);
        var rotation=Quaternion.Euler(0,Yaw,0);
        root.localPosition=PositionOffset+Vector3.right*(horizontalOffset()-.275f)
            +pivot-rotation*(pivot*size);
        root.localRotation=rotation;
    }

    public void Tick(WeaponRack rack,float dt)
    {
        ApplyWeaponFit();
        weaponModel.Tick(Time.time,rack.Reloading,rack.ReloadProgress(Time.time));
        UpdateFlash();
        Motion.Advance(dt);
        root.localPosition+=Motion.Offset*ViewScale;
        root.localRotation*=Quaternion.Euler(Motion.Angles*ViewScale);
    }

    public void Dispose()
    {
        if(world) world.cullingMask=originalMask;
        if(overlay)
        {
            overlay.enabled=false;
            Object.Destroy(overlay.gameObject);
        }
        pistol.Dispose();
        shotgun.Dispose();
        Object.Destroy(Accent);
    }
}
