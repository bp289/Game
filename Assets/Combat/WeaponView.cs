using UnityEngine;
using Gun = WeaponRack.Gun;

public interface IWeaponView : System.IDisposable
{
    Vector3 Muzzle { get; }
    Material Accent { get; }
    Material Paint(Gun gun);
    void Recoil(IShotAnimation shot,float power);
    void Select(Gun next);
    void Tick(WeaponRack rack,float dt);
}

/// <summary>Owns the isolated first-person camera, gloved arms and recoil poses.</summary>
public sealed class WeaponView : IWeaponView
{
    readonly Camera world, overlay;
    readonly int originalMask;
    readonly Transform root;
    readonly Transform[] guns = new Transform[5], tips = new Transform[5];
    readonly Material[] accents = new Material[5];
    readonly Material[] finishes=new Material[5];
    readonly Transform[] support=new Transform[5];
    readonly Transform rotor, cell, drum, hammer;
    readonly Transform[] actions=new Transform[5], flashes=new Transform[5];
    static readonly float[] BoltHeight={0,.136f,.064f,.134f,.064f};
    readonly System.Func<float> horizontalOffset;
    Vector3 Rest => new Vector3(horizontalOffset(),-.135f,.465f);
    float equippedAt;
    const float CatchTime=.655f, DrawDuration=.86f;
    static readonly Vector3 Trigger=new Vector3(0,-.067f,.024f);
    bool catchPending=true;
    readonly IWeaponMotion motion;
    readonly ShotPlayback playback=new ShotPlayback();
    float previousReload;
    bool catching;
    float cylinderAngle;
    int selected;
    public Vector3 Muzzle => tips[selected].position;
    public Material Accent => accents[selected];
    public Material Paint(Gun gun) => accents[(int)gun];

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

    public WeaponView(Camera eye, System.Func<float> horizontalOffset, IWeaponMotion motion)
    {
        // Built-in pipeline: preserve the world colour but start with fresh depth.
        this.motion=motion ?? throw new System.ArgumentNullException(nameof(motion));
        this.horizontalOffset=horizontalOffset;
        equippedAt=Time.time;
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
        root.localPosition=Rest;
        Color[] colours={new Color(1,.2f,.55f),new Color(1,.31f,.09f),new Color(.05f,.91f,1),
            new Color(.85f,.89f,.49f),new Color(.78f,.42f,1)};
        string[] assets={"Sidewinder","Breach","ArcLance","Cyclone","Flux"};
        float[] lengths={.316f,.377f,.494f,.454f,.357f};
        float[] grips={0,.177f,.158f,.123f,.179f};
        float[] bore={.024f,.022f,.021f,.025f,.022f};
        var panel=Resources.Load<Shader>("Nightgrid/Phosphor");
        var signal=Resources.Load<Shader>("Signal");
        for(int i=0;i<guns.Length;i++)
        {
            var gun=guns[i]=Node(WeaponRack.Names[i],root);
            var finish=finishes[i]=new Material(panel);
            finish.SetColor("_Accent",colours[i]);
            accents[i]=new Material(signal){color=colours[i]};
            NightgridModel.Mount(assets[i],gun,finish,Vector3.zero);
            NightgridModel.Mount("CellMeter",gun,finish,new Vector3(0,-.004f,-.117f),.034f);
            if(i>0)
            {
                actions[i]=NightgridModel.Mount("ActionBolt",gun,finish,new Vector3(0,BoltHeight[i],-.009f));
                support[i]=NightgridModel.Mount("RunnerGlove",gun,finish,
                    new Vector3(0,-.012f,grips[i]+.029f),mirrored:true);
            }
            tips[i]=Node("Muzzle",gun);
            tips[i].localPosition=new Vector3(0,bore[i],lengths[i]);
            var flash=flashes[i]=Node("Flash",tips[i]);
            Shape(flash,accents[i],Vector3.forward*.05f,new Vector3(.092f,.092f,.22f),PrimitiveType.Sphere);
            for(int j=0;j<3;j++)
            {
                var spark=Shape(flash,accents[i],Vector3.forward*.035f,new Vector3(.196f,.012f,.02f));
                spark.localRotation=Quaternion.Euler(0,0,60*j);
            }
            foreach(var part in flash.GetComponentsInChildren<Renderer>())
                part.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            flash.gameObject.SetActive(false);
            gun.gameObject.SetActive(i==0);
        }
        NightgridModel.Mount("RunnerGlove",root,finishes[0],new Vector3(0,0,-.006f));
        hammer=NightgridModel.Mount("Hammer",guns[0],finishes[0],new Vector3(0,.039f,-.054f));
        drum=NightgridModel.Mount("SixDrum",guns[0],finishes[0],new Vector3(0,0,.047f));
        rotor=NightgridModel.Mount("Rotor",guns[3],finishes[3],new Vector3(0,.025f,.15f));
        cell=Shape(guns[4],accents[4],new Vector3(0,.039f,.158f),Vector3.one*.078f,PrimitiveType.Sphere);
        cell.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public void Recoil(IShotAnimation shot,float power)
    {
        // Fire() reads Muzzle before the next Tick. Cancel the spin first so the
        // tracer always starts at the firing pose, even halfway through a turn.
        if(equippedAt>=0) FinishDraw();
        motion.Kick(playback.Fire(shot,Time.time,power));
        if(selected==0) cylinderAngle-=60;
        flashes[selected].gameObject.SetActive(true);
    }

    public void Select(Gun next)
    {
        if(selected==(int)next) return;
        FinishDraw();
        flashes[selected].gameObject.SetActive(false);
        guns[selected].localPosition=Vector3.zero;
        guns[selected].localRotation=Quaternion.identity;
        if(selected==0) hammer.localRotation=Quaternion.identity;
        guns[selected].gameObject.SetActive(false);
        selected=(int)next;
        guns[selected].gameObject.SetActive(true);
        playback.Reset();
        previousReload=0;
        catching=true;
        equippedAt=Time.time;
        catchPending=next==Gun.Revolver;
    }

    static float Ease(float time,float a,float b) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,time));

    void FinishDraw()
    {
        equippedAt=-1;
        catchPending=catching=false;
        root.localPosition=Rest;
        root.localRotation=Quaternion.Euler(-2,-10,0);
        guns[0].localPosition=Vector3.zero;
        guns[0].localRotation=Quaternion.identity;
        drum.localPosition=new Vector3(0,0,.047f);
        drum.localRotation=Quaternion.Euler(0,0,cylinderAngle);
    }

    // Integrated trapezoidal speed profile. The second turn carries the momentum
    // of the first, with no pause as the barrel passes through the ready angle.
    static float SpinDegrees(float seconds)
    {
        const float ramp=.19f;
        float u=Mathf.InverseLerp(.075f,CatchTime,seconds);
        float travel=u<ramp ? u*u/(2*ramp) : u>1-ramp ?
            1-ramp-(1-u)*(1-u)/(2*ramp) : u-ramp*.5f;
        return -720*travel/(1-ramp);
    }

    void DrawRevolver(float seconds)
    {
        float lift=Ease(seconds,0,.205f);
        float turn=Ease(seconds,.035f,.21f)-Ease(seconds,.49f,.7f);
        float flick=Ease(seconds,.04f,.16f)-Ease(seconds,.16f,.34f);
        float catchDip=Ease(seconds,.63f,.684f)-Ease(seconds,.684f,.79f);
        float rise=Ease(seconds,.17f,.41f)-Ease(seconds,.41f,.68f);
        float hip=1-lift;
        // Turn the wrist broadside, keeping the moving barrel clear of the camera.
        root.localRotation=Quaternion.Euler(-2+38*hip-13*flick+8*catchDip,
            -10+20*hip-44*turn,-47*hip+12*turn+9*flick-8*catchDip);
        root.localPosition=Rest+new Vector3(.13f*hip-.064f*turn+.014f*catchDip,
            -.36f*hip+.074f*turn+.035f*rise-.033f*catchDip,.09f*turn+.03f*hip);

        // Only the pistol rolls. Keep the index finger on the trigger-guard axis.
        var gun=guns[0];
        var spin=Quaternion.AngleAxis(SpinDegrees(seconds),Vector3.right);
        gun.localRotation=spin;
        gun.localPosition=Trigger-spin*Trigger-Vector3.right*(.034f*turn);
        drum.localRotation=Quaternion.Euler(0,0,cylinderAngle+360*Ease(seconds,.13f,.63f));
        if(catchPending && seconds>=CatchTime)
        {
            catchPending=false;
            motion.Kick(new Vector3(170,-72,-235));
        }
        if(seconds>=DrawDuration) FinishDraw();
    }

    void ApplyAction(ShotPose shot)
    {
        var gun=guns[selected];
        var angle=Quaternion.Euler(shot.GunAngles);
        gun.localRotation=angle;
        gun.localPosition=Trigger-angle*Trigger-Vector3.forward*shot.Slip;
        if(selected==0)
            hammer.localRotation=Quaternion.Euler(shot.Hammer,0,0);
        else
            actions[selected].localPosition=new Vector3(0,BoltHeight[selected],-.009f-shot.Bolt);

        var flash=flashes[selected];
        if(!flash.gameObject.activeSelf) return;
        if(shot.FlashScale.z<=0) { flash.gameObject.SetActive(false); return; }
        flash.localScale=shot.FlashScale;
        flash.localRotation=Quaternion.Euler(0,0,shot.FlashRoll);
    }

    public void Tick(WeaponRack rack,float dt)
    {
        overlay.fieldOfView=world.fieldOfView;
        Pose(rack,dt);
        // Layer the wrist's residual movement on the authored pose, never the aim camera.
        motion.Advance(dt);
        root.localPosition+=motion.Offset;
        root.localRotation*=Quaternion.Euler(motion.Angles);
    }

    void Pose(WeaponRack rack,float dt)
    {
        bool revolver=selected==0;
        if(equippedAt>=0)
        {
            if(rack.Reloading) FinishDraw();
            else if(revolver)
            {
                DrawRevolver(Time.time-equippedAt);
                return;
            }
            else if(Time.time-equippedAt>=.29f) FinishDraw();
            else if(catching && Time.time-equippedAt>=.17f)
            {
                catching=false;
                motion.Kick(new Vector3(115,40,-135));
            }
        }
        ShotPose shot=playback.Sample(Time.time);
        ApplyAction(shot);
        float progress=rack.ReloadProgress(Time.time);
        // Leave room for the last shot. Open, hold, then snap the action closed.
        float lower=Ease(progress,.10f,.34f)-Ease(progress,.76f,.98f);
        float insert=Ease(progress,.23f,.5f)-Ease(progress,.59f,.76f);
        float snap=Ease(progress,.70f,.76f)-Ease(progress,.76f,.86f);
        if(previousReload<.76f && progress>=.76f)
            motion.Kick(new Vector3(152,-70,-210));
        previousReload=progress;

        // Sweep in from the hip, tip past the sight line and catch on the grip.
        float draw=(Time.time-equippedAt)/.29f;
        float holster=1-Ease(draw,0,.6f);
        float catchPose=Ease(draw,.16f,.55f)-Ease(draw,.55f,1);
        const float flourish=.48f;
        Quaternion pose=Quaternion.Euler(
            -2+shot.Angles.x-15*lower-4*snap+51*holster-19*catchPose*flourish,
            -10+shot.Angles.y+13*lower+23*holster-8*catchPose,
            shot.Angles.z+37*lower+flourish*(-64*holster+24*catchPose));
        Vector3 wrist=new Vector3(.025f,-.094f,-.071f);
        Vector3 offset=shot.Offset+new Vector3(-.057f*lower+.16f*holster-.046f*catchPose,
            -.076f*lower+.027f*snap-.29f*holster+.031f*catchPose,
            -.049f*lower+.052f*holster);
        root.localPosition=Rest+offset+Quaternion.Euler(-2,-10,0)*wrist-pose*wrist;
        root.localRotation=pose;
        if(support[selected])
        {
            var hand=support[selected];
            hand.localPosition=new Vector3(-.09f*insert,-.012f-.13f*insert+.002f*motion.Angles.x,hand.localPosition.z);
            hand.localRotation=Quaternion.Euler(12*insert+shot.SupportPitch,0,18*insert+shot.SupportRoll);
        }
        float open=Ease(progress,.22f,.35f)-Ease(progress,.67f,.76f);
        drum.localPosition=new Vector3(-.094f*open,-.014f*open,.047f);
        drum.localRotation=Quaternion.Euler(0,0,cylinderAngle+shot.Cylinder+360*Ease(progress,.33f,.69f));
        rotor.Rotate(0,0,dt*1560*rack.Spin);
        cell.localScale=Vector3.one*(.078f+.066f*rack.Charge-(selected==(int)Gun.Pulse ? shot.CellCompression : 0));
    }

    public void Dispose()
    {
        if(world) world.cullingMask=originalMask;
        if(overlay)
        {
            overlay.enabled=false;
            Object.Destroy(overlay.gameObject);
        }
        foreach(var m in accents) Object.Destroy(m);
        foreach(var m in finishes) Object.Destroy(m);
    }
}
