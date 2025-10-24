using Microsoft.Xna.Framework.Input;

namespace MonoGame.Host
{
    public interface IKeyboard
    {
        KeyboardState GetState();
    }
}