using System.Collections.Generic;
using UnityEngine;

/// <summary>Translates revolver shots into yard impacts and temporary effects.</summary>
public sealed class PlayerWeapons : MonoBehaviour
{
    class Target
    {
        public Transform root;
        public Vector3 home, velocity;
        public float health = 100, returnAt, flash;
    }

    readonly Dictionary<Collider, Target> targets = new Dictionary<Collider, Target>();
    RaycastHit[] hits=new RaycastHit[16];
    Camera eye;
    AudioSource sound;
    AudioClip shot, pickup;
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
        }
        catch
        {
            // Stop frame callbacks if setup failed and preserve the original error.
            enabled=false;
            throw;
        }
        yard=new GameObject("Practice targets and effects").transform;
        sound=yard.gameObject.AddComponent<AudioSource>();
        shot=Resources.Load<AudioClip>("Sound/Revolver");
        rack.Fired+=Fire;
        pickup=Resources.Load<AudioClip>("Sound/Pickup");
        rim=new Material(Resources.Load<Shader>("Signal")) {color=new Color(.25f,.04f,.058f)};
        PlaceTarget(-4.3f,1.65f,-9);
        PlaceTarget(4.3f,1.65f,-5);
        PlaceTarget(-4.3f,1.65f,4);
        PlaceTarget(5,2.7f,12);
        PlaceTarget(7.3f,2.7f,12);
        PlaceTarget(0,1.65f,24);
        caseFinish=new Material(Resources.Load<Shader>("HunterMetal"));
        foreach(var position in new[]{new Vector3(0,.48f,-14),new Vector3(-6,.48f,-1),
            new Vector3(6,.48f,7),new Vector3(-10,6.08f,12),new Vector3(0,.48f,23),
            new Vector3(0,.48f,36)})
            packs.Add(NightgridModel.Mount("Placeholders/Ammo",yard,caseFinish,position,.552f));
    }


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
            var ring=WeaponView.Shape(root,i%2==0?rim:view.Accent,Vector3.zero,
                new Vector3(width,.05f+i*.015f,width),PrimitiveType.Cylinder);
            ring.localRotation=Quaternion.Euler(90,0,0);
        }
    }

    void LateUpdate()
    {
        if(view==null) return;
        float dt=Time.deltaTime;
        UpdateTargets();
        bool locked=Cursor.lockState==CursorLockMode.Locked && Application.isFocused;
        if(!locked || Input.GetKeyDown(KeyCode.Backspace))
        {
            rack.CancelAction();
            view.Tick(rack,0);
            focused=false;
            return;
        }
        CollectAmmo();
        if(Input.GetKeyDown(KeyCode.R)) rack.Reload(Time.time);
        if(focused) rack.Tick(Time.time,Input.GetMouseButtonDown(0));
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

    void Damage(Target target,float amount,Vector3 direction=default)
    {
        if(target.health<=0) return;
        hitUntil=target.flash=Time.time+.105f;
        // Give the suspended plate a short kick.
        target.velocity=Vector3.ClampMagnitude(target.velocity+direction*(amount*.082f),18f);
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
        // A full buffer may omit the closest collider. Grow and retry on crowded paths.
        int count;
        while((count=Physics.RaycastNonAlloc(origin,direction,hits,range,Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide))==hits.Length)
            System.Array.Resize(ref hits,hits.Length*2);
        for(int i=0;i<count;i++)
        {
            var candidate=hits[i];
            if(candidate.transform.IsChildOf(transform) || candidate.distance>range) continue;
            if(candidate.collider.isTrigger && !targets.ContainsKey(candidate.collider)) continue;
            hit=candidate;
            range=hit.distance;
            found=true;
        }
        return found;
    }

    void Fire()
    {
        Vector3 origin=eye.transform.position, direction=eye.transform.forward;
        Material paint=view.Accent;
        view.Recoil();
        sound.PlayOneShot(shot,.46f);
        const float damage=50, width=.022f;
        Vector3 end=origin+direction*160;
        if(Trace(origin,direction,160,out var hit))
        {
            end=hit.point;
            if(targets.TryGetValue(hit.collider,out var target)) Damage(target,damage,direction);
            Flash(end,width*5+.12f,paint,.075f);
        }
        Beam(view.Muzzle,end,width,paint,.035f);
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
            rack.CancelAction();
        }
        focused=false;
        StopAllCoroutines();
        packs.Clear();
        if(caseFinish) Destroy(caseFinish);
        targets.Clear();
        if(yard) Destroy(yard.gameObject);
        if(rim) Destroy(rim);
        view?.Dispose();
        view=null;
    }
}
