using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MonoGame.Host
{
    public class GameHost : Game
    {
        private readonly Func<GameContext, IGame> _builder;
        private IGame? _game;
        private GameHost(Func<GameContext, IGame> builder)
        {
            _ = new GraphicsDeviceManager(this);
            _builder = builder;
        }
        protected override void Initialize()
        {
            GameContext context = new()
            {
                GraphicsDeviceService = Services.GetService<IGraphicsDeviceService>(),
                Window = new DefaultWindow(Window),
                Keyboard = new DefaultKeyStateProvider(),
                Mouse = new DefaultMouseStateProvider()
            };

            _game = _builder(context);
            _game.Initialize();
            _game.LoadContent();
        }

        protected override void Update(GameTime gameTime)
        {
            _game!.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            _game!.Draw(gameTime);
        }
        public static GameHost Create(Func<GameContext, IGame> builder)
        {
            return new(builder);
        }
    }
}