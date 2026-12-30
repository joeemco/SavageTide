using System.Collections.Generic;
using UnityEngine;

// A box of clay! We put triangles in it, and at the end it becomes a 3D model.
// 'made' says what the thing is made of: x = shiny, y = snow on top, z = glows, w = metal.
public class Shape
{
    public List<Vector3> spots = new List<Vector3>();
    public List<Vector3> normals = new List<Vector3>();
    public List<Color> colours = new List<Color>();
    public List<Vector4> mades = new List<Vector4>();
    public List<int> corners = new List<int>();
    public Matrix4x4 at = Matrix4x4.identity; // everything we add is moved with this
    public Color colour = Color.white;
    public Vector4 made;

    public int Add(Vector3 spot, Vector3 normal)
    {
        spots.Add(at.MultiplyPoint3x4(spot));
        normals.Add(at.MultiplyVector(normal).normalized);
        colours.Add(colour);
        mades.Add(made);
        return spots.Count - 1;
    }

    public Shape Paint(Color colour, float shiny = 0.2f, float snow = 0f, float glow = 0f, float metal = 0f)
    {
        this.colour = colour;
        made = new Vector4(shiny, snow, glow, metal);
        return this;
    }

    // A flat piece with 3 or 4 corners. We look from the side where the corners go around like a clock.
    public void Triangle(Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
        int i = Add(a, normal); Add(b, normal); Add(c, normal);
        corners.Add(i); corners.Add(i + 1); corners.Add(i + 2);
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
        int i = Add(a, normal); Add(b, normal); Add(c, normal); Add(d, normal);
        corners.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
    }

    public void Box(Vector3 middle, Vector3 size, Quaternion turn)
    {
        Vector3 x = turn * Vector3.right * size.x * 0.5f, y = turn * Vector3.up * size.y * 0.5f, z = turn * Vector3.forward * size.z * 0.5f;
        void Side(Vector3 n, Vector3 u, Vector3 v) { Quad(middle + n - u - v, middle + n - u + v, middle + n + u + v, middle + n + u - v); }
        Side(y, x, z); Side(-y, z, x); Side(x, z, y); Side(-x, y, z); Side(z, y, x); Side(-z, x, y);
    }

    public void Box(Vector3 middle, Vector3 size) { Box(middle, size, Quaternion.identity); }

    // A round bar between two places. The two ends can have different thickness.
    public void Bar(Vector3 a, Vector3 b, float thickA, float thickB, int sides = 8, bool ends = true)
    {
        Vector3 along = (b - a).normalized;
        Vector3 u = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(along, u);
        int first = spots.Count;
        for (int i = 0; i <= sides; i++)
        {
            float angle = i * 2f * Mathf.PI / sides;
            Vector3 way = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
            Add(a + way * thickA, way); Add(b + way * thickB, way);
        }
        for (int i = 0; i < sides; i++)
        {
            int k = first + i * 2;
            corners.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
        }
        if (!ends) return;
        for (int e = 0; e < 2; e++)
        {
            Vector3 middle = e == 0 ? a : b, normal = e == 0 ? -along : along;
            float thick = e == 0 ? thickA : thickB;
            if (thick < 0.001f) continue;
            int m = Add(middle, normal);
            for (int i = 0; i <= sides; i++) { float angle = i * 2f * Mathf.PI / sides; Add(middle + (u * Mathf.Cos(angle) + v * Mathf.Sin(angle)) * thick, normal); }
            for (int i = 0; i < sides; i++) corners.AddRange(e == 0 ? new[] { m, m + i + 2, m + i + 1 } : new[] { m, m + i + 1, m + i + 2 });
        }
    }

    // Rings of points with a skin around them. Good for the body of a vehicle: smooth and round.
    public void Skin(List<Vector3[]> rings, bool round, bool closeEnds)
    {
        int count = rings[0].Length, first = spots.Count, wide = round ? count + 1 : count;
        Vector3 At(int r, int i) { return rings[Mathf.Clamp(r, 0, rings.Count - 1)][round ? (i + count) % count : Mathf.Clamp(i, 0, count - 1)]; }
        for (int r = 0; r < rings.Count; r++)
            for (int i = 0; i < wide; i++)
            {
                Vector3 normal = Vector3.Cross(At(r + 1, i) - At(r - 1, i), At(r, i + 1) - At(r, i - 1));
                Add(At(r, i), normal.sqrMagnitude < 1e-12f ? Vector3.up : normal.normalized);
            }
        for (int r = 0; r + 1 < rings.Count; r++)
            for (int i = 0; i + 1 < wide; i++)
            {
                int k = first + r * wide + i;
                corners.AddRange(new[] { k, k + wide, k + 1, k + 1, k + wide, k + wide + 1 });
            }
        if (!closeEnds) return;
        for (int e = 0; e < 2; e++)
        {
            Vector3[] ring = rings[e == 0 ? 0 : rings.Count - 1];
            Vector3 middle = Vector3.zero;
            foreach (Vector3 spot in ring) middle += spot / count;
            for (int i = 0; i < count; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % count];
                if (e == 0) Triangle(middle, a, b); else Triangle(middle, b, a);
            }
        }
    }

    // A rock, or a block of ice: a ball with bumps. Flat pieces, because real ice breaks like that.
    public void Rock(Vector3 middle, Vector3 size, System.Random dice, float bumpy = 0.35f, int rows = 5, int around = 8)
    {
        Vector3[,] ball = new Vector3[rows + 1, around];
        for (int r = 0; r <= rows; r++)
            for (int i = 0; i < around; i++)
            {
                float up = Mathf.PI * r / rows, angle = (i + (r % 2) * 0.5f) * 2f * Mathf.PI / around;
                float big = 1f - bumpy * (float)dice.NextDouble();
                if (r == 0 || r == rows) { big = 0.9f; angle = 0f; }
                ball[r, i] = middle + Vector3.Scale(new Vector3(Mathf.Sin(up) * Mathf.Cos(angle), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(angle)) * big, size);
            }
        for (int r = 0; r < rows; r++)
            for (int i = 0; i < around; i++)
            {
                int j = (i + 1) % around;
                Vector3 a = ball[r, i], b = ball[r, j], c = ball[r + 1, i], d = ball[r + 1, j];
                if (r % 2 == 0) { if (r > 0) Triangle(a, b, c); if (r < rows - 1) Triangle(b, d, c); }
                else { Triangle(a, b, d); if (r < rows - 1) Triangle(a, d, c); }
            }
    }

    public Mesh ToMesh(string name)
    {
        Mesh mesh = new Mesh { name = name };
        if (spots.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(spots);
        mesh.SetNormals(normals);
        mesh.SetColors(colours);
        mesh.SetUVs(1, mades);
        mesh.SetTriangles(corners, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
