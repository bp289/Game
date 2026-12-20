using System;
using UnityEngine;
using Gun = WeaponRack.Gun;

/// <summary>Scene-independent regression checks. Runs in the editor without touching Play mode.</summary>
public static class WeaponChecks
{
#if UNITY_EDITOR
    [UnityEditor.MenuItem("Slipway/Check weapons")]
    static void CheckInEditor()
    {
        Run();
        Debug.Log("Weapon checks passed for all five slots.");
    }
#endif

    sealed class TestShot : IShotAnimation
    {
        public ShotPose Sample(float seconds,float power,float side) =>
            new ShotPose { Slip=power*.01f };
    }

    sealed class TestFactory : WeaponFactory
    {
        protected override IShotAnimation CreateShotAnimation(Gun gun) => new TestShot();
        protected override Weapon CreateWeapon(Gun gun) =>
            gun==Gun.Revolver ? new Weapon(1,.1f,.5f,CreateShotAnimation(gun)) : base.CreateWeapon(gun);
    }

    sealed class TestCharacters : CharacterFactory
    {
        public TestCharacters(WeaponFactory weapons) : base(weapons) {}
        protected override IMovement CreateMovement(CharacterController body,Camera view,MovementSettings settings)
            => new Stationary();
    }

    sealed class Stationary : IMovement
    {
        public Locomotion Motion { get; set; }
        public float Height => 0;
        public float Speed => 0;
        public float DashReadyFraction => 1;
        public float Stamina => 1;
        public int Capacity => 1;
        public void Tick(PlayerInput input,float dt) {}
        public void Respawn() {}
        public void AddImpulse(Vector3 impulse) {}
        public void OnContact(Vector3 normal) {}
    }

    static void Check(bool ok,string message)
    {
        if(!ok) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        var characters=new TestCharacters(new TestFactory());
        var a=characters.Create(null,null,default(MovementSettings));
        var b=characters.Create(null,null,default(MovementSettings));
        a.Weapons.Tick(0,.01f,true,true,false);
        Check(a.Weapons.Reloading && b.Weapons.Rounds==1 && !b.Weapons.Reloading,"Independent injected weapons");
        a.Weapons.Tick(.499f,.01f,false,false,false);
        Check(a.Weapons.Reloading,"Factory duration respected");
        a.Weapons.Tick(.5f,.01f,false,false,false);
        Check(!a.Weapons.Reloading && a.Weapons.Rounds==1,"Exact reload deadline");
        foreach(Gun gun in Enum.GetValues(typeof(Gun)))
        {
            b.Weapons.Select((int)gun);
            Check(b.Weapons.ShotAnimation.Sample(.1f,1,1).Slip==.01f,gun+" injected animation");
            CheckGun(gun);
        }
        CheckMovement();
        foreach(int fps in new[]{30,60,120})
        {
            float run=CheckStride(18,fps);
            float boost=CheckStride(36,fps);
            Check(run>.058f && boost>run,"Wide swing at "+fps+" fps");
        }
    }

    static float CheckStride(float speed,int fps)
    {
        var source=new Stationary { Motion=new Locomotion { Grounded=true, LocalVelocity=Vector3.forward*speed } };
        int heard=0;
        var motion=new WeaponMotion(source,(cue,gain)=>{if(cue==MovementCue.Step) heard++;});
        float last=0, min=0, max=0;
        int steps=0;
        for(int frame=0;frame<fps*6;frame++)
        {
            if(frame==fps) heard=0;
            motion.Advance(1f/fps);
            float x=motion.Offset.x;
            if(frame>=fps)
            {
                if((last<0)!=(x<0)) steps++;
                min=Mathf.Min(min,x);
                max=Mathf.Max(max,x);
            }
            last=x;
        }
        Check(steps==12,"Expected 12 footfalls over five seconds at "+speed+" m/s");
        Check(heard==steps,"Boot sounds must follow the stride");
        return max-min;
    }

    static void CheckMovement()
    {
        var source=new Stationary();
        int[] cues=new int[5];
        IWeaponMotion motion=new WeaponMotion(source,(cue,gain)=>cues[(int)cue]++);
        var rack=new WeaponFactory().Create();
        source.Motion=new Locomotion { Grounded=true, Sliding=true, LocalVelocity=Vector3.forward*23 };
        for(int i=0;i<20;i++) motion.Advance(1f/60);
        foreach(Gun gun in Enum.GetValues(typeof(Gun)))
        {
            rack.Select((int)gun);
            motion.Advance(1f/60);
            Check(motion.Angles.z>15 && motion.Offset.x<-.03f,gun+" slide carry");
        }
        source.Motion=new Locomotion { Dashing=true, LocalVelocity=Vector3.forward*42 };
        for(int i=0;i<8;i++) motion.Advance(1f/60);
        Check(motion.Offset.z<-.035f,"Dash tuck");
        source.Motion=new Locomotion { LocalVelocity=Vector3.down*17 };
        for(int i=0;i<30;i++) motion.Advance(1f/60);
        source.Motion=new Locomotion { Grounded=true };
        motion.Advance(1f/30);
        Check(motion.Angles.x>0,"Landing impact");
        Check(cues[(int)MovementCue.Dash]==1 && cues[(int)MovementCue.Land]==1 &&
            cues[(int)MovementCue.Step]==0,"No extra boot hits during slide, dash or flight");
        for(int i=0;i<90;i++) motion.Advance(1f/60);
        Check(motion.Angles.sqrMagnitude<.0001f && motion.Offset.sqrMagnitude<.0001f,"Return to rest");
    }

    static void CheckGun(Gun gun)
    {
        var rack=new WeaponFactory().Create();
        rack.Select((int)gun);
        var animation=rack.ShotAnimation;
        Check(animation.Sample(.025f,1,1).Offset.z<0,gun+" pullback");
        Check(animation.Sample(2,1,1).Angles.sqrMagnitude==0,gun+" settles");
        var playback=new ShotPlayback();
        playback.Fire(animation,0,1);
        var before=playback.Sample(.055f);
        playback.Fire(animation,.055f,1);
        var after=playback.Sample(.055f);
        Check((before.Angles-after.Angles).sqrMagnitude<.00001f &&
              (before.Offset-after.Offset).sqrMagnitude<.00001f,gun+" continuous repeat fire");
        Check(after.FlashScale.z>0,gun+" instant muzzle flash");
        playback.Reset();
        Check(playback.Sample(.06f).Angles.sqrMagnitude==0,gun+" clear on switch");
        int shots=0, starts=0, ends=0;
        rack.Fired+=(g,p)=>shots++;
        rack.ReloadStarted+=()=>starts++;
        rack.ReloadCompleted+=()=>ends++;
        int size=rack.Capacity;
        float time=0;
        Action shoot=()=>{
            time+=2;
            rack.Tick(time,.25f,true,true,false);
            if(gun==Gun.Pulse) rack.Tick(time+=.5f,.01f,false,false,true);
        };
        for(int i=0;i<size;i++) shoot();
        Check(rack.Rounds==0 && rack.Reloading && starts==1 && shots==size,gun+" auto reload");
        rack.Tick(time+.2f,.01f,true,true,false);
        Check(shots==size && rack.Reserve==size && starts==1,gun+" reload lock");
        rack.Select((int)gun+1);
        rack.Select((int)gun);
        Check(!rack.Reloading && rack.Reserve==size,gun+" cancel on swap");
        rack.Tick(time+=.5f,.01f,false,false,false);
        Check(rack.Reloading && starts==2,gun+" resume empty slot");
        rack.Tick(time+=3,.01f,false,false,false);
        Check(rack.Rounds==size && rack.Reserve==0 && ends==1,gun+" refill exactly once");
        for(int i=0;i<size;i++) shoot();
        shoot();
        Check(!rack.Reloading && rack.Rounds==0 && shots==2*size,gun+" no free ammo");
        rack.Collect();
        rack.Tick(time+=.1f,.01f,false,false,false);
        Check(rack.Reloading,gun+" reload after pickup");
        rack.Tick(time+=3,.01f,false,false,false);
        rack.Collect();
        shoot();
        rack.Reload(time);
        rack.Tick(time+=3,.01f,false,false,false);
        Check(rack.Rounds==size && rack.Reserve==size-1,gun+" partial manual reload");
    }
}
