using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Checks that re-exporting the viewmodel preserved clips, rigs and muzzle travel.</summary>
public static class InspectPistol
{
    [MenuItem("Slipway/Check pistol clips")]
    public static void Run()
    {
        var prefab=Resources.Load<GameObject>(PistolView.ModelName);
        if (!prefab || !Resources.Load<Shader>("PistolPaint"))
            throw new InvalidOperationException("Pistol model or paint shader missing.");

        var texture=Resources.Load<Texture2D>(PistolView.TextureName);
        if (!texture || texture.width!=256 || texture.height!=256 ||
            texture.filterMode!=FilterMode.Point || texture.mipmapCount!=1)
            throw new InvalidOperationException("Expected the 256 px point-filtered revolver texture.");

        var model=UnityEngine.Object.Instantiate(prefab);
        model.hideFlags=HideFlags.HideAndDontSave;
        try
        {
            var rig=model.GetComponent<Animation>();
            var socket=model.GetComponentsInChildren<Transform>().Single(t=>t.name=="Muzzle");
            var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (string part in new[]{"Pistol","Loader","Cartridges"})
            {
                var skin=skins.Single(s=>s.name==part);
                if (!skin.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                    throw new InvalidOperationException("Missing texture coordinates for "+part);
                if (skin.bones.Length==0 || skin.bones.Any(b=>!b))
                    throw new InvalidOperationException("Missing skin bindings for "+part);
            }

            Vector3 Pose(string name,int frame)
            {
                var clip=rig.GetClip(name);
                if (!clip || frame-1 > clip.length*clip.frameRate+.01f)
                    throw new InvalidOperationException("Missing or truncated pistol clip "+name);
                clip.SampleAnimation(model,(frame-1)/clip.frameRate);
                return model.transform.InverseTransformPoint(socket.position);
            }
            var aim=Pose("Ready",1);
            foreach (var clip in new[]{("Deploy",54),("Fire",22),("Reload",135)})
                if (Vector3.Distance(Pose(clip.Item1,clip.Item2),aim)>.002f)
                    throw new InvalidOperationException(clip.Item1+" does not settle back to aim.");
            if (Pose("Deploy",1).y>=aim.y-.2f || Pose("Fire",5).y<=aim.y+.1f ||
                Vector3.Distance(aim,Pose("Reload",44))<.09f)
                throw new InvalidOperationException("Pistol animation has lost its movement.");
            var shot=rig.GetClip("Fire");
            shot.SampleAnimation(model,Resources.Load<WeaponData>("Weapons/Revolver").FireDelay);
            var catchPoint=model.transform.InverseTransformPoint(socket.position);
            if (Vector3.Distance(aim,catchPoint)>.03f)
                throw new InvalidOperationException("Revolver is still raised at the next shot.");
            Debug.Log("Pistol clips and muzzle travel passed.");
        }
        finally { UnityEngine.Object.DestroyImmediate(model); }
    }
}
