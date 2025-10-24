using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Avalonia.MonoGame;

public static class MonoGameBootstrapper
{

    private static BootstrapperGame? _game;

    public static readonly Lock DeviceLock = new();

    public static IGraphicsDeviceService GraphicsDeviceService => _game?.GraphicsDeviceService ??
                                                            throw new InvalidOperationException(
                                                                $"{nameof(MonoGameBootstrapper)} must be initialized");

    public static void EnsureDeviceSize(int width, int height)
    {
        using (DeviceLock.EnterScope())
        {
            var currentWidth = GraphicsDeviceService.GraphicsDevice.PresentationParameters.BackBufferWidth;
            var currentHeight = GraphicsDeviceService.GraphicsDevice.PresentationParameters.BackBufferHeight;

            if (currentWidth < width || currentHeight < height)
            {
                GraphicsDeviceService.GraphicsDevice.Reset(new PresentationParameters
                {
                    BackBufferWidth = Math.Max(currentWidth, width),
                    BackBufferHeight = Math.Max(currentHeight, height),
                    BackBufferFormat = SurfaceFormat.Color,
                    DepthStencilFormat = DepthFormat.Depth24,
                    PresentationInterval = PresentInterval.Immediate,
                    IsFullScreen = false,
                    DeviceWindowHandle = IntPtr.Zero,
                    RenderTargetUsage = RenderTargetUsage.PlatformContents,
                });
            }
        }
    }

    public static void Initialize()
    {
        if (_game != null)
        {
            throw new InvalidOperationException($"{nameof(MonoGameBootstrapper)} is already initialized");
        }
        _game = new();
        _game.RunOneFrame();
    }

    private class BootstrapperGame : Game
    {
        public IGraphicsDeviceService GraphicsDeviceService { get; }

        public BootstrapperGame()
        {
            GraphicsDeviceService = new GraphicsDeviceManager(this);
        }
    }
}