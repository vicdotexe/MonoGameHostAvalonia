using GameImpl.Components;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

using MonoGame.Host;

namespace GameImpl;

public class BasicPyramidExample : IGame
{
    private GraphicsDevice GraphicsDevice { get; }

    private ColoredPyramid _pyramid;
    private float _t;
    private float _speed;

    public BasicPyramidExample(GameContext context)
    {
        GraphicsDevice = context.GraphicsDeviceService.GraphicsDevice;
        _speed = Random.Shared.Next(1, 3);
    }

    public void Initialize()
    {
        
    }

    public void LoadContent()
    {
        _pyramid = new(GraphicsDevice);
    }

    public void Update(GameTime gameTime)
    {
        _t += (float)gameTime.ElapsedGameTime.TotalSeconds * _speed;
        _pyramid.Transform.Rotation = new Vector3(_t * 0.5f, _t * 0.9f, 0f);
    }

    public void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);
        GraphicsDevice.BlendState = BlendState.Opaque;
        GraphicsDevice.DepthStencilState = DepthStencilState.Default;

        _pyramid.View = Matrix.CreateLookAt(new Vector3(0, 0.7f, 3.5f), Vector3.Zero, Vector3.Up);
        _pyramid.Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(60f), GraphicsDevice.Viewport.AspectRatio, 0.1f, 100f);
        _pyramid.Draw();
    }
}
