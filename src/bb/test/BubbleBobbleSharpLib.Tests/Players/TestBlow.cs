// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using BubbleBobbleSharpLib.Bubbles;
using BubbleBobbleSharpLib.Items;
using BubbleBobbleSharpLib.Players;
using BubbleBobbleSharpLib.Specials;
using SharpKind.Fakes;

namespace BubbleBobbleSharpLib.Tests.Players;

// A blow for the Phase 4 tests, which need one because $220C and $25F1 both reach it, and none of
// which is about blowing. The slots it fills go nowhere: every case in those files pushes a
// direction rather than fire, so nothing is ever put in them. BubbleBlowTests is where the blow
// itself is proved.
internal static class TestBlow
{
    internal static BubbleBlow Of(EntityTable entities)
        => new(new PlayerTable(), entities, new ObjectTable(), NoRings());

    // Rings on a table of their own, so none is ever set and nothing scores.
    internal static Rings NoRings()
        => new(new PlayerTable(), new Scores());

    // Water that is never started.
    internal static WaterFlow NoWater(EntityTable entities)
        => new(entities, new(new FakeRandomSource()));
}
