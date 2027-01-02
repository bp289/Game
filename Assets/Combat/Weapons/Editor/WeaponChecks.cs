using System;
using UnityEngine;

/// <summary>Scene-independent regression checks. Runs in the editor without touching Play mode.</summary>
public static class WeaponChecks
{
#if UNITY_EDITOR
    [UnityEditor.MenuItem("maidgame/Check weapons")]
    static void CheckInEditor()
    {
        Run();
        Debug.Log("Revolver, shotgun and movement checks passed.");
    }
#endif

    sealed class TestFactory : WeaponFactory
    {
        readonly WeaponData data;
        public TestFactory(WeaponData data) => this.data=data;
        public override WeaponInventory Create()
        {
            var inventory=new WeaponInventory();
            inventory.AddWeapon(Create(data),0);
            return inventory;
        }
    }

    // The editor tests use an empty layer mask so they never damage the open scene.
    static ShotContext TestAim(ShotEvents events=null,Action<Projectile> launch=null)
    {
        return new ShotContext(null,Vector3.zero,Quaternion.identity,launch ?? IgnoreProjectile,events,0);
    }

    static void IgnoreProjectile(Projectile projectile) {}

    static void Click(Weapon weapon,float now,ShotContext aim)
    {
        weapon.TriggerPressed();
        weapon.TriggerReleased();
        weapon.Tick(now,aim);
    }

    sealed class TestCharacters : CharacterFactory
    {
        public TestCharacters(WeaponFactory weapons) : base(weapons) {}
        protected override IMovement CreateMovement(CharacterController body,Camera view,MovementSettings settings)
            => new Stationary();
    }

    sealed class Stationary : IMovement
    {
        public MovementSettings Settings { get; set; }
        public Locomotion Motion { get; set; }
        public float Height => 0;
        public float Speed => 0;
        public float DashReadyFraction => 1;
        public float Stamina => 1;
        public int Capacity => 1;
        public void Tick(PlayerInput input,float dt) {}
        public void Respawn() {}
        public void AddImpulse(Vector3 impulse) {}
        public void Launch(Vector3 landing, float clearance) {}
        public void OnContact(Vector3 normal) {}
    }

    static void Check(bool ok,string message)
    {
        if(!ok) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        CheckFactory();
        CheckInventory();
        CheckFireTiming();
        CheckRevolver();
        CheckShotgun();
        CheckProjectileLifetime();
        CheckWeaponFeedback();
        CheckReentrancy();
        CheckMovement();
        foreach(int fps in new[]{30,60,120})
        {
            float run=CheckStride(18,fps);
            float boost=CheckStride(36,fps);
            Check(run>.058f && boost>run,"Wide swing at "+fps+" fps");
        }
    }

    static void CheckFactory()
    {
        var data=UnityEngine.Object.Instantiate(Resources.Load<WeaponData>("Weapons/Shotgun"));
        try
        {
            var settings=new UnityEditor.SerializedObject(data);
            settings.FindProperty("capacity").intValue=1;
            settings.FindProperty("drawTime").floatValue=0;
            settings.FindProperty("fireDelay").floatValue=.25f;
            settings.FindProperty("reloadTime").floatValue=.5f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var characters=new TestCharacters(new TestFactory(data));
            var a=characters.Create(null,null,default).Weapons.EquippedWeapon;
            var b=characters.Create(null,null,default).Weapons.EquippedWeapon;
            var aim=TestAim();
            Click(a,0,aim);
            Check(!a.Status.Reloading && b.Status.Rounds==1 && !b.Status.Reloading,"Independent injected weapons");
            Check(a.Status.Rounds==0,"A shot needs no feedback listeners");
            a.Tick(.25f,aim);
            Check(a.Status.Reloading,"Last round settles before reload");
            a.Tick(.749f,aim);
            Check(a.Status.Reloading,"Factory duration respected");
            a.Tick(.75f,aim);
            Check(!a.Status.Reloading && a.Status.Rounds==1,"Exact reload deadline");
        }
        finally { UnityEngine.Object.DestroyImmediate(data); }
    }

    static void CheckInventory()
    {
        var factory=new WeaponFactory();
        var inventory=new WeaponInventory();
        var other=factory.Create();
        var a=factory.Create(other.Weapons[0].Data);
        var b=factory.Create(other.Weapons[1].Data);
        var c=factory.Create(a.Data);
        int adds=0,removals=0,switches=0;
        Weapon last=null;
        inventory.WeaponAdded+=w=>{ adds++; Check(w!=null && inventory.Weapons.Count>0,"Item added"); };
        inventory.WeaponRemoved+=w=>{ removals++; Check(w!=inventory.EquippedWeapon,"Removed item unequipped"); };
        inventory.EquippedWeaponChanged+=(old,current)=>
        {
            Check(old==last && current==inventory.EquippedWeapon,"Correct old and new selections");
            last=current;
            switches++;
        };
        Check(!inventory.Cycle(1,0) && !inventory.CollectAmmo() && !inventory.EquipWeapon(0,0),"Empty inventory");
        Check(inventory.AddWeapon(a,0) && last==a && !inventory.AddWeapon(a,0),"First equip and no duplicates");
        Check(!other.AddWeapon(a,0) && !other.EquipWeapon(a,0),"A weapon has one owner");
        Check(inventory.AddWeapon(b,0) && inventory.AddWeapon(c,0) && adds==3,"Third weapon");
        Check(inventory.Cycle(-1,0) && last==c && inventory.Cycle(1,0) && last==a,"Wrap in both directions");
        Check(inventory.EquipWeapon(1,0) && inventory.CollectAmmo() && b.Status.Reserve==4 &&
            a.Status.Rounds==12 && c.Status.Rounds==12,"Equipped pickup only");
        Check(inventory.RemoveWeapon(a,0) && last==b && switches==4,"Remove inactive item");
        Check(inventory.RemoveWeapon(b,0) && last==c,"Select successor");
        Check(inventory.RemoveWeapon(c,0) && last==null && removals==3 && switches==6,"Last removal");
        Check(!inventory.RemoveWeapon(c,0) && other.AddWeapon(c,0),"Removed item can change owner");
    }

    static void CheckReentrancy()
    {
        var inventory=new WeaponFactory().Create();
        var weapon=inventory.EquippedWeapon;
        int hitscans=0;
        var feedback=new ShotEvents();
        feedback.ShotResolved+=(data,end)=>hitscans++;
        var aim=TestAim(feedback);
        weapon.Status.Fired+=()=>
        {
            Check(!inventory.EquipWeapon(1,0) && !inventory.RemoveWeapon(weapon,0),"Nested switch rejected");
            weapon.Reload(0);
            Click(weapon,1,aim);
        };
        Click(weapon,0,aim);
        Check(hitscans==1 && weapon.Status.Rounds==11 && !weapon.Status.Reloading,"Shot is atomic");
        inventory.EquippedWeaponChanged+=(old,next)=>Check(!inventory.EquipWeapon(old,1),"Nested selection rejected");
        Check(inventory.EquipWeapon(1,1),"Next command is accepted after dispatch");
    }

    static void CheckWeaponFeedback()
    {
        var inventory=new WeaponFactory().Create();
        var gun=inventory.EquippedWeapon;
        gun.SetFireDelay(.5f);
        var status=gun.Status;
        int hitscans=0;
        var feedback=new ShotEvents();
        feedback.ShotResolved+=(data,end)=>
        {
            Check(data.Damage==50 && end==Vector3.forward*160,"Revolver damage and range");
            hitscans++;
        };
        var aim=TestAim(feedback);
        int changes=0,pickups=0;
        status.AmmoChanged+=()=>
        {
            changes++;
            if(changes==1) Check(status.Rounds==11 && status.Remaining(0)==status.Interval,"Cooldown precedes ammo event");
        };
        status.AmmoCollected+=()=>{ pickups++; Check(changes==pickups+1,"Ammo change precedes pickup"); };
        Click(gun,0,aim);
        Check(inventory.CollectAmmo() && pickups==1 && status.Rounds==17,"Immediate pickup");
        inventory.CollectAmmo();
        inventory.CollectAmmo();
        Check(!inventory.CollectAmmo() && pickups==3 && changes==4 && status.Rounds==24,"Full ammo gives no feedback");
        Click(gun,4,aim);
        inventory.EquipWeapon(1,5);
        Check(!inventory.EquipWeapon(1,5),"No duplicate selection");
        Click(gun,6,aim);
        Check(hitscans==2 && changes==5,"Stowed gun cannot fire");
    }

    static void CheckFireTiming()
    {
        var gun=new WeaponFactory().Create().EquippedWeapon;
        var status=gun.Status;
        var aim=TestAim();
        float interval=gun.Data.FireDelay;
        int initial=status.Rounds;
        Check(status.Interval==interval && status.FireProgress(0)==1,"Initial fire settings");
        Click(gun,0,aim);
        gun.SetFireDelay(2);
        if(interval>0)
        {
            Check(Mathf.Approximately(status.FireProgress(interval*.5f),.5f),"Current shot keeps its speed");
            Click(gun,interval*.99f,aim);
            Check(status.Rounds==initial-1,"No shot during recovery");
        }
        Check(status.FireProgress(interval)==1 && status.Remaining(interval)==0,"Settled on deadline");
        Click(gun,interval,aim);
        Check(status.Rounds==initial-2 && status.FireProgress(interval)==0,"Fire on the first settled frame");
        Check(Mathf.Approximately(status.FireProgress(interval+1),.5f),"Two-second shot half complete");
        Click(gun,interval+1.99f,aim);
        Check(status.Rounds==initial-2 && status.FireProgress(interval+2)==1,"Two-second firing gate");
        gun.SetFireDelay(0);
        Click(gun,interval+2,aim);
        Check(status.Rounds==initial-3 && status.FireProgress(interval+2)==1,"Zero delay settles immediately");
    }

    static void CheckRevolver()
    {
        var inventory=new WeaponFactory().Create();
        var gun=inventory.EquippedWeapon;
        var status=gun.Status;
        var aim=TestAim();
        Check(status.Rounds==12 && status.Reserve==0 && status.Capacity==24,"Revolver ammunition");
        Check(!gun.Data.UsesReload && gun.Data.ShotSound,"Revolver settings");
        gun.SetFireDelay(.5f);
        int shots=0,reloads=0,dry=0;
        status.Fired+=()=>shots++;
        status.DryFired+=()=>dry++;
        status.ReloadStarted+=()=>reloads++;
        status.ReloadCompleted+=()=>reloads++;
        status.ReloadCancelled+=()=>reloads++;
        Click(gun,0,aim);
        gun.Reload(.1f);
        gun.TriggerPressed();
        gun.Tick(.49f,aim);
        gun.Tick(.5f,aim);
        gun.TriggerReleased();
        Check(shots==1 && status.Rounds==11,"Cooldown and one shot per press");
        gun.Reload(.5f);
        for(int i=1;i<12;i++) Click(gun,i*.5f,aim);
        Check(shots==12 && status.Rounds==0,"All rounds available at the normal fire rate");
        Click(gun,6,aim);
        Check(shots==12 && dry==1,"No free ammunition");
        Check(inventory.CollectAmmo() && status.Rounds==6,"Pickup replenishes ready rounds");
        Click(gun,6,aim);
        Check(shots==13 && status.Rounds==5 && status.Reserve==0,"Fire immediately after pickup");
        Check(!status.Reloading && reloads==0,"No manual or automatic revolver reloads");
    }

    static void CheckShotgun()
    {
        var inventory=new WeaponFactory().Create();
        var revolver=inventory.EquippedWeapon;
        int pellets=0;
        var aim=TestAim(launch:round=>
        {
            if(pellets%12==0) Check(round.Direction==Vector3.forward,"First pellet stays on the crosshair");
            Check(Mathf.Abs(round.Direction.magnitude-1)<.001f && round.Data.Damage==22 &&
                round.Data.Range==85 && round.Speed==105,"Pellet ballistics");
            pellets++;
        });
        Click(revolver,0,aim);
        inventory.EquipWeapon(1,1);
        var gun=inventory.EquippedWeapon;
        var status=gun.Status;
        int starts=0,ends=0,cancels=0;
        status.ReloadStarted+=()=>{ starts++; Check(status.Reloading,"Reload starts immediately"); };
        status.ReloadCompleted+=()=>{ ends++; Check(!status.Reloading && status.Rounds==2,"Refill precedes completion"); };
        status.ReloadCancelled+=()=>{ cancels++; Check(!status.Reloading,"Reload cancelled immediately"); };
        Check(status.Capacity==2 && status.Rounds==2 && status.Reserve==2,"Double barrel ammunition");
        Check(gun.Data.ShotSound && gun.Data.ReloadSound && status.Interval==.55f,"Shotgun settings");
        Click(gun,1,aim);
        Check(status.Rounds==2,"Wait for the support hand on deploy");
        Click(gun,2,aim);
        Click(gun,2.15f,aim);
        Check(status.Rounds==1 && pellets==12,"One shell per shot and independent shotgun cooldown");
        Click(gun,2.6f,aim);
        Check(status.Rounds==0 && !status.Reloading && pellets==24,"Finish the last recoil before opening");
        gun.Tick(3.2f,aim);
        Check(status.Reloading,"Reload the empty shotgun");
        inventory.EquipWeapon(revolver,3.3f);
        Check(!status.Reloading && cancels==1 && revolver.Status.Rounds==11,"Cancel on switch and retain revolver ammo");
        inventory.EquipWeapon(gun,4);
        gun.Tick(4.5f,aim);
        Check(status.Reloading && status.Rounds==0 && status.Reserve==2,"Resume without losing shells");
        gun.Tick(6.4f,aim);
        Check(!status.Reloading && status.Rounds==2 && status.Reserve==0,"Load both chambers");
        inventory.CollectAmmo();
        Click(gun,7,aim);
        gun.Reload(7.05f);
        Check(!status.Reloading,"Manual reload waits for recoil");
        gun.Tick(7.6f,aim);
        Check(status.Reloading,"Queued manual reload starts when settled");
        gun.Tick(9.5f,aim);
        Check(status.Rounds==2 && status.Reserve==1 && starts==3 && ends==2,"Top up only the missing shell");
    }

    static void CheckProjectileLifetime()
    {
        var inventory=new WeaponFactory().Create();
        inventory.EquipWeapon(1,0);
        var shotgun=inventory.EquippedWeapon;
        var rounds=new System.Collections.Generic.List<Projectile>();
        var feedback=new ShotEvents();
        int launched=0,impacts=0;
        feedback.ProjectileLaunched+=round=>Check(rounds[launched++]==round,"Spawn precedes presentation");
        feedback.ImpactOccurred+=(data,hit)=>impacts++;
        var aim=new ShotContext(null,Vector3.one,Quaternion.Euler(0,90,0),rounds.Add,feedback,0);
        Click(shotgun,1,aim);
        Check(launched==12 && rounds.Count==12,"One projectile per pellet");
        Check(inventory.EquipWeapon(0,1) && inventory.RemoveWeapon(shotgun,1),"Remove the firing weapon");
        var first=rounds[0];
        Check(first.Origin==Vector3.one && first.Direction==Vector3.right &&
            first.Data==shotgun.Data,"Projectiles retain original aim and weapon");
        first.Tick(.1f);
        Check(!first.Finished && Mathf.Approximately(first.Distance,10.5f),"Flight continues after removal");
        first.Tick(1f);
        Check(first.Finished && first.Distance==85 && impacts==0,"End at maximum range without a false hit");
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
