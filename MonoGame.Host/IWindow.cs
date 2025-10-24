using Microsoft.Xna.Framework;

namespace MonoGame.Host
{
    public interface IWindow
    {
        event ClientSizeChangedArgs? ClientSizeChanged;
        Rectangle ClientBounds { get; }
    }
}