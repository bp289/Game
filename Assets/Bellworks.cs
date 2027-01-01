using System.Collections.Generic;
using UnityEngine;
using static YardFinish;

/// <summary>Art pass for the existing course. The original transforms and colliders drive play.</summary>
public sealed class Bellworks : MonoBehaviour
{
    readonly Dictionary<Material,FoundryMesh> batches=new Dictionary<Material,FoundryMesh>();
    readonly List<Object> owned=new List<Object>();
    Material phosphor;
    Material iron,brick,deck,trim,paint,ice,pink,cyan,ink,hazard;
    readonly System.Random dice=new System.Random(1907);

    T Keep<T>(T asset) where T:Object
    {
        owned.Add(asset);
        return asset;
    }

    Material Finish(string label,int rgb,Texture tile=null,bool glowing=false)
    {
        var shader=glowing ? Resources.Load<Shader>("Signal") : Shader.Find("Standard");
        var m=Keep(new Material(shader){name=label});
        m.color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        if(!glowing)
        {
            m.mainTexture=tile;
            m.SetFloat("_Glossiness",.15f);
        }
        return m;
    }

    void Start()
    {
        phosphor=Keep(new Material(Resources.Load<Shader>("Nightgrid/Phosphor")));
        var plates=Keep(Tile(Pattern.Steel));
        iron=Finish("Carbon",0x363957,plates);
        brick=Finish("Basalt",0x525471,Keep(Tile(Pattern.Brick)));
        deck=Keep(new Material(Resources.Load<Shader>("RainDeck")) {name="Wet deck",mainTexture=plates});
        trim=Finish("Titanium",0x889fca,plates);
        paint=Finish("Ultraviolet",0x8138cb,plates);
        hazard=Finish("Caution",0xff5685,Keep(Tile(Pattern.Hazard)));
        ice=Finish("Cold white",0xb1dbff,null,true);
        pink=Finish("Neon rose",0xff167e,null,true);
        cyan=Finish("Arc",0x0aedff,null,true);
        ink=Finish("Silhouette",0x060817,null,true);

        var eye=Camera.main;
        eye.clearFlags=CameraClearFlags.Skybox;
        eye.gameObject.AddComponent<RetroPrint>();
        RenderSettings.skybox=Keep(new Material(Resources.Load<Shader>("FurnaceSky")));
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color32(73,79,131,255);
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=13;
        RenderSettings.fogEndDistance=114;
        RenderSettings.fogColor=new Color32(47,40,100,255);
        var sun=GameObject.Find("Sun")?.GetComponent<Light>();
        if(sun)
        {
            sun.transform.rotation=Quaternion.Euler(32,-33,0);
            sun.color=new Color32(132,155,255,255);
            sun.intensity=.84f;
            sun.shadows=LightShadows.Hard;
        }

        foreach(Transform part in transform) Dress(part);
        Architecture();
        Skyline();
        foreach(var batch in batches)
        {
            var go=new GameObject(batch.Key.name);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=Keep(batch.Value.Bake(batch.Key.name));
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=batch.Key;
            if(batch.Key.shader.name.StartsWith("maidgame/"))
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        batches.Clear();
    }

    void Dress(Transform part)
    {
        if(!part.TryGetComponent<MeshRenderer>(out var renderer)) return;
        Vector3 p=part.localPosition, s=part.localScale;
        Material finish;
        switch(part.name)
        {
            case "Deck": finish=deck; break;
            case "Lane": finish=p.x<0 ? cyan : pink; break;
            case "Distance mark": finish=cyan; break;
            case "Landing": finish=paint; break;
            case "Lip": finish=trim;
                Box(cyan,p.x,p.y-.04f,p.z,s.x+.055f,.075f,s.z+.055f);
                break;
            case "Boundary": finish=brick; break;
            case "Gate lintel": finish=hazard; break;
            case "Dash gate": finish=paint; break;
            case "Slalom": finish=iron; break;
            default:
                if(!part.name.StartsWith("Jump pad ")) return;
                finish=brick;
                break;
        }
        renderer.sharedMaterial=finish;
        if(finish!=cyan && finish!=pink)
        {
            // Preserve the playable cube, adjusting only its texture density.
            var filter=part.GetComponent<MeshFilter>();
            var mesh=Keep(Instantiate(filter.sharedMesh));
            var uv=mesh.uv;
            var normals=mesh.normals;
            for(int i=0;i<uv.Length;i++)
            {
                uv[i].x*=.5f*(Mathf.Abs(normals[i].x)>.5f ? s.z : s.x);
                uv[i].y*=.5f*(Mathf.Abs(normals[i].y)>.5f ? s.z : s.y);
            }
            mesh.uv=uv;
            filter.sharedMesh=mesh;
        }
        if(part.name=="Slalom" || part.name.StartsWith("Jump pad "))
        {
            Box(hazard,p.x,s.y-.17f,p.z,s.x+.038f,.28f,s.z+.038f);
            Box(iron,p.x,.14f,p.z,s.x+.05f,.28f,s.z+.05f);
            foreach(int sign in new[]{-1,1})
                Box(iron,p.x+sign*(s.x*.5f-.17f),p.y,p.z,.22f,s.y,s.z+.08f);
            if(part.name=="Slalom")
            {
                Box(pink,p.x,2.5f,p.z,3,.065f,s.z+.02f);
                foreach(int side in new[]{-1,1})
                    Panel("GridCooler",new Vector3(p.x,1.35f,p.z+side*s.z*.5f),0,1.94f,.26f);
            }
            else
                Panel("Deadlink",new Vector3(p.x+2.98f,s.y*.48f,p.z),90,Mathf.Min(s.y*.59f,1.65f),.35f);
        }
    }

    // The wavefront models are double-sided and centred on their mounting surface.
    void Panel(string asset,Vector3 centre,float yaw,float height,float depthScale)
    {
        var t=NightgridModel.Mount(asset,transform,phosphor,centre,height,depthScale);
        t.localRotation=Quaternion.Euler(0,yaw,0)*t.localRotation;

    }

    FoundryMesh Batch(Material m)
    {
        if(!batches.TryGetValue(m,out var b)) batches.Add(m,b=new FoundryMesh());
        return b;
    }

    void Box(Material m,float x,float y,float z,float w,float h,float d) =>
        Batch(m).Box(new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.identity);

    void Beam(Material m,Vector3 a,Vector3 b,float width)
    {
        Vector3 v=b-a;
        Batch(m).Box((a+b)*.5f,new Vector3(width,width,v.magnitude),
            Quaternion.LookRotation(v,Mathf.Abs(v.normalized.y)>.99f ? Vector3.forward : Vector3.up));
    }

    void Lamp(float x,float y,float z,float range)
    {
        Box(iron,x,y+.4f,z,.59f,.16f,.59f);
        Box(x<0?cyan:pink,x,y,z,.34f,.66f,.34f);
        Box(iron,x,y-.39f,z,.47f,.12f,.47f);
        var lamp=new GameObject("Arc lamp").AddComponent<Light>();
        lamp.transform.SetParent(transform,false);
        lamp.transform.localPosition=new Vector3(x,y-.5f,z);
        lamp.type=LightType.Point;
        lamp.color=x<0 ? new Color(.04f,.62f,1) : new Color(1,.015f,.36f);
        lamp.intensity=3;
        lamp.range=range;
    }

    void Architecture()
    {
        // A low tide below the respawn plane. All new meshes are cosmetic.
        Box(Finish("Canal",0x0b1028,null,true),0,-11,0,220,.2f,220);
        for(int i=0;i<240;i++)
            Box(i%5==0 ? trim : iron,dice.Next(-40,41),-10.86f,dice.Next(-44,65),dice.Next(1,7),.02f,.14f);
        foreach(int side in new[]{-1,1})
        {
            for(int i=-2;i<=2;i++)
                Panel("Deadlink",new Vector3(side*19.5f,1.08f,i*12+3),90,1.48f,.4f);
            Box(iron,side*19.75f,2.03f,0,.62f,.14f,56);
            Box(side<0 ? cyan : pink,side*19.44f,1.84f,0,.09f,.09f,56);
            for(int z=-24;z<=24;z+=12)
            {
                Box(iron,side*19.75f,2.5f,z,.23f,5,.23f);
                Box(iron,side*19.2f,4.9f,z,1.2f,.16f,.16f);
                Lamp(side*18.68f,4.42f,z,9);
                if(z<24)
                    Cable(new Vector3(side*19.75f,4.96f,z),new Vector3(side*19.75f,4.96f,z+12),1.25f);
            }
            for(int z=-40;z<55;z+=8)
            {
                float height=dice.Next(10,19);
                Box(brick,side*32,height*.5f-6,z,13,height+12,8);
                Box(iron,side*32,height,z,14,.58f,8.2f);
                Box(side<0 ? cyan : pink,side*24.96f,height-.12f,z,.16f,.14f,7.6f);
                Box(iron,side*25.36f,height*.5f,z-3.8f,.5f,height,.62f);
                for(int row=0;row<2;row++)
                {
                    float y=3.5f+row*4.3f;
                    Box(iron,side*25.42f,y,z,.26f,3.6f,6.5f);
                    for(int j=-2;j<=2;j++)
                    {
                        Material pane=dice.Next(7)<5 ? ink : dice.Next(4)==0 ? ice : side<0 ? cyan : pink;
                        Box(pane,side*25.25f,y,z+j*1.17f,.14f,3,1);
                    }
                    Box(iron,side*25.14f,y+.42f,z,.14f,.14f,6.2f);
                }
                if(z%16==0) Stack(side*31,height,z,dice.Next(6,19));
            }
            // Low rails of light pick out the gap and the far platform.
            Box(pink,side*10,.012f,27.88f,19.95f,.015f,.14f);
            Box(cyan,side*3,.012f,32.1f,5.98f,.015f,.15f);
            Box(iron,side*2,2,18,.26f,4.1f,1.14f);
            Box(cyan,side*2,2,18,.085f,3.66f,1.18f);
            Lamp(side*2,4.72f,18,7);
            for(int j=0;j<3;j++)
                Beam(ice,new Vector3(side*.86f,.02f,14-j*1.2f),new Vector3(0,.02f,14.65f-j*1.2f),.065f);
        }
        foreach(int z in new[]{-36,49})
        {
            Box(brick,0,0,z,60,20,7);
            Box(iron,0,10,z,60,.8f,8);
            for(int x=-26;x<=26;x+=4)
            {
                Box(iron,x,5,z,2.8f,7,7.2f);
                Box(x%3==0 ? pink : ink,x,5,z,2.2f,6.4f,7.3f);
                Box(iron,x,5,z,.17f,6.6f,7.42f);
                Box(iron,x,6,z,2.5f,.19f,7.42f);
            }
            Stack(-19,10,z,12);
            Stack(15,10,z,17);
            Stack(20,10,z,13);
        }
        Cable(new Vector3(-26,16,13),new Vector3(26,14,20),3.7f);
        Cable(new Vector3(-26,16,13),new Vector3(26,14,20),5);
        Cable(new Vector3(-26,12,-18),new Vector3(26,15,-12),4);
    }

    void Stack(float x,float y,float z,float height)
    {
        Box(iron,x,y+height*.5f,z,2.8f,height,2.8f);
        Box(x>0 ? pink : cyan,x,y+height*.5f,z,.14f,height,2.86f);
        Box(ink,x,y+height+2,z,.14f,4,.14f);
        Box(pink,x,y+height+4,z,.31f,.31f,.31f);
        for(int i=0;i<3;i++) Box(iron,x,y+height-.3f-i*1.5f,z,3.1f,.42f,3.1f);
        Box(pink,x,y+height,z,3,.15f,3);
    }

    void Cable(Vector3 a,Vector3 b,float sag)
    {
        Vector3 last=a;
        for(int i=1;i<=16;i++)
        {
            float t=i/16f;
            Vector3 next=Vector3.Lerp(a,b,t)-Vector3.up*(4*t*(1-t)*sag);
            Beam(ink,last,next,.078f);
            last=next;
        }
    }

    void Skyline()
    {
        var city=Keep(new Material(Resources.Load<Shader>("City")) {name="High rises"});
        for(int i=0;i<40;i++)
        {
            float a=i*Mathf.PI/20;
            float radius=dice.Next(63,86);
            float x=radius*Mathf.Cos(a),z=radius*Mathf.Sin(a);
            float height=dice.Next(22,73);
            Box(city,x,height*.5f,z,10,height,11);
            Box(city,x,height,z,7,6,8);
            Box(i%3==0 ? cyan : pink,x,height-.55f,z,10.08f,.23f,11.08f);
            if(i%2==0)
            {
                Box(ink,x,height+6,z,.24f,8,.24f);
                Box(pink,x,height+10,z,.38f,.38f,.38f);
            }
        }
        // District marker above the far gate. Frame the digits with two broken arcs.
        Box(city,0,14,54,16,28,12);
        Box(ink,0,20,47.8f,16,16,.45f);
        for(int i=0;i<40;i++)
        {
            if(i%20<2) continue;
            Vector3 Arc(int n) => new Vector3(0,20,47.32f)+
                Quaternion.Euler(0,0,n*9)*Vector3.up*7.2f;
            Beam(i<20 ? cyan : pink,Arc(i),Arc(i+1),.29f);
        }
        Digits(0,20,47,1);
        Digits(0,5,-32,-1);
        // Suspended light bars down the two edges of the industrial district.
        foreach(int side in new[]{-1,1})
        for(int i=0;i<3;i++)
        {
            float x=side*22,z=-14+i*18;
            Box(iron,side*24,12,z,5,.35f,.35f);
            Panel("DropSignal",new Vector3(x,8,z),side*32,8,1);
        }
    }

    void Digits(float x,float y,float z,int facing)
    {
        string[] rows={"1110 1111","1001 0001","1001 0010","1001 0100","0111 0100"};
        for(int row=0;row<rows.Length;row++)
        for(int col=0;col<rows[row].Length;col++)
            if(rows[row][col]=='1')
                Box(ice,x+facing*(col-4),y+(2-row)*1.2f,z,.94f,1.12f,.12f);
    }

    void OnDestroy()
    {
        foreach(var asset in owned) Destroy(asset);
    }
}
