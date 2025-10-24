using Microsoft.Xna.Framework;

namespace MonoGame.Host
{
    public interface IGame
    {
        void Initialize();
        void LoadContent();
        void Update(GameTime gameTime);
        void Draw(GameTime gameTime);
    }
}