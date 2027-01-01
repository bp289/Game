using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

/// <summary>Generates the editable practice yard on first import.</summary>
public static class MaidgameSetup
{
    const string Path="Assets/maidgame.unity";

    [MenuItem("maidgame/Open Weapon Lab")]
    static void OpenLab()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode ||
           !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/WeaponLab.unity");
        Selection.activeGameObject=Object.FindAnyObjectByType<WeaponLab>().gameObject;
    }

    [InitializeOnLoadMethod]
    static void Init()
    {
        if(!File.Exists(Path)) EditorApplication.delayCall+=Create;
    }

    static Material Paint(string name, Color color)
    {
        string path="Assets/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m) return m;
        m=new Material(Shader.Find("Standard"));
        m.color=color;
        m.SetFloat("_Glossiness",.08f);
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    /// <summary>Creates the scene and build entry only if the scene file is missing.</summary>
    [MenuItem("maidgame/Create missing test scene")]
    public static void Create()
    {
        if(File.Exists(Path)||EditorApplication.isPlayingOrWillChangePlaymode) return;
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var floor=Paint("Graphite",new Color(.34f,.34f,.37f));
        var block=Paint("Chalk",new Color(.68f,.66f,.64f));
        var red=Paint("Vermilion",new Color(.68f,.18f,.17f));
        var stripe=Paint("Seafoam",new Color(.84f,.75f,.58f));
        var level=new GameObject("Practice yard").transform;
        void Box(string name,float x,float y,float z,float w,float h,float d,Material m)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=name;
            go.transform.parent=level;
            go.transform.position=new Vector3(x,y,z);
            go.transform.localScale=new Vector3(w,h,d);
            go.GetComponent<Renderer>().sharedMaterial=m;
            if(h<.02f) Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        Box("Deck",0,-.5f,0,40,1,56,floor);
        for(int i=-6;i<=6;i++)
            Box("Distance mark",0,.002f,i*4,1,.004f,.12f,stripe);
        foreach(int s in new[]{-1,1})
        {
            Box("Lane",s*3,.002f,0,.08f,.004f,56,block);
            Box("Boundary",s*19.75f,1,0,.5f,2,56,block);
            Box("Dash gate",s*2,2,18,.5f,4,1,red);
        }
        Box("Gate lintel",0,4,18,4.5f,.5f,1,red);
        for(int i=0;i<4;i++)
        {
            float h=1.4f*(i+1), z=-12+i*8;
            Box("Jump pad "+(i+1),-10,h/2,z,6,h,5,block);
            Box("Lip",-10,h,z,6,.01f,5,red);
            Box("Slalom",i%2==0?9:14,1.5f,z,5,3,2,block);
        }
        Box("Landing",0,-.5f,36,12,1,8,red);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>("Assets/Moonlight.mat");
        RenderSettings.ambientLight=new Color(.32f,.33f,.44f);
        var sun=new GameObject("Sun").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.color=new Color(.76f,.81f,1);
        sun.intensity=.85f;
        sun.shadows=LightShadows.Soft;
        sun.transform.rotation=Quaternion.Euler(48,-32,0);
        var player=new GameObject("Runner");
        player.transform.position=new Vector3(0,.06f,-23);
        var body=player.AddComponent<CharacterController>();
        body.height=1.8f;
        body.center=Vector3.up*.9f;
        body.radius=.36f;
        body.minMoveDistance=0;
        var cam=new GameObject("View").AddComponent<Camera>();
        cam.tag="MainCamera";
        cam.transform.SetParent(player.transform,false);
        cam.transform.localPosition=Vector3.up*1.62f;
        cam.nearClipPlane=.04f;
        cam.clearFlags=CameraClearFlags.Skybox;
        cam.backgroundColor=new Color(.05f,.045f,.09f);
        cam.gameObject.AddComponent<AudioListener>();
        var runner=player.AddComponent<Runner>();
        cam.fieldOfView=runner.fieldOfView;
        level.gameObject.AddComponent<PracticeRange>().player=runner;
        EditorSceneManager.SaveScene(scene,Path);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Path,true)};
        AssetDatabase.SaveAssets();
    }
}
