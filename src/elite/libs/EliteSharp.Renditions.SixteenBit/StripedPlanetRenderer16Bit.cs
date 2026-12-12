// 'Elite - The Sharp Kind' - Andy Hawkins 2023-2026.
// 'Elite - The New Kind' - C.J.Pinder 1999-2001.
// Elite (C) I.Bell & D.Braben 1984.

using EliteSharp.Abstractions.Views;
using EliteSharp.Abstractions.Views.Planets;
using SharpKind;

namespace EliteSharp.Renditions.SixteenBit;

internal sealed class StripedPlanetRenderer16Bit : StripedPlanetRendererBase
{
    // The stripes from pole to pole, as runs of one colour.
    private static readonly (string Colour, int Rows)[] Runs =
    [
        ("Purple", 2),
        ("DarkBlue", 4),
        ("Blue", 4),
        ("LightBlue", 2),
        ("LighterGrey", 1),
        ("Orange", 4),
        ("LightOrange", 1),
        ("Orange", 2),
        ("DarkOrange", 4),
        ("Orange", 1),
        ("LightOrange", 1),
        ("DarkOrange", 6),
        ("Orange", 2),
        ("LightOrange", 1),
        ("Orange", 4),
        ("LighterGrey", 1),
        ("LightBlue", 2),
        ("Blue", 4),
        ("DarkBlue", 4),
        ("Purple", 2),
    ];

    internal StripedPlanetRenderer16Bit(IViewSurface surface)
        : base(surface)
        => Stripes = [.. Runs.SelectMany(run => Enumerable.Repeat(surface.Palette[run.Colour], run.Rows))];

    protected override IReadOnlyList<FastColor> Stripes { get; }
}
