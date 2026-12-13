using UnityEngine;
using System.Collections.Generic;

// Replaces the cube mesh with a pointed shape (used for the spikes and the wall cracks).
// Works in the editor too, so the shape is visible without pressing Play.
// The shape fits inside the original cube, so the Scale values still work the same way.
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter))]
public class PointyShape : MonoBehaviour
{
    public enum ShapeType { Spike, Diamond }
    // Spike   : square base with one sharp tip (points along +Z) -> for spikes
    // Diamond : thick in the middle, sharp at both ends (long along Y) -> for cracks
    public ShapeType shape = ShapeType.Spike;

    ShapeType builtShape;
    bool built;

    void OnEnable() { Build(); }

    void Update()
    {
        // Rebuild when the shape type is changed in the Inspector
        if (!built || builtShape != shape) Build();
    }

    void Build()
    {
        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();

        if (shape == ShapeType.Spike)
        {
            Vector3 tip = new Vector3(0f, 0f, 0.5f);
            Vector3[] b = {
                new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f),
                new Vector3(0.5f, 0.5f, -0.5f),   new Vector3(-0.5f, 0.5f, -0.5f) };
            Vector3 center = new Vector3(0f, 0f, -0.25f);
            for (int i = 0; i < 4; i++) AddTri(verts, tris, b[i], b[(i + 1) % 4], tip, center);  // 4 sides
            AddTri(verts, tris, b[0], b[1], b[2], center);                                          // base
            AddTri(verts, tris, b[0], b[2], b[3], center);
        }
        else
        {
            Vector3 top = new Vector3(0f, 0.5f, 0f);
            Vector3 bottom = new Vector3(0f, -0.5f, 0f);
            Vector3[] r = {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f),   new Vector3(-0.5f, 0f, 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                AddTri(verts, tris, r[i], r[(i + 1) % 4], top, Vector3.zero);     // upper half
                AddTri(verts, tris, r[i], r[(i + 1) % 4], bottom, Vector3.zero);  // lower half
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = shape.ToString();
        mesh.hideFlags = HideFlags.DontSave;   // generated every time, so do not save it
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;

        builtShape = shape;
        built = true;
    }

    // Add a triangle facing outward (so it is visible from outside)
    void AddTri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 center)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        Vector3 mid = (a + b + c) / 3f;
        if (Vector3.Dot(n, mid - center) < 0f) { Vector3 tmp = b; b = c; c = tmp; }
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(c);
        t.Add(i); t.Add(i + 1); t.Add(i + 2);
    }
}
