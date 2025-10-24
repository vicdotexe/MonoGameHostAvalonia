using Microsoft.Xna.Framework;

namespace MonoGame.Host
{
    internal class DefaultWindow : IWindow
    {
        public event ClientSizeChangedArgs? ClientSizeChanged;
        public Rectangle ClientBounds => new(Point.Zero, new(Window.ClientBounds.Width, Window.ClientBounds.Height));
        private GameWindow Window { get; }

        public DefaultWindow(GameWindow window)
        {
            Window = window;
            window.ClientSizeChanged += (_, _) => ClientSizeChanged?.Invoke(window.ClientBounds.Width, window.ClientBounds.Height);
        }
    }
}