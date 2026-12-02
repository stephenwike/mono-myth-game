using UnityEngine;

/// <summary>Gray-box primitive builder.</summary>
public static class Shapes
{
    public static GameObject Make(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;

        var col = go.GetComponent<Collider>();
        if (!collider)
        {
            Object.DestroyImmediate(col);
        }
        else if (type == PrimitiveType.Cylinder)
        {
            // Unity's Cylinder primitive ships with a CapsuleCollider. On a flat, wide cylinder
            // (like an island) the capsule degenerates into a huge sphere, so swap in a
            // MeshCollider that matches the visible shape (a cylinder is already convex).
            Object.DestroyImmediate(col);
            go.AddComponent<MeshCollider>().convex = true;
        }
        return go;
    }
}
