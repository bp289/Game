using System.Collections.Generic;
using UnityEngine;

// Bake the non-interactive architecture into one mesh per finish.
// Face UVs are in metres so brickwork lines up on short and tall walls.
public sealed class FoundryMesh
{
    readonly List<Vector3> vertices=new List<Vector3>();
    readonly List<Vector2> uv=new List<Vector2>();
    readonly List<int> indices=new List<int>();

    void Face(Vector3 centre, Vector3 across, Vector3 up)
    {
        int start=vertices.Count;
        Vector3 a=centre-(across+up)*.5f;
        vertices.Add(a);
        vertices.Add(a+across);
        vertices.Add(a+across+up);
        vertices.Add(a+up);
        float u=across.magnitude*.5f, v=up.magnitude*.5f;
        uv.Add(Vector2.zero);
        uv.Add(new Vector2(u,0));
        uv.Add(new Vector2(u,v));
        uv.Add(new Vector2(0,v));
        indices.Add(start); indices.Add(start+1); indices.Add(start+2);
        indices.Add(start); indices.Add(start+2); indices.Add(start+3);
    }

    public void Box(Vector3 p,Vector3 size,Quaternion rotation)
    {
        Vector3 x=rotation*Vector3.right*size.x;
        Vector3 y=rotation*Vector3.up*size.y;
        Vector3 z=rotation*Vector3.forward*size.z;
        Face(p+z*.5f,x,y);
        Face(p-z*.5f,-x,y);
        Face(p+x*.5f,-z,y);
        Face(p-x*.5f,z,y);
        Face(p+y*.5f,x,-z);
        Face(p-y*.5f,x,z);
    }

    public Mesh Bake(string name)
    {
        var mesh=new Mesh {name=name};
        if(vertices.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;
    }
}
