using UnityEngine;

/// <summary>Mount an original OBJ in the correct units and inherit its parent's render layer.</summary>
public static class NightgridModel
{
    public static Transform Mount(string asset,Transform parent,Material paint,Vector3 local,
        float height=0,float depth=1,bool mirrored=false)
    {
        var prefab=Resources.Load<GameObject>("Nightgrid/"+asset);
        var t=Object.Instantiate(prefab).transform;
        t.name=asset;
        var renderers=t.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds=renderers[0].bounds;
        foreach(var renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            renderer.sharedMaterial=paint;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }
        // Normalise handedness from the asymmetric sleeve and forward barrel extents.
        float x=mirrored ? -1 : 1;
        if(asset=="RunnerGlove")
        {
            if(bounds.center.x<0) x=-x;
            if(bounds.center.z>0) depth=-depth;
        }
        else if(bounds.center.z<-.001f) depth=-depth;
        float scale=height>0 ? height/bounds.size.y : 1;
        t.localScale=Vector3.Scale(t.localScale,new Vector3(x,1,depth))*scale;
        t.SetParent(parent,false);
        t.localPosition=local;
        foreach(var node in t.GetComponentsInChildren<Transform>(true))
            node.gameObject.layer=parent.gameObject.layer;
        return t;
    }
}
