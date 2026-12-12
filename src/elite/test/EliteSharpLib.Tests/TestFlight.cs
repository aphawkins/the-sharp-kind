// 'Elite - The Sharp Kind' - Andy Hawkins 2023-2026.
// 'Elite - The New Kind' - C.J.Pinder 1999-2001.
// Elite (C) I.Bell & D.Braben 1984.

using EliteSharp.Abstractions.Renditions;
using EliteSharpLib.Conflict;
using EliteSharpLib.Fakes;
using EliteSharpLib.Ships;
using EliteSharpLib.Tests.Missions;
using EliteSharpLib.Trader;
using SharpKind.Audio;
using SharpKind.Fakes;

namespace EliteSharpLib.Tests;

// The flying half of a game, on fakes, as the controller tests need it.
internal sealed record TestFlight(
    FakeEliteDraw Draw,
    RNG Rng,
    FakeShipFactory ShipFactory,
    Universe Universe,
    Pilot Pilot,
    Combat Combat)
{
    internal static TestFlight Create(
        GameState gameState,
        PlayerShip ship,
        Trade trade,
        AudioController audio,
        IRendition rendition,
        FakeRandomSource randomSource)
    {
        FakeEliteDraw draw = new();
        RNG rng = new(randomSource);
        FakeShipFactory shipFactory = new(draw);
        Universe universe = new(shipFactory, rng);
        Pilot pilot = new(draw, audio, universe, ship, gameState);
        Combat combat = new(
            gameState,
            audio,
            ship,
            trade,
            pilot,
            universe,
            draw,
            rendition,
            shipFactory,
            rng,
            TestMissions.Runner(gameState, ship, trade));

        return new(draw, rng, shipFactory, universe, pilot, combat);
    }
}
