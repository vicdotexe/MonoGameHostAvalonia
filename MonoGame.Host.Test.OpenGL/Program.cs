using GameImpl;
using MonoGame.Host;

using var host = GameHost.Create(ModelExampleGame.Build);

host.Run();