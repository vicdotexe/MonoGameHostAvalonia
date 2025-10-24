using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GameImpl.Components;

public sealed class ColoredPyramid : IDisposable
{
    private readonly GraphicsDevice _graphicsDevice;
    private readonly BasicEffect _effect;

    private readonly VertexPositionColor[] _verts;
    private readonly short[] _indices;

    public Transform Transform { get; } = new();
    public Matrix View { get; set; } = Matrix.Identity;
    public Matrix Projection { get; set; } = Matrix.Identity;

    public ColoredPyramid(GraphicsDevice graphicsDevice)
    {
        _graphicsDevice = graphicsDevice;

        // Geometry
        var v0 = new Vector3(0f, 1f, 0f);
        var v1 = new Vector3(-1f, -1f, -1f);
        var v2 = new Vector3(1f, -1f, -1f);
        var v3 = new Vector3(0f, -1f, 1f);

        _verts =
        [
            new VertexPositionColor(v0, Color.Red),
            new VertexPositionColor(v1, Color.Lime),
            new VertexPositionColor(v2, Color.DodgerBlue),
            new VertexPositionColor(v3, Color.Yellow)
        ];

        _indices =
        [
            0, 1, 2,
            0, 2, 3,
            0, 3, 1,
            1, 3, 2
        ];

        _effect = new BasicEffect(_graphicsDevice)
        {
            VertexColorEnabled = true,
            LightingEnabled = false,
        };
    }

    public void Draw()
    {
        _effect.World = Transform.ToWorld();
        _effect.View = View;
        _effect.Projection = Projection;

        foreach (var pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _graphicsDevice.DrawUserIndexedPrimitives(
                primitiveType: PrimitiveType.TriangleList,
                vertexData: _verts,
                vertexOffset: 0,
                numVertices: _verts.Length,
                indexData: _indices,
                indexOffset: 0,
                primitiveCount: _indices.Length / 3);
        }
    }

    public void Dispose()
    {
        _effect?.Dispose();
    }
}
