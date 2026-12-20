using System.Collections.Generic;
using UnityEngine;
using Gun = WeaponRack.Gun;

/// <summary>Translates weapon shots into yard impacts, projectiles and temporary effects.</summary>
public sealed class PlayerWeapons : MonoBehaviour
{
    class Target
    {
        public Transform root;
        public Vector3 home, velocity;
        public float health = 100, returnAt, flash;
    }

    class Rocket
    {
        public Transform model;
        public Vector3 direction;
        public float expires;
    }

    readonly Dictionary<Collider, Target> targets = new Dictionary<Collider, Target>();
    readonly List<Rocket> rockets = new List<Rocket>();
    Camera eye;
    AudioSource sound;
    readonly AudioClip[] shots=new AudioClip[5];
    AudioClip latch,seat,pickup,blast;
    readonly AudioClip[] miniBurst=new AudioClip[3];
    int burstIndex;
    WeaponRack rack;
    IWeaponView view;
    System.Func<IWeaponView> createView;
    Transform yard;
    Material rim, caseFinish;
    readonly List<Transform> packs=new List<Transform>();
    float pickupUntil;
    float hitUntil;
    int kills;
    bool focused;

    // AddComponent invokes OnEnable before Runner can supply dependencies.
    public void Initialize(Camera camera,WeaponRack weapons,System.Func<IWeaponView> create)
    {
        if(view!=null) return;
        eye=camera;
        rack=weapons;
        createView=create;
        if(isActiveAndEnabled) Bind();
    }

    void OnEnable()
    {
        if(createView!=null && view==null) Bind();
    }

    void Bind()
    {
        try
        {
            view=createView();
            view.Select(rack.Current);
        }
        catch
        {
            // Stop frame callbacks if setup failed and preserve the original error.
            enabled=false;
            throw;
        }
        yard=new GameObject("Practice targets and effects").transform;
        sound=yard.gameObject.AddComponent<AudioSource>();
        for(int i=0;i<shots.Length;i++)
            shots[i]=Resources.Load<AudioClip>("Sound/"+(Gun)i);
        miniBurst[0]=shots[(int)Gun.Mini];
        miniBurst[1]=Resources.Load<AudioClip>("Sound/MiniB");
        miniBurst[2]=Resources.Load<AudioClip>("Sound/MiniC");
        latch=Resources.Load<AudioClip>("Sound/Latch");
        seat=Resources.Load<AudioClip>("Sound/Seat");
        rack.Fired+=Fire;
        rack.ReloadStarted+=PlayLatch;
        rack.ReloadCompleted+=PlayCatch;
        pickup=Resources.Load<AudioClip>("Sound/Pickup");
        blast=Resources.Load<AudioClip>("Sound/Blast");
        rim=new Material(Resources.Load<Shader>("Signal")) {color=new Color(.09f,.14f,.21f)};
        PlaceTarget(-4.3f,1.65f,-9);
        PlaceTarget(4.3f,1.65f,-5);
        PlaceTarget(-4.3f,1.65f,4);
        PlaceTarget(5,2.7f,12);
        PlaceTarget(7.3f,2.7f,12);
        PlaceTarget(0,1.65f,24);
        caseFinish=new Material(Resources.Load<Shader>("Nightgrid/Phosphor"));
        foreach(var position in new[]{new Vector3(0,.48f,-14),new Vector3(-6,.48f,-1),
            new Vector3(6,.48f,7),new Vector3(-10,6.08f,12),new Vector3(0,.48f,23),
            new Vector3(0,.48f,36)})
            packs.Add(NightgridModel.Mount("AmmoCase",yard,caseFinish,position,.552f));
    }

    void PlayCatch() => sound.PlayOneShot(seat,.32f);
    void PlayLatch() => sound.PlayOneShot(latch,.29f);

    // Triggers can be hit from either side without blocking a movement route.
    void PlaceTarget(float x,float y,float z)
    {
        var root=new GameObject("Practice plate").transform;
        root.SetParent(yard,false);
        root.position=new Vector3(x,y,z);
        var trigger=root.gameObject.AddComponent<BoxCollider>();
        trigger.size=new Vector3(1.5f,1.5f,.22f);
        trigger.isTrigger=true;
        targets.Add(trigger,new Target{root=root,home=root.position});
        for(int i=0;i<4;i++)
        {
            float width=1.5f-i*.39f;
            var ring=WeaponView.Shape(root,i%2==0?rim:view.Paint(Gun.Rocket),Vector3.zero,
                new Vector3(width,.05f+i*.015f,width),PrimitiveType.Cylinder);
            ring.localRotation=Quaternion.Euler(90,0,0);
        }
    }

    void LateUpdate()
    {
        if(view==null) return;
        float dt=Time.deltaTime;
        UpdateTargets();
        MoveRockets(dt);
        bool locked=Cursor.lockState==CursorLockMode.Locked && Application.isFocused;
        if(!locked || Input.GetKeyDown(KeyCode.Backspace))
        {
            rack.CancelAction();
            view.Tick(rack,0);
            focused=false;
            return;
        }
        for(int i=0;i<rack.Count;i++)
            if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) rack.Select(i);
        float wheel=Input.mouseScrollDelta.y;
        if(wheel!=0) rack.Select((int)rack.Current+(wheel>0?1:-1));
        CollectAmmo();
        view.Select(rack.Current);
        if(Input.GetKeyDown(KeyCode.R)) rack.Reload(Time.time);
        if(focused) rack.Tick(Time.time,dt,Input.GetMouseButtonDown(0),Input.GetMouseButton(0),Input.GetMouseButtonUp(0));
        view.Tick(rack,dt);
        focused=true;
    }

    void CollectAmmo()
    {
        Vector3 centre=transform.position+Vector3.up*.78f;
        foreach(var pack in packs)
        {
            if(!pack.gameObject.activeSelf) continue;
            pack.Rotate(0,55*Time.deltaTime,0);
            if((pack.position-centre).sqrMagnitude>1.45f*1.45f || !rack.Collect()) continue;
            pack.gameObject.SetActive(false);
            sound.PlayOneShot(pickup,.32f);
            pickupUntil=Time.time+1.25f;
            StartCoroutine(Restock(pack));
        }
    }

    System.Collections.IEnumerator Restock(Transform pack)
    {
        yield return new WaitForSeconds(12);
        if(pack) pack.gameObject.SetActive(true);
    }

    void UpdateTargets()
    {
        foreach(var target in targets.Values)
        {
            if(!target.root.gameObject.activeSelf && Time.time>=target.returnAt)
            {
                target.health=100;
                target.root.position=target.home;
                target.velocity=Vector3.zero;
                target.root.gameObject.SetActive(true);
            }
            // Suspended plates recoil and settle back onto their mounts.
            target.root.position=Vector3.SmoothDamp(target.root.position,target.home,ref target.velocity,.32f);
            target.root.localScale=Vector3.one*(Time.time<target.flash?1.14f:1f);
        }
    }

    void Damage(Target target,float amount)
    {
        if(target.health<=0) return;
        hitUntil=target.flash=Time.time+.105f;
        target.health-=amount;
        if(target.health>0) return;
        kills++;
        target.returnAt=Time.time+2.25f;
        target.root.gameObject.SetActive(false);
    }

    void Beam(Vector3 start,Vector3 end,float width,Material material,float lifetime)
    {
        Vector3 delta=end-start;
        if(delta.sqrMagnitude<.0001f) return;
        var line=WeaponView.Shape(yard,material,(start+end)*.5f,new Vector3(width,width,delta.magnitude));
        line.rotation=Quaternion.LookRotation(delta);
        Destroy(line.gameObject,lifetime);
    }

    void Flash(Vector3 pos,float size,Material paint,float duration)
    {
        var orb=WeaponView.Shape(yard,paint,pos,Vector3.one*size,PrimitiveType.Sphere);
        Destroy(orb.gameObject,duration);
    }

    // Scan along the crosshair, ignoring the shooter, and stop at the first solid surface.
    bool Trace(Vector3 origin,Vector3 direction,float range,out RaycastHit hit)
    {
        hit=default;
        bool found=false;
        foreach(var candidate in Physics.RaycastAll(origin,direction,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
        {
            if(candidate.transform.IsChildOf(transform) || candidate.distance>range) continue;
            if(candidate.collider.isTrigger && !targets.ContainsKey(candidate.collider)) continue;
            hit=candidate;
            range=hit.distance;
            found=true;
        }
        return found;
    }

    void Fire(Gun gun,float power)
    {
        Vector3 origin=eye.transform.position, direction=eye.transform.forward;
        Material paint=view.Accent;
        view.Recoil(rack.ShotAnimation,power);
        if(gun==Gun.Mini)
        {
            sound.PlayOneShot(miniBurst[burstIndex],.23f);
            burstIndex=(burstIndex+1)%miniBurst.Length;
        }
        else sound.PlayOneShot(shots[(int)gun],.46f);
        if(gun==Gun.Rocket)
        {
            var model=WeaponView.Shape(yard,paint,origin,new Vector3(.15f,.15f,.48f),PrimitiveType.Sphere);
            // Hide the projectile until it clears the camera near plane.
            model.GetComponent<Renderer>().enabled=false;
            model.rotation=Quaternion.LookRotation(direction);
            rockets.Add(new Rocket{model=model,direction=direction,expires=Time.time+4});
            return;
        }
        float damage=gun==Gun.Rail?150:gun==Gun.Mini?11:gun==Gun.Pulse?22+128*power:50;
        float width=gun==Gun.Rail?.085f:gun==Gun.Pulse?.03f+.16f*power:.016f;
        Vector3 end=origin+direction*160;
        if(Trace(origin,direction,160,out var hit))
        {
            end=hit.point;
            if(targets.TryGetValue(hit.collider,out var target)) Damage(target,damage);
            Flash(end,width*3+.1f,paint,.08f);
        }
        Beam(view.Muzzle,end,width,paint,gun==Gun.Rail?.16f:.055f);
    }

    /// <summary>Sweep the entire distance travelled this frame to prevent tunnelling through thin plates.</summary>
    void MoveRockets(float dt)
    {
        for(int i=rockets.Count-1;i>=0;i--)
        {
            var rocket=rockets[i];
            Vector3 start=rocket.model.position;
            float step=32*dt;
            if(Trace(start,rocket.direction,step,out var hit))
            {
                Explode(hit.point);
            }
            else if(Time.time<rocket.expires)
            {
                rocket.model.position+=rocket.direction*step;
                if(Vector3.Distance(rocket.model.position,eye.transform.position)>.65f)
                {
                    rocket.model.GetComponent<Renderer>().enabled=true;
                    if(Vector3.Distance(start,eye.transform.position)>.65f)
                        Beam(start,rocket.model.position,.045f,view.Paint(Gun.Rocket),.085f);
                }
                continue;
            }
            Destroy(rocket.model.gameObject);
            rockets.RemoveAt(i);
        }
    }

    const float BlastRadius=7f;

    void Explode(Vector3 point)
    {
        float distance=Vector3.Distance(eye.transform.position,point);
        sound.PlayOneShot(blast,.6f/(1+.075f*distance));
        Flash(point,3.2f,view.Paint(Gun.Rocket),.16f);
        var pushed=new HashSet<Rigidbody>();
        foreach(var collider in Physics.OverlapSphere(point,BlastRadius,Physics.AllLayers,QueryTriggerInteraction.Collide))
        {
            var body=collider.attachedRigidbody;
            if(body && !body.isKinematic && pushed.Add(body))
                body.AddExplosionForce(24f,point,BlastRadius,.6f,ForceMode.Impulse);

            Vector3 offset=collider.bounds.center-point;
            float strength=Mathf.Clamp01(1-offset.magnitude/BlastRadius);
            if(strength<=0) continue;
            Vector3 impulse=(offset+Vector3.up*.6f).normalized*(20f*strength);
            if(collider is CharacterController && collider.TryGetComponent<Runner>(out var runner))
                runner.AddImpulse(impulse);
            if(targets.TryGetValue(collider,out var target))
            {
                target.velocity+=impulse;
                Damage(target,Mathf.Min(125f,180f*strength));
            }
        }
    }

    void OnGUI()
    {
        if(view!=null) WeaponHud.Draw(rack,hitUntil,kills,view.Accent.color,pickupUntil);
    }

    void OnDisable()
    {
        if(rack!=null)
        {
            rack.Fired-=Fire;
            rack.ReloadStarted-=PlayLatch;
            rack.ReloadCompleted-=PlayCatch;
            rack.CancelAction();
        }
        focused=false;
        StopAllCoroutines();
        packs.Clear();
        if(caseFinish) Destroy(caseFinish);
        targets.Clear();
        rockets.Clear();
        if(yard) Destroy(yard.gameObject);
        if(rim) Destroy(rim);
        view?.Dispose();
        view=null;
    }
}
