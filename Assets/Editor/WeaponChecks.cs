using System;
using UnityEngine;

/// <summary>Scene-independent regression checks. Runs in the editor without touching Play mode.</summary>
public static class WeaponChecks
{
#if UNITY_EDITOR
    [UnityEditor.MenuItem("Slipway/Check weapons")]
    static void CheckInEditor()
    {
        Run();
        Debug.Log("Revolver, shotgun and movement checks passed.");
    }
#endif

    sealed class TestFactory : WeaponFactory
    {
        protected override Weapon CreateWeapon() => new Weapon(1,.2f,.5f);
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
        a.Weapons.Tick(0,true);
        Check(a.Weapons.Reloading && b.Weapons.Rounds==1 && !b.Weapons.Reloading,"Independent injected weapons");
        a.Weapons.Tick(.499f,false);
        Check(a.Weapons.Reloading,"Factory duration respected");
        a.Weapons.Tick(.5f,false);
        Check(!a.Weapons.Reloading && a.Weapons.Rounds==1,"Exact reload deadline");
        CheckRevolver();
        CheckShotgun();
        CheckMovement();
        foreach(int fps in new[]{30,60,120})
        {
            float run=CheckStride(18,fps);
            float boost=CheckStride(36,fps);
            Check(run>.058f && boost>run,"Wide swing at "+fps+" fps");
        }
    }

    static void CheckRevolver()
    {
        var rack=new WeaponFactory().Create();
        Check(rack.Rounds==6 && rack.Reserve==6 && rack.Capacity==6,"Revolver ammunition");
        Check(rack.Equipped.Interval==.23f && rack.Equipped.ReloadTime==1.15f,"Revolver timing");
        int shots=0, starts=0, ends=0;
        rack.Fired+=()=>shots++;
        rack.ReloadStarted+=()=>starts++;
        rack.ReloadCompleted+=()=>ends++;
        rack.Tick(0,true);
        rack.Tick(.22f,true);
        rack.Tick(.23f,false);
        Check(shots==1 && rack.Rounds==5,"Cooldown and one shot per press");
        rack.Tick(.23f,true);
        Check(shots==2,"Fire at the cooldown deadline");
        for(int i=1;i<=4;i++) rack.Tick(i,true);
        Check(rack.Rounds==0 && rack.Reloading && starts==1 && shots==6,"Automatic reload");
        rack.Tick(5,true);
        Check(shots==6 && rack.Reserve==6 && starts==1,"Reload lock");
        rack.CancelAction();
        Check(!rack.Reloading && rack.Reserve==6,"Cancel without consuming ammunition");
        rack.Tick(6,false);
        Check(rack.Reloading && starts==2,"Resume empty reload");
        rack.Tick(8,false);
        Check(rack.Rounds==6 && rack.Reserve==0 && ends==1,"Refill exactly once");
        for(int i=9;i<=15;i++) rack.Tick(i,true);
        Check(!rack.Reloading && rack.Rounds==0 && shots==12,"No free ammunition");
        rack.Collect();
        rack.Tick(16,false);
        Check(rack.Reloading,"Reload after pickup");
        rack.Tick(18,false);
        rack.Collect();
        rack.Tick(19,true);
        rack.Reload(19);
        rack.Tick(21,false);
        Check(rack.Rounds==6 && rack.Reserve==5,"Partial manual reload");
        for(int i=0;i<3;i++) rack.Collect();
        Check(rack.Reserve==18 && !rack.Collect(),"Leave pickups when reserve is full");
    }

    static void CheckShotgun()
    {
        var rack=new WeaponFactory().Create();
        rack.Tick(0,true);
        rack.Select(WeaponSlot.Shotgun,1);
        Check(rack.Capacity==2 && rack.Rounds==2 && rack.Reserve==2,"Double barrel ammunition");
        rack.Tick(1,true);
        Check(rack.Rounds==2,"Wait for the support hand on deploy");
        rack.Tick(2,true);
        rack.Tick(2.15f,true);
        Check(rack.Rounds==1,"One shell per shot and independent shotgun cooldown");
        rack.Tick(2.6f,true);
        Check(rack.Rounds==0 && !rack.Reloading,"Finish the last recoil before opening");
        rack.Tick(3.2f,false);
        Check(rack.Reloading,"Reload the empty shotgun");
        rack.Select(WeaponSlot.Revolver,3.3f);
        Check(!rack.Reloading && rack.Rounds==5 && rack.Reserve==6,"Retain revolver ammo");
        rack.Select(WeaponSlot.Shotgun,4);
        rack.Tick(4.5f,false);
        Check(rack.Reloading && rack.Rounds==0 && rack.Reserve==2,"Resume without losing shells");
        rack.Tick(6.4f,false);
        Check(!rack.Reloading && rack.Rounds==2 && rack.Reserve==0,"Load both chambers");
        rack.Collect();
        rack.Tick(7,true);
        rack.Reload(7.05f);
        rack.Tick(7.6f,false);
        rack.Tick(9.5f,false);
        Check(rack.Rounds==2 && rack.Reserve==1,"Top up only the missing shell");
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
        source.Motion=new Locomotion { Grounded=true, Sliding=true, LocalVelocity=Vector3.forward*23 };
        for(int i=0;i<20;i++) motion.Advance(1f/60);
        Check(motion.Angles.z>15 && motion.Offset.x<-.03f,"Slide carry");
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
}
