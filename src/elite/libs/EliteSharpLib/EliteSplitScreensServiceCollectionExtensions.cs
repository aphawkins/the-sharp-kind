// 'Elite - The Sharp Kind' - Andy Hawkins 2023-2026.
// 'Elite - The New Kind' - C.J.Pinder 1999-2001.
// Elite (C) I.Bell & D.Braben 1984.

using EliteSharp.Abstractions.Views;
using EliteSharpLib.Config;
using EliteSharpLib.Conflict;
using EliteSharpLib.Controls;
using EliteSharpLib.Graphics;
using EliteSharpLib.Missions;
using EliteSharpLib.Renditions;
using EliteSharpLib.Save;
using EliteSharpLib.Ships;
using EliteSharpLib.Trader;
using EliteSharpLib.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SharpKind.Audio;
using SharpKind.Config;
using SharpKind.Input;

namespace EliteSharpLib;

// Split from EliteServiceCollectionExtensions, and split further below, to stay under CA1506's class-coupling limit.
// No tier branch here: view selection happens when the rendition loads.
internal static class EliteSplitScreensServiceCollectionExtensions
{
    internal static void AddSplitScreens(this IServiceCollection services)
    {
        services.AddSplitConsoleScreens();
        services.AddSplitStatusScreens();
        services.AddSplitMenuScreens();
        services.AddSplitTextEntryScreens();
        services.AddSplitAnimatedScreens();
    }

    // The four cockpit windows share one PilotController, differing only in facing, so PopulateScreens calls this for each directly.
    internal static PilotController CreatePilotController(IServiceProvider sp, PilotDirection direction)
        => new(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<EliteControlMap>(),
            sp.GetRequiredService<HyperspaceCommand>(),
            sp.GetRequiredService<Pilot>(),
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<Stars>(),
            sp.GetRequiredService<Space>(),
            sp.GetRequiredService<Combat>(),
            direction,
            sp.GetRequiredService<IEliteDraw>(),
            sp.GetRequiredService<IView<PilotModel>>());

    // The screens the commander drives: charts, status, and the menus.
    private static void AddSplitConsoleScreens(this IServiceCollection services)
    {
        // Shared by the cockpit windows and both charts: each reads the hyperspace key.
        _ = services.AddSingleton(sp => new HyperspaceCommand(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<EliteControlMap>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<Space>()));

        _ = services.AddSingleton(sp => sp.GetRequiredService<RenditionRegistry>().View<GalacticChartModel>());
        _ = services.AddSingleton(sp => new GalacticChartController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<EliteControlMap>(),
            sp.GetRequiredService<HyperspaceCommand>(),
            sp.GetRequiredService<PlanetController>(),
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<IView<GalacticChartModel>>()));

        _ = services.AddSingleton(sp => sp.GetRequiredService<RenditionRegistry>().View<ShortRangeChartModel>());
        _ = services.AddSingleton(sp => new ShortRangeChartController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<IEliteDraw>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<EliteControlMap>(),
            sp.GetRequiredService<HyperspaceCommand>(),
            sp.GetRequiredService<PlanetController>(),
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<IView<ShortRangeChartModel>>()));

        _ = services.AddSingleton(sp => sp.GetRequiredService<RenditionRegistry>().View<QuitModel>());
        _ = services.AddSingleton(sp => new QuitController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<IView<QuitModel>>()));

        _ = services.AddSingleton(sp => sp.GetRequiredService<RenditionRegistry>().View<Intro1Model>());
        _ = services.AddSingleton(sp => new Intro1Controller(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<AudioController>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<Combat>(),
            sp.GetRequiredService<Universe>(),
            sp.GetRequiredService<IShipFactory>(),
            sp.GetRequiredService<IView<Intro1Model>>(),
            sp.GetRequiredService<ILoggerFactory>().CreateLogger<Intro1Controller>()));
    }

    // Split from AddSplitConsoleScreens: their 8-bit views pushed it over CA1506's per-method limit.
    private static void AddSplitStatusScreens(this IServiceCollection services)
    {
        _ = services.AddSingleton(sp => sp.GetRequiredService<RenditionRegistry>().View<CommanderStatusModel>());
        _ = services.AddSingleton(sp => new CommanderStatusController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<Trade>(),
            sp.GetRequiredService<PlanetController>(),
            sp.GetRequiredService<Universe>(),
            sp.GetRequiredService<IView<CommanderStatusModel>>()));

        // The inventory has no view of its own: rendition supplies the style, the game builds the list.
        _ = services.AddSingleton(sp => new InventoryController(
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<Trade>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<IBaseView>(),
            sp.GetRequiredService<IEliteDraw>(),
            sp.GetRequiredService<RenditionRegistry>().InventoryListStyle));

        _ = services.AddSingleton(sp => sp.GetRequiredService<RenditionRegistry>().View<PlanetDataModel>());
        _ = services.AddSingleton(sp => new PlanetDataController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<PlanetController>(),
            sp.GetRequiredService<RNG>(),
            sp.GetRequiredService<MissionRunner>(),
            sp.GetRequiredService<IView<PlanetDataModel>>()));
    }

    // The settings pair share one SettingsListStyle registration.
    private static void AddSplitMenuScreens(this IServiceCollection services)
    {
        _ = services.AddSingleton(sp => sp.GetRequiredService<RenditionRegistry>().View<OptionsModel>());
        _ = services.AddSingleton(sp => new OptionsController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<IView<OptionsModel>>()));

        _ = services.AddSingleton(sp => sp.GetRequiredService<RenditionRegistry>().View<CreditsModel>());
        _ = services.AddSingleton(sp => new CreditsController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<IView<CreditsModel>>()));

        // The market has no view of its own: rendition supplies the style, the game builds the list.
        _ = services.AddSingleton(sp => new MarketController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<Trade>(),
            sp.GetRequiredService<PlanetController>(),
            sp.GetRequiredService<IBaseView>(),
            sp.GetRequiredService<IEliteDraw>(),
            sp.GetRequiredService<RenditionRegistry>().MarketListStyle));

        _ = services.AddSingleton(sp => sp.GetRequiredService<RenditionRegistry>().View<EquipmentModel>());
        _ = services.AddSingleton(sp => new EquipmentController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<PlayerShip>(),
            sp.GetRequiredService<Trade>(),
            sp.GetRequiredService<ScannerController>(),
            sp.GetRequiredService<IView<EquipmentModel>>()));

        // The settings screens have no view: the rendition contributes only the style.
        _ = services.AddSingleton(sp => sp.GetRequiredService<RenditionRegistry>().SettingsListStyle);
        _ = services.AddSingleton(sp => new SettingsController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<Space>(),
            sp.GetRequiredService<ConfigFile<EliteConfig>>(),
            sp.GetRequiredService<RenditionRegistry>().BaseView,
            sp.GetRequiredService<IEliteDraw>(),
            sp.GetRequiredService<SettingsListStyle>()));
        _ = services.AddSingleton(sp => new EngineSettingsController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<Space>(),
            sp.GetRequiredService<AudioController>(),
            sp.GetRequiredService<ConfigFile<EliteConfig>>(),
            sp.GetRequiredService<InstalledRenditions>(),
            sp.GetRequiredService<IGamepad>(),
            sp.GetRequiredService<RenditionRegistry>().BaseView,
            sp.GetRequiredService<IEliteDraw>(),
            sp.GetRequiredService<SettingsListStyle>()));
    }

    // The name-typing screens: load and save commander.
    private static void AddSplitTextEntryScreens(this IServiceCollection services)
    {
        _ = services.AddSingleton(sp => sp.GetRequiredService<RenditionRegistry>().View<LoadCommanderModel>());
        _ = services.AddSingleton(sp => new LoadCommanderController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<SaveFile>(),
            sp.GetRequiredService<IView<LoadCommanderModel>>()));

        _ = services.AddSingleton(sp => sp.GetRequiredService<RenditionRegistry>().View<SaveCommanderModel>());
        _ = services.AddSingleton(sp => new SaveCommanderController(
            sp.GetRequiredService<GameState>(),
            sp.GetRequiredService<IKeyboard>(),
            sp.GetRequiredService<SaveFile>(),
            sp.GetRequiredService<IView<SaveCommanderModel>>()));
    }
}
