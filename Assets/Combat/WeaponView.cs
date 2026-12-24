using UnityEngine;

public interface IWeaponView : System.IDisposable
{
    Vector3 Muzzle { get; }
    Material Accent { get; }
    void Recoil();
    void Tick(WeaponRack rack,float dt);
}

/// <summary>Renders the player's animated pistol and arms on a separate camera.</summary>
public sealed class WeaponView : IWeaponView
{
    readonly Camera world, overlay;
    readonly int originalMask;
    readonly Transform root, flash;
    readonly WeaponLayouts layouts;
    readonly PistolView pistol;
    readonly System.Func<float> horizontalOffset;
    readonly IWeaponMotion motion;
    const float ViewScale=.5f, FlashDuration=.08f;
    float firedAt, flashSide=1;

    // Map the muzzle to its screen position on the world camera.
    public Vector3 Muzzle => world.ViewportToWorldPoint(overlay.WorldToViewportPoint(pistol.Muzzle.position));
    public Material Accent { get; }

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
        // Built-in pipeline: preserve the world colour but start with fresh depth.
        this.motion=motion ?? throw new System.ArgumentNullException(nameof(motion));
        this.horizontalOffset=horizontalOffset;
        this.layouts=layouts;
        world=eye;
        originalMask=world.cullingMask;
        int layer=LayerMask.NameToLayer("Viewmodel");
        // An open editor can keep the old TagManager names through a script reload.
        // An unnamed user layer still works as a camera mask. Prefer our reserved slot 8.
        for(int slot=8;layer<0 && slot<32;slot++)
            if(string.IsNullOrEmpty(LayerMask.LayerToName(slot))) layer=slot;
        if(layer<0) throw new System.InvalidOperationException("Assign a Viewmodel layer in Tags and Layers.");
        world.cullingMask=originalMask & ~(1<<layer);
        overlay=Node("Weapon camera",world.transform).gameObject.AddComponent<Camera>();
        overlay.CopyFrom(world);
        overlay.clearFlags=CameraClearFlags.Depth;
        overlay.cullingMask=1<<layer;
        overlay.depth=world.depth+1;
        overlay.nearClipPlane=.01f;
        overlay.farClipPlane=3;
        overlay.useOcclusionCulling=false;
        overlay.gameObject.layer=layer;
        root=Node("Loadout",overlay.transform);
        overlay.fieldOfView=PistolView.FieldOfView;
        Accent=new Material(Resources.Load<Shader>("Signal")) { color=new Color(.92f,.86f,.72f) };
        pistol=new PistolView(Node("REVOLVER",root));
        flash=Node("Flash",pistol.Muzzle);
        Shape(flash,Accent,Vector3.forward*.05f,new Vector3(.092f,.092f,.22f),PrimitiveType.Sphere);
        for(int j=0;j<3;j++)
        {
            var spark=Shape(flash,Accent,Vector3.forward*.035f,new Vector3(.196f,.012f,.02f));
            spark.localRotation=Quaternion.Euler(0,0,60*j);
        }
        foreach(var part in flash.GetComponentsInChildren<Renderer>())
            part.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        flash.gameObject.SetActive(false);
        FitPistol();
        pistol.Equip(Time.time);
    }

    public void Recoil()
    {
        // Sample the authored kick before the tracer reads the muzzle position.
        firedAt=Time.time;
        pistol.Fire(firedAt);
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
        flash.localScale=new Vector3(width,width,1.28f*(1-life))*ViewScale;
        flash.localRotation=Quaternion.Euler(0,0,flashSide*(14+45*life));
    }

    void FitPistol()
    {
        var fit=layouts ? layouts.revolver : WeaponFit.Native;
        if(fit.size<=0) fit=WeaponFit.Native;
        root.localScale=Vector3.one*fit.size;
        // Scale around the grip instead of the eye so the size slider changes framing.
        Vector3 pivot=new Vector3(.14f,-.09f,.42f);
        var rotation=Quaternion.Euler(0,fit.yaw,0);
        root.localPosition=fit.offset+Vector3.right*(horizontalOffset()-.275f)
            +pivot-rotation*(pivot*fit.size);
        root.localRotation=rotation;
    }

    public void Tick(WeaponRack rack,float dt)
    {
        FitPistol();
        pistol.Tick(Time.time,rack.Reloading,rack.ReloadProgress(Time.time));
        UpdateFlash();
        motion.Advance(dt);
        root.localPosition+=motion.Offset*ViewScale;
        root.localRotation*=Quaternion.Euler(motion.Angles*ViewScale);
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
        Object.Destroy(Accent);
    }
}
