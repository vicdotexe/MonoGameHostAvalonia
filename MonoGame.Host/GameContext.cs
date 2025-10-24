using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace MonoGame.Host;

public record GameContext
{
    public required IGraphicsDeviceService GraphicsDeviceService { get; init; }
    public required IWindow Window { get; init; }
    public required IKeyboard Keyboard { get; init; }
    public required IMouse Mouse { get; init; }
}