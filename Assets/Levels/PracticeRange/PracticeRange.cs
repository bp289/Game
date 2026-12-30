using System.Collections.Generic;
using UnityEngine;
using static CombatShapes;

/// <summary>Optional scene component. Owns the practice plates, score and ammo crates in this yard.</summary>
// Process crates after weapon selection in Update and before firing in LateUpdate.
[DefaultExecutionOrder(20)]
public sealed class PracticeRange : MonoBehaviour
{
    public Runner player;
    public int BrokenPlates { get; private set; }

    class AmmoPack
    {
        public Transform root;
        public float restockAt;
    }

    readonly List<PracticeTarget> targets=new List<PracticeTarget>();
    readonly List<AmmoPack> packs=new List<AmmoPack>();
    Transform props;
    Material accent, rim, caseFinish;
    PlayerCombat combat;

    void Awake()
    {
        props=new GameObject("Practice targets and crates").transform;
        props.SetParent(transform,false);
        var signal=Resources.Load<Shader>("Signal");
        accent=new Material(signal) { color=new Color(.92f,.86f,.72f) };
        rim=new Material(signal) { color=new Color(.25f,.04f,.058f) };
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
            packs.Add(new AmmoPack { root=NightgridModel.Mount("Placeholders/Ammo",props,caseFinish,position,.552f) });
    }

    // Triggers can be hit from either side without blocking a movement route.
    void PlaceTarget(float x,float y,float z)
    {
        var root=new GameObject("Practice plate").transform;
        root.SetParent(props,false);
        root.localPosition=new Vector3(x,y,z);
        var trigger=root.gameObject.AddComponent<BoxCollider>();
        trigger.size=new Vector3(1.5f,1.5f,.22f);
        trigger.isTrigger=true;
        var plate=root.gameObject.AddComponent<PracticeTarget>();
        plate.Initialize(this);
        targets.Add(plate);
        for(int i=0;i<4;i++)
        {
            float width=1.5f-i*.39f;
            var ring=Shape(root,i%2==0?rim:accent,Vector3.zero,
                new Vector3(width,.05f+i*.015f,width),PrimitiveType.Cylinder);
            ring.localRotation=Quaternion.Euler(90,0,0);
        }
    }

    void OnEnable() => props.gameObject.SetActive(true);

    void OnDisable()
    {
        if(props) props.gameObject.SetActive(false);
    }

    void Update()
    {
        foreach(var plate in targets) plate.Tick();
        if(!combat && player) player.TryGetComponent(out combat);
        bool canCollect=combat && combat.AcceptsInput;
        var centre=canCollect ? combat.transform.position+Vector3.up*.78f : Vector3.zero;
        foreach(var pack in packs)
        {
            if(!pack.root.gameObject.activeSelf)
            {
                if(Time.time<pack.restockAt) continue;
                pack.root.gameObject.SetActive(true);
            }
            if(!canCollect) continue;
            pack.root.Rotate(0,55*Time.deltaTime,0);
            if((pack.root.position-centre).sqrMagnitude>1.45f*1.45f || !combat.Inventory.CollectAmmo()) continue;
            pack.root.gameObject.SetActive(false);
            pack.restockAt=Time.time+12;
        }
    }

    internal void RecordBrokenPlate() => BrokenPlates++;

    void OnGUI()
    {
        if(combat && combat.isActiveAndEnabled && combat.Inventory?.EquippedWeapon!=null)
            WeaponHud.DrawCounter("PLATES",BrokenPlates);
    }

    void OnDestroy()
    {
        if(props) Destroy(props.gameObject);
        if(caseFinish) Destroy(caseFinish);
        if(rim) Destroy(rim);
        if(accent) Destroy(accent);
    }
}
