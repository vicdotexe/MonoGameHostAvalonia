using Microsoft.Xna.Framework.Input;

namespace MonoGame.Host;

public class DefaultKeyStateProvider : IKeyboard
{
    public KeyboardState GetState() => Keyboard.GetState();

}