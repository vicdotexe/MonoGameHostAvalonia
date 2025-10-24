using Microsoft.Xna.Framework.Input;

namespace MonoGame.Host
{
    internal class DefaultMouseStateProvider : IMouse
    {
        public MouseState GetState() => Mouse.GetState();
        public void SetPosition(int x, int y)
        {
            Mouse.SetPosition(x, y);
        }
    }
}