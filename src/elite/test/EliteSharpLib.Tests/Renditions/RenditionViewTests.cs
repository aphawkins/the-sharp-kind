// 'Elite - The Sharp Kind' - Andy Hawkins 2023-2026.
// 'Elite - The New Kind' - C.J.Pinder 1999-2001.
// Elite (C) I.Bell & D.Braben 1984.

using System.Globalization;
using System.Numerics;
using EliteSharp.Abstractions.Renditions;
using EliteSharp.Abstractions.Ships;
using EliteSharp.Abstractions.Views;
using EliteSharp.Renditions.EightBit;
using EliteSharp.Renditions.SixteenBit;
using EliteSharpLib.Graphics;
using EliteSharpLib.Tests.Missions;
using EliteSharpLib.Views;
using SharpKind;
using SharpKind.Abstraction;
using SharpKind.Fakes.Input;
using SharpKind.Graphics;
using SharpKind.Graphics.Fakes;
using SharpKind.Graphics.Rendering;

namespace EliteSharpLib.Tests.Renditions;

/// <summary>
/// Every screen of every rendition, drawn once from a filled-in model.
/// </summary>
/// <remarks>
/// The 16-bit tier got its cover incidentally, from the golden traces and the
/// headless harness, which draw whatever the game happens to reach. The 8-bit
/// tier is loaded by neither, so nothing had ever drawn a single one of its
/// screens. These tests draw both tiers from the same table, so neither can
/// be the one that is only tested by accident.
/// <para>
/// The palette is the real one off disk, which is what makes a smoke test
/// worth running: a view naming a colour its own tier's palette does not
/// define throws, and nothing else would catch it.
/// </para>
/// </remarks>
[Trait("Level", "Integration")]
public class RenditionViewTests
{
    public static TheoryData<string> Renditions
        => ["8-bit", "16-bit"];

    // Models are filled in, not left at defaults: an empty list would let a smoke test pass without reaching the code.
    private static (Type Model, Action<ViewSet> Draw)[] Screens
        => [
        (typeof(CommanderStatusModel), DrawCommanderStatus),
        (typeof(CreditsModel), DrawCredits),
        (typeof(EquipmentModel), DrawEquipment),
        (typeof(EscapeCapsuleModel), DrawEscapeCapsule),
        (typeof(GalacticChartModel), DrawGalacticChart),
        (typeof(GameOverModel), DrawGameOver),
        (typeof(Intro1Model), DrawIntro1),
        (typeof(Intro2Model), DrawIntro2),
        (typeof(LoadCommanderModel), DrawLoadCommander),
        (typeof(OptionsModel), DrawOptions),
        (typeof(PilotModel), DrawPilot),
        (typeof(PlanetDataModel), DrawPlanetData),
        (typeof(QuitModel), DrawQuit),
        (typeof(SaveCommanderModel), DrawSaveCommander),
        (typeof(ScannerModel), DrawScanner),
        (typeof(ShortRangeChartModel), DrawShortRangeChart),
        ];

    // The break pattern is deliberately excluded: it draws into the universe layer and needs that
    // clip, since its widest ring reaches exactly ViewportHeight. BreakPatternTests covers it.
    private static (string Name, Action<ViewSet, IEliteDraw, IBaseView> Draw)[] Overlays
        => [
        ("DrawFps", (_, _, baseView) => baseView.DrawFps(60)),
        ("DrawInfoMessage", (_, _, baseView) => baseView.DrawInfoMessage("DOCKING COMPUTER ON")),
        ("DrawHyperspaceCountdown", (_, _, baseView) => baseView.DrawHyperspaceCountdown(4)),
        ];

    [Theory]
    [MemberData(nameof(Renditions))]
    public void EveryScreenDrawsWithoutFailing(string renditionName)
    {
        ViewSet views = CreateViews(renditionName, out _);

        foreach ((Type model, Action<ViewSet> draw) in Screens)
        {
            Exception? exception = Record.Exception(() => draw(views));
            Assert.True(exception is null, $"{renditionName} could not draw {model.Name}: {exception}");
        }
    }

    // A full-screen HUD layer removes the viewport clip stopping a screen painting into the console
    // band, so this draws with the clip left full screen and reports any pixel below the window
    // region. Real SoftwareGraphics, not RecordingGraphics: text must rasterise to have an extent.
    [Theory]
    [MemberData(nameof(Renditions))]
    public void NoScreenDrawsBelowTheWindowRegion(string renditionName)
    {
        List<string> overflows = [];

        foreach ((Type model, Action<ViewSet> draw) in Screens)
        {
            // The scanner is the console. Drawing below the window region is
            // its whole job, so it is the one screen this cannot ask about.
            if (model == typeof(ScannerModel))
            {
                continue;
            }

            string? overflow = MeasureOverflow(
                renditionName,
                (views, _, _) => draw(views));

            if (overflow is not null)
            {
                overflows.Add($"{model.Name}: {overflow}");
            }
        }

        string report = string.Join(Environment.NewLine, overflows);
        Assert.True(overflows.Count == 0, $"{renditionName} draws below the window region:{Environment.NewLine}{report}");
    }

    // Same question for what Compose draws outside any screen (the overlays and break pattern),
    // which the screen table above can't reach since none of them belongs to a screen.
    [Theory]
    [MemberData(nameof(Renditions))]
    public void NoOverlayDrawsBelowTheWindowRegion(string renditionName)
    {
        List<string> overflows = [];

        foreach ((string name, Action<ViewSet, IEliteDraw, IBaseView> draw) in Overlays)
        {
            string? overflow = MeasureOverflow(renditionName, draw);

            if (overflow is not null)
            {
                overflows.Add($"{name}: {overflow}");
            }
        }

        string report = string.Join(Environment.NewLine, overflows);
        Assert.True(overflows.Count == 0, $"{renditionName} overlays draw below the window region:{Environment.NewLine}{report}");
    }

    [Theory]
    [MemberData(nameof(Renditions))]
    public void EveryScreenTheRenditionOffersIsDrawnHere(string renditionName)
    {
        ViewSet views = CreateViews(renditionName, out _);

        // A screen added to a rendition and not added here would go on being
        // drawn by nothing, which is how the 8-bit tier got to nought.
        Assert.Equal(
            [.. views.ModelTypes.Select(t => t.Name).Order(StringComparer.Ordinal)],
            [.. Screens.Select(s => s.Model.Name).Order(StringComparer.Ordinal)]);
    }

    [Theory]
    [MemberData(nameof(Renditions))]
    public void TheWordsAScreenIsGivenReachThePage(string renditionName)
    {
        ViewSet views = CreateViews(renditionName, out RecordingGraphics graphics);

        DrawCommanderStatus(views);

        // Finding these confirms the model reached the page, not just that the page drew something.
        List<string> text = [.. AllText(graphics)];
        Assert.Contains("LAVE", text, StringComparer.Ordinal);
        Assert.Contains("Large Cargo Bay", text, StringComparer.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Renditions))]
    public void AScreenOfTwoWordsPutsTwoWordsOnThePage(string renditionName)
    {
        ViewSet views = CreateViews(renditionName, out RecordingGraphics graphics);

        DrawQuit(views);

        List<string> text = [.. AllText(graphics)];
        Assert.Contains("QUIT", text, StringComparer.Ordinal);
        Assert.Contains("ARE YOU SURE?", text, StringComparer.Ordinal);
    }

    private static void DrawCommanderStatus(ViewSet views)
        => views.Get<CommanderStatusModel>().Draw(new(
            "COMMANDER JAMESON",
            "LAVE",
            "ZAONCE",
            "GREEN",
            "7.0 Light Years",
            "100.0 Credits",
            "Clean",
            "Harmless",
            ["Large Cargo Bay", "E.C.M. System"]));

    private static void DrawCredits(ViewSet views)
        => views.Get<CreditsModel>().Draw(new("1.0.0", ["ELITE", "BY IAN BELL", "AND DAVID BRABEN"]));

    private static void DrawEquipment(ViewSet views)
        => views.Get<EquipmentModel>().Draw(new(
            [
                new("Fuel", IsIndented: false, IsAffordable: true, IsHighlighted: true, "14.0"),
                new("Front", IsIndented: true, IsAffordable: false, IsHighlighted: false, "400.0"),
            ],
            "Cash: 100.0 Credits"));

    private static void DrawEscapeCapsule(ViewSet views)
        => views.Get<EscapeCapsuleModel>().Draw(new("ESCAPE CAPSULE LAUNCHED", IsAlertVisible: true));

    private static void DrawGalacticChart(ViewSet views)
        => views.Get<GalacticChartModel>().Draw(new(
            "GALACTIC CHART 1",
            [new(new Vector2(20, 30), IsWide: true), new(new Vector2(120, 200), IsWide: false)],
            new Vector2(20, 30),
            7,
            new Vector2(120, 200),
            "LAVE",
            "Distance: 4.7 Light Years"));

    private static void DrawGameOver(ViewSet views)
        => views.Get<GameOverModel>().Draw(new("GAME OVER"));

    private static void DrawIntro1(ViewSet views)
        => views.Get<Intro1Model>().Draw(new(["ELITE", "BY IAN BELL"], "PRESS SPACE"));

    private static void DrawIntro2(ViewSet views)
        => views.Get<Intro2Model>().Draw(new("PRESS SPACE", "COBRA MK 3"));

    private static void DrawLoadCommander(ViewSet views)
        => views.Get<LoadCommanderModel>().Draw(new("JAMESON", "No such commander"));

    private static void DrawOptions(ViewSet views)
        => views.Get<OptionsModel>().Draw(new(
            [
                new("Save Commander", IsEnabled: true),
                new("Quit", IsEnabled: true),
                new("Load Commander", IsEnabled: false),
            ],
            1));

    private static void DrawPilot(ViewSet views)
        => views.Get<PilotModel>().Draw(new(
            "FRONT VIEW",
            "HYPERSPACE 4",
            LaserType.Beam,
            IsFiring: true,
            new Vector2(4, -3),
            LaserWireframe: false));

    private static void DrawPlanetData(ViewSet views)
        => views.Get<PlanetDataModel>().Draw(new(
            "DATA ON LAVE",
            "4.7 Light Years",
            "Rich Agricultural",
            "Dictatorship",
            "5",
            "2.5 Billion",
            "7000 M CR",
            "4970 km",
            "This planet is a tedious little planet."));

    private static void DrawQuit(ViewSet views)
        => views.Get<QuitModel>().Draw(new("QUIT", "ARE YOU SURE?"));

    private static void DrawSaveCommander(ViewSet views)
        => views.Get<SaveCommanderModel>().Draw(new("JAMESON", "Saved"));

    private static void DrawScanner(ViewSet views)
        => views.Get<ScannerModel>().Draw(new(
            IsDocked: false,
            0.8f,
            0.6f,
            5.5f,
            0.2f,
            0.3f,
            0.9f,
            [1f, 0.9f, 0.8f, 0.7f],
            20,
            IsSpeedWarning: true,
            3,
            -2,
            [MissileIndicator.Locked, MissileIndicator.Armed, MissileIndicator.Stowed, MissileIndicator.Stowed],
            IsStationPresent: true,
            IsEcmActive: true,
            new CompassReading(new Vector2(0.3f, -0.4f), IsBehind: false),
            [new(10, 4, 8, ShipClass.Hostile), new(-20, -6, -12, ShipClass.Station)]));

    private static void DrawShortRangeChart(ViewSet views)
        => views.Get<ShortRangeChartModel>().Draw(new(
            "SHORT RANGE CHART",
            [new(new Vector2(100, 90), 4)],
            [new(new Vector2(104, 85), "Lave")],
            7,
            new Vector2(100, 90),
            "LAVE",
            "Distance: 0.0 Light Years"));

    private static IEnumerable<string> AllText(RecordingGraphics graphics)
        => [
        .. graphics.LeftTexts.Select(t => t.Text),
        .. graphics.RightTexts.Select(t => t.Text),
        .. graphics.CentredTexts.Select(t => t.Text),
        ];

    // Draws onto a real framebuffer with the clip full screen, reporting any pixel below the
    // window region (null if none). Fresh graphics each time, so each caller starts from a cleared frame.
    private static string? MeasureOverflow(
        string renditionName,
        Action<ViewSet, IEliteDraw, IBaseView> draw)
    {
        IRendition rendition = string.Equals(renditionName, "8-bit", StringComparison.Ordinal)
            ? new EightBitRendition()
            : new SixteenBitRendition();

        FastBitmap? frame = null;
        using SoftwareGraphics graphics = SoftwareGraphics.Create(
            rendition.ScreenWidth,
            rendition.ScreenHeight,
            b => frame = b,
            TestAssets.Locator(renditionName));

        GameState gameState = new(
            new ScreenManager<Screen, IScreenController>(new FakeKeyboard()),
            TestMissions.Registry());

        EliteDraw eliteDraw = new(
            gameState,
            graphics,
            new ScreenLayout(rendition.ScreenWidth, rendition.ScreenHeight),
            TestAssets.Locator(renditionName),
            rendition,
            new ZBufferRenderer(graphics),
            new RenderRandom(new Random(0)));

        graphics.Clear();
        graphics.SetClipRegion(new(0, 0), rendition.ScreenWidth, rendition.ScreenHeight);
        draw(rendition.CreateViews(eliteDraw), eliteDraw, rendition.CreateBaseView(eliteDraw));
        graphics.ScreenUpdate();

        FastBitmap composed = frame ?? throw new InvalidOperationException("No frame was composed.");
        int band = (int)eliteDraw.Layout.ViewportHeight;
        int lit = 0;
        int lowest = -1;

        for (int y = band; y < composed.Height; y++)
        {
            for (int x = 0; x < composed.Width; x++)
            {
                if (composed.GetPixel(x, y).Argb != BaseColors.Black.Argb)
                {
                    lit++;
                    lowest = y;
                }
            }
        }

        return lit == 0 ? null : string.Create(CultureInfo.InvariantCulture, $"{lit} pixels below y={band}, reaching y={lowest}");
    }

    private static ViewSet CreateViews(string renditionName, out RecordingGraphics graphics)
    {
        IRendition rendition = string.Equals(renditionName, "8-bit", StringComparison.Ordinal)
            ? new EightBitRendition()
            : new SixteenBitRendition();

        graphics = new RecordingGraphics(rendition.ScreenWidth, rendition.ScreenHeight);
        GameState gameState = new(
            new ScreenManager<Screen, IScreenController>(new FakeKeyboard()),
            TestMissions.Registry());

        EliteDraw draw = new(
            gameState,
            graphics,
            graphics.Layout,
            TestAssets.Locator(renditionName),
            rendition,
            new ZBufferRenderer(graphics),
            new RenderRandom(new Random(0)));

        return rendition.CreateViews(draw);
    }
}
