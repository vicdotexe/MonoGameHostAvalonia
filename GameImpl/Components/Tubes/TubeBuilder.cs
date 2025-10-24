using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

using System;
using System.Collections.Generic;
using System.IO;

using Microsoft.Xna.Framework.Content;
using GameImpl.Components;

namespace GameImpl.Components.Tubes;

public struct TubePulseSettings
{
    public Vector3 GlowColor;     // 0..1
    public float GlowIntensity;   // 1..5+
    public float Speed;           // U per second
    public float PulseWidth;      // 0..1 (fraction of length)
    public float Softness;        // 0..1 (edge softness)
    public int PulseCount;      // 1..4
    public float Offset0, Offset1, Offset2, Offset3; // starting centers in U
    public float GlowShellOffset;

    public static TubePulseSettings Default => new TubePulseSettings
    {
        GlowColor = new Vector3(0.25f, 0.9f, 1f),
        GlowIntensity = 3.5f,
        Speed = 0.6f,
        PulseWidth = 0.08f,
        Softness = 0.02f,
        PulseCount = 1,
        Offset0 = 0f,
        GlowShellOffset = 0f,
    };

    public float[] OffsetsArray() => new[] { Offset0, Offset1, Offset2, Offset3 };
}

/// <summary>A single renderable tube (VB/IB + transform + pulse params).</summary>
public sealed class Tube : IDisposable
{
    public Transform Transform = new();
    public TubePulseSettings Pulse = TubePulseSettings.Default;
    public TubeMaterial Material = TubeMaterial.Default;

    public float TotalLength { get; private set; }

    VertexBuffer _vb;
    IndexBuffer _ib;
    int _primitiveCount;

    public Tube(GraphicsDevice gd, IReadOnlyList<Vector3> path, float radius = 0.05f, int slices = 16)
    {
        TubeMesh.Build(path, radius, slices,
            out var vtx, out var idx, out var len);

        TotalLength = len;
        _primitiveCount = idx.Length / 3;

        _vb = new VertexBuffer(gd, TubeVertex.Declaration, vtx.Length, BufferUsage.WriteOnly);
        _vb.SetData(vtx);
        _ib = new IndexBuffer(gd, IndexElementSize.SixteenBits, idx.Length, BufferUsage.WriteOnly);
        _ib.SetData(idx);
    }

    public void Bind(GraphicsDevice gd)
    {
        gd.SetVertexBuffer(_vb);
        gd.Indices = _ib;
    }

    public void Draw(GraphicsDevice gd)
    {
        gd.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, _primitiveCount);
    }

    public void Dispose()
    {
        _ib?.Dispose();
        _vb?.Dispose();
    }
}

/// <summary>Manages the pulse Effect and draws many tubes.</summary>
public sealed class TubeRenderer : IDisposable
{
    readonly GraphicsDevice _gd;
    readonly Effect _pulseFx;
    readonly BasicEffect _baseFx;

    public TubeRenderer(GraphicsDevice gd, ContentManager content)
    {
        _gd = gd;
        _pulseFx = content.Load<Effect>("Pulse");

        _baseFx = new BasicEffect(gd)
        {
            TextureEnabled = false,
            LightingEnabled = true,
            PreferPerPixelLighting = true,
        };
    }

    public void Draw(IReadOnlyList<Tube> tubes, Matrix view, Matrix projection, float timeSeconds)
    {
        // ---------- BASE PASS (solid) ----------
        _gd.BlendState = BlendState.Opaque;
        _gd.DepthStencilState = DepthStencilState.Default;
        _gd.RasterizerState = RasterizerState.CullNone; // Culls none so inside of tight bends is visible

        _baseFx.View = view;
        _baseFx.Projection = projection;

        foreach (var tube in tubes)
        {
            // Material
            _baseFx.DiffuseColor = tube.Material.DiffuseColor;
            _baseFx.Alpha = tube.Material.Alpha;

            _baseFx.AmbientLightColor = tube.Material.AmbientLight;

            _baseFx.DirectionalLight0.Enabled = true;
            _baseFx.DirectionalLight0.Direction = tube.Material.DirectionalLightDir;
            _baseFx.DirectionalLight0.DiffuseColor = tube.Material.DirectionalLightColor;
            _baseFx.SpecularPower = tube.Material.SpecularPower;

            _baseFx.World = tube.Transform.ToWorld();

            foreach (var pass in _baseFx.CurrentTechnique.Passes)
            {
                pass.Apply();
                tube.Bind(_gd);
                tube.Draw(_gd);
            }
        }

        // ---------- GLOW PASS (additive emissive) ----------
        _gd.BlendState = BlendState.Additive;
        _gd.DepthStencilState = DepthStencilState.DepthRead; // read depth from base, don’t overwrite
        _gd.RasterizerState = RasterizerState.CullNone;

        foreach (var tube in tubes)
        {
            _pulseFx.Parameters["World"]?.SetValue(tube.Transform.ToWorld());
            _pulseFx.Parameters["View"]?.SetValue(view);
            _pulseFx.Parameters["Projection"]?.SetValue(projection);

            _pulseFx.Parameters["TimeSec"]?.SetValue(timeSeconds);
            _pulseFx.Parameters["Speed"]?.SetValue(tube.Pulse.Speed);
            _pulseFx.Parameters["PulseWidth"]?.SetValue(tube.Pulse.PulseWidth);
            _pulseFx.Parameters["Softness"]?.SetValue(tube.Pulse.Softness);
            _pulseFx.Parameters["GlowColor"]?.SetValue(tube.Pulse.GlowColor);
            _pulseFx.Parameters["GlowIntensity"]?.SetValue(tube.Pulse.GlowIntensity);
            _pulseFx.Parameters["PulseCount"]?.SetValue(tube.Pulse.PulseCount);
            _pulseFx.Parameters["PulseOffset"]?.SetValue(tube.Pulse.OffsetsArray());
            _pulseFx.Parameters["Expand"]?.SetValue(tube.Pulse.GlowShellOffset);

            foreach (var pass in _pulseFx.CurrentTechnique.Passes)
            {
                pass.Apply();
                tube.Bind(_gd);
                tube.Draw(_gd);
            }
        }
    }

    public void Dispose()
    {
        _pulseFx?.Dispose();
        _baseFx?.Dispose();
    }
}