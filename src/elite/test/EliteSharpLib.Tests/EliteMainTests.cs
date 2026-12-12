// 'Elite - The Sharp Kind' - Andy Hawkins 2023-2026.
// 'Elite - The New Kind' - C.J.Pinder 1999-2001.
// Elite (C) I.Bell & D.Braben 1984.

using EliteSharpLib.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SharpKind.Abstraction;

namespace EliteSharpLib.Tests;

[Trait("Level", "Integration")]
public class EliteMainTests
{
    [Fact]
    public void ConstructAndUpdateWithFakeAbstractionSucceeds()
    {
        // The same DI composition SDLProgram.Main builds, with IAbstraction swapped for a fake so no SDL window/sound/keyboard is needed.
        string configDirectory = Path.Combine(Path.GetTempPath(), "EliteMainTests_" + Guid.NewGuid().ToString("N"));
        try
        {
            ServiceCollection services = new();
            _ = services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
            _ = services.AddSingleton<IAbstraction>(_ => new FakeAbstraction());
            _ = services.AddSingleton(sp => sp.GetRequiredService<IAbstraction>().Graphics);
            _ = services.AddSingleton(sp => sp.GetRequiredService<IAbstraction>().Layout);
            _ = services.AddSingleton(sp => sp.GetRequiredService<IAbstraction>().Sound);
            _ = services.AddSingleton(sp => sp.GetRequiredService<IAbstraction>().Keyboard);
            _ = services.AddSingleton(sp => sp.GetRequiredService<IAbstraction>().Gamepad);
            _ = services.AddSingleton(_ => TestAssets.Locator());
            _ = services.AddEliteConfig(configDirectory);
            _ = services.AddEliteControls(configDirectory);
            _ = services.AddEliteMain(EliteServiceCollectionExtensions.LoadRendition("16-bit", NullLoggerFactory.Instance));

            using ServiceProvider provider = services.BuildServiceProvider();

            // Act
            EliteMain game = provider.GetRequiredService<EliteMain>();
            game.Update();

            // Assert
            Assert.True(game.IsRunning);
        }
        finally
        {
            if (Directory.Exists(configDirectory))
            {
                Directory.Delete(configDirectory, recursive: true);
            }
        }
    }
}
