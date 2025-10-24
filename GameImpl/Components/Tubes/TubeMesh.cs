using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

using System;
using System.Collections.Generic;

namespace GameImpl.Components.Tubes;

public struct TubeMaterial
{
    public Vector3 DiffuseColor;     // 0..1
    public float Alpha;            // 1 = opaque
    public Vector3 AmbientLight;     // 0..1
    public Vector3 DirectionalLightDir;  // normalized
    public Vector3 DirectionalLightColor;// 0..1
    public float SpecularPower;    // 8..128

    public static TubeMaterial Default => new TubeMaterial
    {
        DiffuseColor = new Vector3(0.15f, 0.15f, 0.18f),
        Alpha = 1.0f,
        AmbientLight = new Vector3(0.25f, 0.25f, 0.25f),
        DirectionalLightDir = Vector3.Normalize(new Vector3(-0.3f, -0.8f, -0.2f)),
        DirectionalLightColor = new Vector3(0.9f, 0.9f, 0.9f),
        SpecularPower = 32f
    };
}

public struct TubeVertex
{
    public Vector3 Position;
    public Vector3 Normal;
    public Vector2 TexCoord;

    public static readonly VertexDeclaration Declaration = new VertexDeclaration(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0)
    );
}

public static class PathSampler
{
    /// <summary>Samples a Catmull-Rom spline (needs at least 4 control points).
    /// Controls: p0,p1,p2,p3,...; add duplicates at ends for clamped ends.</summary>
    public static List<Vector3> SampleCatmullRom(IList<Vector3> controls, int samplesPerSegment)
    {
        var pts = new List<Vector3>();
        if (controls == null || controls.Count < 4) return pts;

        for (int i = 0; i < controls.Count - 3; i++)
        {
            var p0 = controls[i];
            var p1 = controls[i + 1];
            var p2 = controls[i + 2];
            var p3 = controls[i + 3];

            for (int s = 0; s < samplesPerSegment; s++)
            {
                float t = s / (float)samplesPerSegment;
                pts.Add(Vector3.CatmullRom(p0, p1, p2, p3, t));
            }
        }
        // include last interior point exactly
        pts.Add(controls[controls.Count - 2]);
        return pts;
    }
}

public static class TubeMesh
{
    /// <summary>Builds a round tube following a 3D path with arc-length U and no twist.</summary>
    public static void Build(
        IReadOnlyList<Vector3> path,
        float radius,
        int slices,
        out TubeVertex[] vertices,
        out short[] indices,
        out float totalLength)
    {
        vertices = Array.Empty<TubeVertex>();
        indices = Array.Empty<short>();
        totalLength = 0f;

        if (path == null || path.Count < 2) return;
        slices = Math.Max(3, slices);

        // Arc lengths
        var arc = new float[path.Count];
        for (int i = 1; i < path.Count; i++)
        {
            totalLength += Vector3.Distance(path[i - 1], path[i]);
            arc[i] = totalLength;
        }
        if (totalLength <= 1e-6f) return;

        // Tangents
        var tangents = new Vector3[path.Count];
        tangents[0] = Vector3.Normalize(path[1] - path[0]);
        for (int i = 1; i < path.Count - 1; i++)
            tangents[i] = Vector3.Normalize(path[i + 1] - path[i - 1]);
        tangents[^1] = Vector3.Normalize(path[^1] - path[^2]);

        // Initial frame
        Vector3 Tprev = tangents[0];
        Vector3 pick = (Math.Abs(Vector3.Dot(Tprev, Vector3.Up)) > 0.9f) ? Vector3.Right : Vector3.Up;
        Vector3 Nprev = Vector3.Normalize(Vector3.Cross(pick, Tprev));
        Vector3 Bprev = Vector3.Normalize(Vector3.Cross(Tprev, Nprev));

        int ringVerts = slices + 1; // seam
        vertices = new TubeVertex[path.Count * ringVerts];

        for (int i = 0; i < path.Count; i++)
        {
            Vector3 Tcur = tangents[i];
            if (i > 0)
            {
                Vector3 axis = Vector3.Cross(Tprev, Tcur);
                float len = axis.Length();
                float dot = MathHelper.Clamp(Vector3.Dot(Tprev, Tcur), -1f, 1f);

                if (len > 1e-5f)
                {
                    axis /= len;
                    float ang = (float)Math.Atan2(len, dot);
                    Quaternion q = Quaternion.CreateFromAxisAngle(axis, ang);
                    Nprev = Vector3.Normalize(Vector3.Transform(Nprev, q));
                    Bprev = Vector3.Normalize(Vector3.Transform(Bprev, q));
                }
            }

            float u = arc[i] / totalLength;

            for (int s = 0; s < ringVerts; s++)
            {
                float t = s / (float)slices;   // 0..1 inclusive
                float theta = t * MathHelper.TwoPi;
                Vector3 radial = (float)Math.Cos(theta) * Nprev + (float)Math.Sin(theta) * Bprev;
                Vector3 pos = path[i] + radial * radius;

                int v = i * ringVerts + s;
                vertices[v].Position = pos;
                vertices[v].Normal = radial;
                vertices[v].TexCoord = new Vector2(u, t);
            }

            Tprev = Tcur;
        }

        // Indices (two tris per quad)
        int rings = path.Count;
        indices = new short[(rings - 1) * slices * 6];
        int idx = 0;

        for (int r = 0; r < rings - 1; r++)
        {
            int r0 = r * ringVerts;
            int r1 = (r + 1) * ringVerts;

            for (int s = 0; s < slices; s++)
            {
                short a = (short)(r0 + s);
                short b = (short)(r1 + s);
                short c = (short)(r1 + s + 1);
                short d = (short)(r0 + s + 1);

                indices[idx++] = a; indices[idx++] = b; indices[idx++] = c;
                indices[idx++] = a; indices[idx++] = c; indices[idx++] = d;
            }
        }
    }
}