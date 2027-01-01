using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class InspectShotgun
{
    [MenuItem("maidgame/Check shotgun clips")]
    public static void Run()
    {
        var prefab=Resources.Load<GameObject>(ShotgunView.ModelName);
        if(!prefab) throw new InvalidOperationException("Missing double barrel FBX.");
        foreach(string textureName in new[]{ShotgunView.TextureName,ShotgunView.ShellTextureName})
        {
            var texture=Resources.Load<Texture2D>(textureName);
            if(!texture || texture.filterMode!=FilterMode.Point || texture.mipmapCount!=1)
                throw new InvalidOperationException("Missing or filtered shotgun texture "+textureName);
        }
        foreach(string sample in new[]{"Shotgun","ShotgunCock"})
            if(!Resources.Load<AudioClip>("Sound/"+sample))
                throw new InvalidOperationException("Missing sound "+sample);

        var model=UnityEngine.Object.Instantiate(prefab);
        model.hideFlags=HideFlags.HideAndDontSave;
        try
        {
            var anim=model.GetComponent<Animation>();
            var muzzle=model.GetComponentsInChildren<Transform>().Single(t=>t.name=="Muzzle");
            var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach(string part in new[]{"Arms","Shotgun","Chambers","Spent","Fresh"})
            {
                var skin=skins.Single(s=>s.name==part);
                if(skin.bones.Length==0 || skin.bones.Any(b=>!b) ||
                    !skin.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                    throw new InvalidOperationException("Incomplete shotgun mesh "+part);
            }

            Vector3 Pose(string name,int frame)
            {
                var clip=anim.GetClip(name);
                if(!clip || Mathf.Abs(clip.frameRate-60)>.01f || clip.length*60<frame-1.01f)
                    throw new InvalidOperationException("Missing or truncated shotgun clip "+name);
                clip.SampleAnimation(model,(frame-1)/60f);
                return model.transform.InverseTransformPoint(muzzle.position);
            }

            var ready=Pose("Ready",1);
            foreach(var end in new[]{("Deploy",40),("Fire",42),("Reload",112)})
                if(Vector3.Distance(ready,Pose(end.Item1,end.Item2))>.002f)
                    throw new InvalidOperationException(end.Item1+" does not return to aim.");
            var kick=Pose("Fire",5);
            if(ready.z<.7f || kick.z>ready.z-.15f || kick.y<ready.y+.23f ||
                Pose("Deploy",1).y<ready.y+.4f || Pose("Reload",93).y<Pose("Reload",85).y+.45f)
                throw new InvalidOperationException("Shotgun camera space, kick or closing snap changed.");
            Debug.Log("Shotgun clips passed. Ready "+ready.ToString("F3")+" recoil "+kick.ToString("F3"));
        }
        finally { UnityEngine.Object.DestroyImmediate(model); }
    }
}
