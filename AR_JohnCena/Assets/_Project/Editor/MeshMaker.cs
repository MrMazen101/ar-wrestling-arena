using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Small helper that builds custom meshes (bevelled boxes, tubes, turned shapes).
/// Several shapes can go into one mesh, which means fewer draw calls on the phone.
/// </summary>
public class MeshMaker
{
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector3> normals = new List<Vector3>();
    private readonly List<Vector2> uvs = new List<Vector2>();
    private readonly List<Color> colors = new List<Color>();
    private readonly List<int> triangles = new List<int>();

    /// <summary>Position, rotation and scale applied to the next shapes.</summary>
    public Matrix4x4 Matrix = Matrix4x4.identity;
    /// <summary>Vertex colour of the next shapes.</summary>
    public Color Color = Color.white;

    public MeshMaker At(Vector3 position) { Matrix = Matrix4x4.Translate(position); return this; }
    public MeshMaker At(Vector3 position, Vector3 euler) { Matrix = Matrix4x4.TRS(position, Quaternion.Euler(euler), Vector3.one); return this; }

    private int Vertex(Vector3 p, Vector3 n, Vector2 uv, Color c)
    {
        vertices.Add(Matrix.MultiplyPoint3x4(p));
        normals.Add(Matrix.MultiplyVector(n).normalized);
        uvs.Add(uv);
        colors.Add(c);
        return vertices.Count - 1;
    }

    /// <summary>Flat polygon. It is turned so that it faces the "outside" direction.</summary>
    public void Polygon(Vector3 outside, params Vector3[] p)
    {
        Vector3 n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
        bool flip = Vector3.Dot(n, outside) < 0f;
        if (flip) n = -n;
        Vector3 a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
        int start = vertices.Count;
        foreach (Vector3 q in p)
        {
            Vector2 uv = a.y >= a.x && a.y >= a.z ? new Vector2(q.x, q.z) : a.x > a.z ? new Vector2(q.z, q.y) : new Vector2(q.x, q.y);
            Vertex(q, n, uv * 2f, Color);
        }
        for (int i = 1; i < p.Length - 1; i++)
        {
            triangles.Add(start);
            triangles.Add(start + (flip ? i + 1 : i));
            triangles.Add(start + (flip ? i : i + 1));
        }
    }

    /// <summary>Box with bevelled edges, so it catches the light like a real object.</summary>
    public MeshMaker Box(Vector3 center, Vector3 size, float bevel)
    {
        Vector3 h = size * 0.5f;
        bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
        Vector3 P(int axis, Vector3 s)
        {
            Vector3 r = new Vector3(s.x * (h.x - bevel), s.y * (h.y - bevel), s.z * (h.z - bevel));
            r[axis] = s[axis] * h[axis];
            return center + r;
        }
        for (int a = 0; a < 3; a++)
        {
            int b = (a + 1) % 3, c = (a + 2) % 3;
            for (int sa = -1; sa <= 1; sa += 2)
            {
                Vector3 S(int x, int y) { Vector3 s = Vector3.zero; s[a] = sa; s[b] = x; s[c] = y; return s; }
                Polygon(S(0, 0), P(a, S(-1, -1)), P(a, S(1, -1)), P(a, S(1, 1)), P(a, S(-1, 1)));
                for (int sb = -1; sb <= 1; sb += 2)
                    Polygon(S(sb, 0), P(a, S(sb, -1)), P(a, S(sb, 1)), P(b, S(sb, 1)), P(b, S(sb, -1)));
            }
        }
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 s = new Vector3(x, y, z);
                    Polygon(s, P(0, s), P(1, s), P(2, s));
                }
        return this;
    }

    /// <summary>Turned shape, like pottery. The profile is a list of (radius, height).</summary>
    public MeshMaker Lathe(int segments, params Vector2[] profile)
    {
        for (int k = 0; k < profile.Length - 1; k++)
        {
            Vector2 a = profile[k], b = profile[k + 1], d = b - a;
            Vector2 side = new Vector2(d.y, -d.x).normalized;
            int start = vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments, w = u * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w));
                Vector3 n = dir * side.x + Vector3.up * side.y;
                Vertex(dir * a.x + Vector3.up * a.y, n, new Vector2(u * 4f, a.y * 4f), Color);
                Vertex(dir * b.x + Vector3.up * b.y, n, new Vector2(u * 4f, b.y * 4f), Color);
            }
            for (int i = 0; i < segments; i++)
            {
                int s = start + i * 2;
                triangles.AddRange(new[] { s, s + 1, s + 3, s, s + 3, s + 2 });
            }
        }
        return this;
    }

    public MeshMaker Sphere(float r, int segments, int rings)
    {
        Vector2[] p = new Vector2[rings + 1];
        for (int i = 0; i <= rings; i++)
        {
            float a = Mathf.PI * i / rings - Mathf.PI / 2f;
            p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }
        return Lathe(segments, p);
    }

    /// <summary>Round tube that follows a list of points. Used for ropes, pipes and arms.</summary>
    public MeshMaker Tube(float radius, int sides, params Vector3[] path)
    {
        int start = vertices.Count;
        for (int k = 0; k < path.Length; k++)
        {
            Vector3 dir = (path[Mathf.Min(k + 1, path.Length - 1)] - path[Mathf.Max(k - 1, 0)]).normalized;
            Vector3 x = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 y = Vector3.Cross(dir, x);
            for (int i = 0; i <= sides; i++)
            {
                float w = (float)i / sides * Mathf.PI * 2f;
                Vector3 n = x * Mathf.Cos(w) + y * Mathf.Sin(w);
                Vertex(path[k] + n * radius, n, new Vector2((float)i / sides, k), Color);
            }
        }
        for (int k = 0; k < path.Length - 1; k++)
            for (int i = 0; i < sides; i++)
            {
                int a = start + k * (sides + 1) + i, b = a + sides + 1;
                triangles.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
            }
        return this;
    }

    /// <summary>Flat outline pushed towards -Z, with a sloped edge. Used for the belt plates.</summary>
    public MeshMaker Plate(Vector2[] outline, float depth, float slope)
    {
        int n = outline.Length;
        Vector3[] front = new Vector3[n];
        for (int i = 0; i < n; i++)
            front[i] = (Vector3)(outline[i] * (1f - slope)) + Vector3.back * depth;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            Polygon(Vector3.back, front[i], front[j], Vector3.back * depth);
            Vector3 mid = (Vector3)(outline[i] + outline[j]);
            Polygon(mid + Vector3.back * 0.01f, outline[i], outline[j], front[j], front[i]);
        }
        return this;
    }

    /// <summary>Picture that faces -Z (towards the viewer).</summary>
    public MeshMaker Quad(float width, float height, Rect uv)
    {
        float x = width / 2f, y = height / 2f;
        return QuadPoints(new Vector3(-x, -y), new Vector3(-x, y), new Vector3(x, y), new Vector3(x, -y), uv);
    }

    /// <summary>Order: bottom left, top left, top right, bottom right.</summary>
    public MeshMaker QuadPoints(Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br, Rect uv)
    {
        Vector3 n = Vector3.Cross(tl - bl, tr - bl).normalized;
        int s = vertices.Count;
        Vertex(bl, n, new Vector2(uv.xMin, uv.yMin), Color);
        Vertex(tl, n, new Vector2(uv.xMin, uv.yMax), Color);
        Vertex(tr, n, new Vector2(uv.xMax, uv.yMax), Color);
        Vertex(br, n, new Vector2(uv.xMax, uv.yMin), Color);
        triangles.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
        return this;
    }

    /// <summary>Light beam that starts at the origin, points down and fades out.</summary>
    public MeshMaker Beam(float topRadius, float bottomRadius, float length, int sides)
    {
        const int Rings = 6;
        int start = vertices.Count;
        float lean = (bottomRadius - topRadius) / length;
        for (int k = 0; k <= Rings; k++)
        {
            float t = (float)k / Rings;
            float r = Mathf.Lerp(topRadius, bottomRadius, t);
            Color c = new Color(1f, 1f, 1f, Mathf.Pow(1f - t, 1.4f));
            for (int i = 0; i <= sides; i++)
            {
                float w = (float)i / sides * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w));
                Vertex(d * r + Vector3.down * length * t, d + Vector3.up * lean, Vector2.zero, c);
            }
        }
        for (int k = 0; k < Rings; k++)
            for (int i = 0; i < sides; i++)
            {
                int a = start + k * (sides + 1) + i, b = a + sides + 1;
                triangles.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
            }
        return this;
    }

    /// <summary>Square truss between two points: four pipes with zigzag braces.</summary>
    public MeshMaker Truss(Vector3 from, Vector3 to, float width, float pipe)
    {
        Vector3 dir = (to - from).normalized;
        Vector3 x = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized * width / 2f;
        Vector3 y = Vector3.Cross(dir, x).normalized * width / 2f;
        Vector3[] c = { x + y, x - y, -x - y, -x + y };
        int steps = Mathf.Max(2, Mathf.RoundToInt((to - from).magnitude / (width * 1.5f)));
        for (int i = 0; i < 4; i++)
        {
            Tube(pipe, 6, from + c[i], to + c[i]);
            Vector3 other = c[(i + 1) % 4];
            for (int k = 0; k < steps; k++)
            {
                Vector3 a = Vector3.Lerp(from, to, (float)k / steps), b = Vector3.Lerp(from, to, (float)(k + 1) / steps);
                Tube(pipe * 0.55f, 4, a + (k % 2 == 0 ? c[i] : other), b + (k % 2 == 0 ? other : c[i]));
            }
        }
        return this;
    }

    /// <summary>Saves the mesh as an asset, so that the scene file stays small.</summary>
    public Mesh Save(string name)
    {
        string path = ARJohnCenaBuilder.Root + "/Meshes/" + name + ".asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();
        mesh.Clear();
        mesh.name = name;
        if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, path);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }
}
