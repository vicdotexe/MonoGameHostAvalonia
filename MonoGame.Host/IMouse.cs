using Microsoft.Xna.Framework.Input;

namespace MonoGame.Host
{
    public interface IMouse
    {
        MouseState GetState();
        void SetPosition(int x, int y);
    }
}