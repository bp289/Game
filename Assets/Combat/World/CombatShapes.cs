using UnityEngine;

internal static class CombatShapes
{
    public static Transform Shape(Transform parent, Material paint, Vector3 pos, Vector3 size,
        PrimitiveType type = PrimitiveType.Cube)
    {
        var part = GameObject.CreatePrimitive(type);
        var collider = part.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        part.layer=parent.gameObject.layer;
        part.transform.SetParent(parent,false);
        part.transform.localPosition = pos;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = paint;
        return part.transform;
    }
}
