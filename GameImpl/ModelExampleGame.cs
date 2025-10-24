using GameImpl.Components;
using GameImpl.Components.Tubes;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

using MonoGame.Host;

namespace GameImpl;

public sealed class ModelExampleGame : IGame
{
    private readonly GraphicsDevice _gd;
    private readonly IWindow _window;
    private readonly IMouse _mouse;
    private readonly ContentManager _content;
    private readonly FpsCamera _camera;

    private List<ModelInstance> _models = [];
    private List<Tube> _tubes = [];
    private TubeRenderer _tubeRenderer;

    public ModelExampleGame(
        GraphicsDevice graphicsDevice, 
        IMouse mouse, 
        IWindow window, 
        ContentManager contentManager, 
        FpsCamera camera, 
        TubeRenderer tubeRenderer)
    {
        _gd = graphicsDevice;
        _content = contentManager;
        _camera = camera;
        _tubeRenderer = tubeRenderer;
        _mouse = mouse;
        _window = window;
        _window.ClientSizeChanged += (width, height) =>
        {
            _gd.Viewport = new Viewport(0, 0, width, height);
            _camera.SetProjection(_gd.Viewport.AspectRatio);
        };
    }

    public void Initialize()
    {
        _camera.Transform.Position = new(0, 1.5f, -4);
        _camera.SetProjection(_gd.Viewport.AspectRatio);

        Rectangle windowBounds = _window.ClientBounds;
        _mouse.SetPosition(windowBounds.Width / 2, windowBounds.Height / 2);
    }

    public void LoadContent()
    {
        Model bikeModel = _content.Load<Model>("bmx1");

        ModelInstance bikeInstance = new(bikeModel)
        {
            Transform =
            {
                Position = new Vector3(0, 0, 0),
                Rotation = Vector3.Zero,
                Scale = Vector3.One
            }
        };

        List<Vector3> tubePoints =
        [
            new(-2, 0, -2),
            new(-1, 0.2f, 0),
            new(0, 0.8f, 1),
            new(1, 0.2f, 0),
            new(2, 0, -2)
        ];

        Tube tube = BuildTube(tubePoints, _gd);
        tube.Transform.Parent = bikeInstance.Transform;
        tube.Transform.Position = new(0, 2, 1);

        _tubes = [tube];
        _models = [bikeInstance];
    }

    private Tube BuildTube(IList<Vector3> pathPoints, GraphicsDevice graphicsDevice)
    {
        List<Vector3> sampled = PathSampler.SampleCatmullRom(pathPoints, samplesPerSegment: 12);
        Tube tube = new(graphicsDevice, sampled, radius: 0.06f, slices: 18);
        tube.Pulse = TubePulseSettings.Default with { PulseCount = 2, Offset0 = 0.0f, Offset1 = 0.45f };
        tube.Pulse.GlowShellOffset = 0.01f * 0.06f;
        return tube;
    }

    public void Update(GameTime gameTime)
    {
        foreach (ModelInstance inst in _models)
            inst.Transform.Rotation += new Vector3(0, 0.30f * (float)gameTime.ElapsedGameTime.TotalSeconds, 0);

        _camera.Update(gameTime);
    }

    public void Draw(GameTime gameTime)
    {
        _gd.Clear(Color.CornflowerBlue);

        _gd.DepthStencilState = DepthStencilState.Default;
        _gd.BlendState = BlendState.AlphaBlend;
        _gd.SamplerStates[0] = SamplerState.AnisotropicWrap;
        _gd.RasterizerState = RasterizerState.CullCounterClockwise;

        foreach (ModelInstance inst in _models)
            inst.Draw(_camera.View, _camera.Projection);

        _gd.BlendState = BlendState.Additive;
        _gd.DepthStencilState = DepthStencilState.DepthRead;
        _gd.RasterizerState = RasterizerState.CullNone;

        float t = (float)gameTime.TotalGameTime.TotalSeconds;
        _tubeRenderer.Draw(_tubes, _camera.View, _camera.Projection, t);
    }

    public static IGame Build(GameContext ctx)
    {
        ServiceCollection services = new();

        services.AddSingleton(ctx.GraphicsDeviceService);
        services.AddSingleton(ctx.Window);
        services.AddSingleton(ctx.Keyboard);
        services.AddSingleton(ctx.Mouse);

        services.AddSingleton(sp => new ContentManager(sp.GetRequiredService<IServiceProvider>(), "Content"));

        services.AddSingleton(sp => sp.GetRequiredService<IGraphicsDeviceService>().GraphicsDevice);

        services.AddSingleton<FpsCamera>();
        services.AddSingleton<IGame, ModelExampleGame>();
        services.AddSingleton<TubeRenderer>();

        return services.BuildServiceProvider().GetRequiredService<IGame>();
    }
}