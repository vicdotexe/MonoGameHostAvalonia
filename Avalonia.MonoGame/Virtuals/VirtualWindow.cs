using Microsoft.Xna.Framework;

using MonoGame.Host;

namespace Avalonia.MonoGame.Virtuals;

public class VirtualWindow : IWindow
{
    public event ClientSizeChangedArgs? ClientSizeChanged;
    public Rectangle ClientBounds { get; private set; }

    public VirtualWindow(MonoGameControl control)
    {
        control.SizeChanged += (_, args) =>
        {
            ClientBounds = new(0,0,(int)args.NewSize.Width, (int)args.NewSize.Height);
            ClientSizeChanged?.Invoke((int)args.NewSize.Width, (int)args.NewSize.Height);
        };
    }
}