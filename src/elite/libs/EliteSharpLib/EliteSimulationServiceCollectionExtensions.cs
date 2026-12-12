// 'Elite - The Sharp Kind' - Andy Hawkins 2023-2026.
// 'Elite - The New Kind' - C.J.Pinder 1999-2001.
// Elite (C) I.Bell & D.Braben 1984.

using EliteSharp.Abstractions.Renditions;
using EliteSharp.Abstractions.Views;
using EliteSharpLib.Audio;
using EliteSharpLib.Config;
using EliteSharpLib.Conflict;
using EliteSharpLib.Graphics;
using EliteSharpLib.Missions;
using EliteSharpLib.Renditions;
using EliteSharpLib.Save;
using EliteSharpLib.Ships;
using EliteSharpLib.Trader;
using EliteSharpLib.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharpKind.Abstraction.Config;
using SharpKind.Audio;
using SharpKind.Config;

namespace EliteSharpLib;

// The services that run the flight itself. Apart from the rest of the wiring to keep each class's coupling low.
internal static class EliteSimulationServiceCollectionExtensions
{
    internal static void AddEliteSimulation(this IServiceCollection services)
    {
        _ = services.AddSingleton(sp => new Universe(sp.GetRequiredService<IShipFactory>(), sp.GetRequiredService<RNG>()));
        _ = services.AddSingleton(sp => new Stars(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<IEliteDraw>(),
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<RenditionRegistry>().Starfield));
        _ = services.AddSingleton(sp =>
        {
            SoundConfigSettings config = sp.GetRequiredService<GameState>().Config.Engine.Sound;
            return new AudioController(
                sp.GetRequiredService<ISound>(),
                BuildEliteSfx(),
                new() { MusicOn = config.Music, EffectsOn = config.Effects },
                sp.GetRequiredService<ILoggerFactory>().CreateLogger<AudioController>());
        });
        _ = services.AddSingleton(sp => new Pilot(
            sp.GetRequiredService<IEliteDraw>(),
            sp.GetRequiredService<AudioController>(),
            sp.GetRequiredService<Universe>(),
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<GameState>()));
        _ = services.AddSingleton(sp => new Combat(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<AudioController>(),
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<Trade>(),
            sp.GetRequiredService<Pilot>(),
            sp.GetRequiredService<Universe>(),
            sp.GetRequiredService<IEliteDraw>(),
            sp.GetRequiredService<IRendition>(),
            sp.GetRequiredService<IShipFactory>(),
            sp.GetRequiredService<RNG>(),
            sp.GetRequiredService<MissionRunner>(),
            sp.GetRequiredService<ILoggerFactory>().CreateLogger<Combat>()));
        _ = services.AddSingleton(sp => new SaveFile(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<Trade>(),
            sp.GetRequiredService<PlanetController>(),
            sp.GetRequiredService<MissionRegistry>(),
            sp.GetRequiredService<ConfigFile<EliteConfig>>().BaseDirectory,
            sp.GetRequiredService<ILoggerFactory>().CreateLogger<SaveFile>()));

        AddSpace(services);
    }

    private static void AddSpace(IServiceCollection services)
    {
        _ = services.AddSingleton(sp => new Space(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<AudioController>(),
            sp.GetRequiredService<Pilot>(),
            sp.GetRequiredService<Combat>(),
            sp.GetRequiredService<Trade>(),
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<PlanetController>(),
            sp.GetRequiredService<Stars>(),
            sp.GetRequiredService<Universe>(),
            sp.GetRequiredService<IEliteDraw>(),
            sp.GetRequiredService<IRendition>(),
            sp.GetRequiredService<RNG>(),
            sp.GetRequiredService<ILoggerFactory>().CreateLogger<Space>()));
        _ = services.AddSingleton(sp => new ScannerController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<Universe>(),
            sp.GetRequiredService<Combat>(),
            sp.GetRequiredService<IView<ScannerModel>>()));
    }

    // Moved from EliteMain. Improving it is on the backlog.
    private static Dictionary<string, SfxSample> BuildEliteSfx()
        => new(StringComparer.Ordinal)
    {
        { nameof(SoundEffect.Launch), new(32) },
        { nameof(SoundEffect.Crash), new(7) },
        { nameof(SoundEffect.Dock), new(36) },
        { nameof(SoundEffect.Gameover), new(24) },
        { nameof(SoundEffect.Pulse), new(4) },
        { nameof(SoundEffect.HitEnemy), new(4) },
        { nameof(SoundEffect.Explode), new(23) },
        { nameof(SoundEffect.Ecm), new(23) },
        { nameof(SoundEffect.Missile), new(25) },
        { nameof(SoundEffect.Hyperspace), new(37) },
        { nameof(SoundEffect.IncomingFire1), new(4) },
        { nameof(SoundEffect.IncomingFire2), new(5) },
        { nameof(SoundEffect.Beep), new(2) },
        { nameof(SoundEffect.Boop), new(7) },
    };
}
