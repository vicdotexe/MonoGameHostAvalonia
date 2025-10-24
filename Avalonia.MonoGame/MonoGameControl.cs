using System.Diagnostics;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.MonoGame.Virtuals;
using Avalonia.Platform;
using Avalonia.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Host;

namespace Avalonia.MonoGame;

public class MonoGameControl : Control
{
    public static readonly StyledProperty<Brush?> BackgroundProperty =
        AvaloniaProperty.Register<MonoGameControl, Brush?>(nameof(Background), new SolidColorBrush(Colors.CornflowerBlue));

    public Brush? Background { get => GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    public static readonly StyledProperty<double> TargetFpsProperty =
                AvaloniaProperty.Register<MonoGameControl, double>(nameof(TargetFps), 60);

    public double TargetFps { get => GetValue(TargetFpsProperty); set => SetValue(TargetFpsProperty, value); }

    public static readonly StyledProperty<IGame?> GameProperty =
        AvaloniaProperty.Register<MonoGameControl, IGame?>(nameof(Background));

    public IGame? Game
    {
        get => GetValue(GameProperty);
        set => SetValue(GameProperty, value);
    }

    public GameContext GameContext { get; }

    public event EventHandler? BeforeUpdate;

    private GraphicsDevice GraphicsDevice { get; }
    private IKeyboard Keyboard { get; }
    private VirtualMouse Mouse { get; }
    private IWindow Window { get; }

    private readonly Stopwatch _gameTimer = new();
    private readonly GameTime _gameTime = new();
    private bool _gameNeedsInitialized;

    private byte[] _buffer = [];
    private WriteableBitmap? _writableBitmap;
    private readonly PeriodicTimer _loopTimer;

    public MonoGameControl()
    {
        if (Design.IsDesignMode)
        {
            return;
        }

        this.ClipToBounds = true;

        TargetFpsProperty.Changed.AddClassHandler<MonoGameControl, double>((x, e) =>
        {
            x._loopTimer.Period = TimeSpan.FromSeconds(1.0 / e.NewValue.Value);
        });

        GameProperty.Changed.AddClassHandler<MonoGameControl, IGame?>((x, e) =>
        {
            x._gameNeedsInitialized = true;
        });

        _loopTimer = new PeriodicTimer(TimeSpan.FromSeconds(1.0 / TargetFps));

        GraphicsDevice = MonoGameBootstrapper.GraphicsDeviceService.GraphicsDevice;
        Keyboard = new DefaultKeyStateProvider();
        Mouse = new VirtualMouse(this);
        Window = new VirtualWindow(this);

        GameContext = new GameContext
        {
            GraphicsDeviceService = MonoGameBootstrapper.GraphicsDeviceService,
            Keyboard = Keyboard,
            Mouse = Mouse,
            Window = Window
        };
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        if (Design.IsDesignMode)
        {
            return;
        }

        _ = Loop(CancellationToken.None);

        async Task Loop(CancellationToken token)
        {
            while (await _loopTimer.WaitForNextTickAsync(token))
            {
                await Dispatcher.UIThread.InvokeAsync(RunSingleFrame, DispatcherPriority.Background);
            }
        }
    }

    public override void Render(DrawingContext context)
    {
        if (Background is not null)
        {
            context.DrawRectangle(Background, null, new Rect(Bounds.Size));
        }

        if (_writableBitmap is not null)
        {
            context.DrawImage(_writableBitmap, new Rect(_writableBitmap.Size));
        }
    }

    private void EnsureSizes(Size size)
    {
        int width = Math.Max(1, (int)size.Width);
        int height = Math.Max(1, (int)size.Height);

        MonoGameBootstrapper.EnsureDeviceSize(width, height);

        if (Game is null)
        {
            _writableBitmap?.Dispose();
            _writableBitmap = null;
            return;
        }

        var currentWidth = _writableBitmap?.PixelSize.Width ?? 1;
        var currentHeight = _writableBitmap?.PixelSize.Height ?? 1;
        if (_writableBitmap is null || currentWidth < width || currentHeight < height)
        {
            _writableBitmap?.Dispose();
            _writableBitmap = new(
                size: new PixelSize(Math.Max(currentWidth, width), Math.Max(currentHeight, height)),
                dpi: new Vector(96d, 96d),
                format: PixelFormat.Rgba8888,
                alphaFormat: AlphaFormat.Opaque);
        }
    }

    private void RunSingleFrame()
    {
        if (Game is not { } game)
        {
            return;
        }

        if (_gameNeedsInitialized)
        {
            _gameTimer.Restart();
            game.Initialize();
            game.LoadContent();
            _gameNeedsInitialized = false;
        }

        _gameTime.ElapsedGameTime = _gameTimer.Elapsed;
        _gameTimer.Restart();
        _gameTime.TotalGameTime += _gameTime.ElapsedGameTime;

        Mouse.Capture();
        BeforeUpdate?.Invoke(this, EventArgs.Empty);

        EnsureSizes(Bounds.Size);
        using (MonoGameBootstrapper.DeviceLock.EnterScope())
        {
            GraphicsDevice.Viewport = new Viewport(0, 0, (int)Bounds.Width, (int)Bounds.Height);

            game.Update(_gameTime);
            game.Draw(_gameTime);

            if (_writableBitmap is not null)
            {
                ExtractFrame(GraphicsDevice, _writableBitmap, false);
            }
        }
        InvalidateVisual();
    }

    private unsafe void ExtractFrame(GraphicsDevice device, WriteableBitmap wb, bool glFlip)
    {
        int usedW = (int)Bounds.Width;
        int usedH = (int)Bounds.Height;
        // Clamp used area to WB bounds
        int capW = wb.PixelSize.Width;
        int capH = wb.PixelSize.Height;
        usedW = Math.Min(Math.Max(0, usedW), capW);
        usedH = Math.Min(Math.Max(0, usedH), capH);

        // Stage only what we actually need to copy
        int srcStride = usedW * 4;
        int bytes = srcStride * usedH;
        if (_buffer.Length < bytes) Array.Resize(ref _buffer, bytes);

        // Read just the used region from the backbuffer
        if (usedW > 0 && usedH > 0)
        {
            var rect = new Microsoft.Xna.Framework.Rectangle(0, 0, usedW, usedH);
            device.GetBackBufferData(rect, _buffer, 0, bytes);
        }

        using var lfb = wb.Lock();
        byte* dstBase = (byte*)lfb.Address;
        int dstStride = lfb.RowBytes;

        fixed (byte* srcBase = _buffer)
        {
            // 1) Copy the used area row-by-row
            if (usedW > 0 && usedH > 0)
            {
                if (!glFlip)
                {
                    byte* s = srcBase;
                    for (int y = 0; y < usedH; y++)
                    {
                        Buffer.MemoryCopy(s, dstBase + y * dstStride, dstStride, srcStride);
                        s += srcStride;

                        // zero the tail of the row (pixels beyond usedW up to capacity width)
                        int tail = dstStride - srcStride;
                        if (tail > 0) ZeroBytes(dstBase + y * dstStride + srcStride, tail);
                    }
                }
                else
                {
                    for (int y = 0; y < usedH; y++)
                    {
                        byte* s = srcBase + (usedH - 1 - y) * srcStride;
                        Buffer.MemoryCopy(s, dstBase + y * dstStride, dstStride, srcStride);

                        int tail = dstStride - srcStride;
                        if (tail > 0) ZeroBytes(dstBase + y * dstStride + srcStride, tail);
                    }
                }
            }

            // 2) Clear the remaining rows (from usedH to capacity height) to transparent
            int remainingRows = capH - usedH;
            if (remainingRows > 0)
            {
                byte* rowPtr = dstBase + usedH * dstStride;
                ZeroBytes(rowPtr, remainingRows * dstStride);
            }
        }

        // local helper: zero memory (transparent premultiplied)
        static unsafe void ZeroBytes(void* ptr, int count)
        {
            Unsafe.InitBlockUnaligned(ptr, 0, (uint)count);
        }
    }
}
