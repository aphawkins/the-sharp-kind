// 'Elite - The Sharp Kind' - Andy Hawkins 2023-2026.
// 'Elite - The New Kind' - C.J.Pinder 1999-2001.
// Elite (C) I.Bell & D.Braben 1984.

using System.Diagnostics.CodeAnalysis;
using EliteSharpLib.Graphics;
using EliteSharpLib.Ships;

namespace EliteSharpLib.Fakes;

[SuppressMessage(
    "Design",
    "MA0182",
    Justification = "Used by the test project through InternalsVisibleTo.")]
internal sealed class FakeShipFactory(IEliteDraw draw) : IShipFactory
{
    public IShip CreateAsteroid()
        => new FakeShip(draw);

    public IShip CreateLoneWolf()
        => new FakeShip(draw)
        {
            Id = "FerDeLance",
            Flags = ShipProperties.LoneWolf | ShipProperties.BountyHunter,
        };

    public IShip CreatePackHunter()
        => new FakeShip(draw);

    public List<IShip> CreateParade()
        => [new FakeShip(draw)];

    public IShip CreatePirate()
        => new FakeShip(draw);

    public IShip CreateShip(string shipName)
        => new FakeShip(draw)
        {
            Id = "CobraMk3",
        };

    public IShip CreateTrader()
        => new FakeShip(draw);
}
