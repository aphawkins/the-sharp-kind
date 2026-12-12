// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using BubbleBobbleSharpLib.Items;
using BubbleBobbleSharpLib.Tests.Oracle;
using Xunit;

namespace BubbleBobbleSharpLib.Tests.Items;

// SCORE_ADD (main:$30A5) against the arcade game, a call at a time.
//
// The captures were read out of MAME 0.289 running the byte-exact `bublbobl` set, on 2026-11-09, by
// `bublbobl/tools/capture.py`, each from the replay of a recorded run:
// - score-add-game1p.txt: the first 40 calls in `game1p`, one player.
// - score-add-game2p.txt: the first 60 calls in `game2p`, two players, so PLAYER_NOW picks both scores.
// - score-add-limit.txt: `game1p`, with an intervention at the first call: SCORE_P1 written as 999950. The adds
//   reach the cap at 999999 and stay there.
// - score-add-carry.txt: `game1p`, with an intervention at the first call: SCORE_P1 written as 059990, so an add
//   carries into the high byte.
//
// Each line lists every RAM byte the routine read or wrote, before and after. The replay loads those bytes into an
// otherwise zero 64K, runs the port with the entry DE, and expects the whole 64K to be the exit bytes.
public sealed class ScoreAddGoldenTests
{
    private const int PlayerNow = 0xE5D6;
    private const int ScoreP1 = 0xE641;
    private const int ScoreP2 = 0xE646;

    private static readonly string[] Files =
    [
        "score-add-game1p.txt",
        "score-add-game2p.txt",
        "score-add-limit.txt",
        "score-add-carry.txt",
    ];

    public static TheoryData<string, int> Lines()
    {
        TheoryData<string, int> lines = [];

        foreach (string file in Files)
        {
            for (int i = 0; i < Capture(file).Count; i++)
            {
                lines.Add(file, i);
            }
        }

        return lines;
    }

    [Theory]
    [MemberData(nameof(Lines))]
    public void AddsExactlyAsTheGameDoes(string file, int line)
    {
        ArcadeCapture capture = Capture(file)[line];

        Assert.Equal(capture.After(), Replay(capture));
    }

    // The replay is a real check: change any one byte the game left, and it no longer matches.
    [Fact]
    public void AChangedByteInTheCaptureFails()
    {
        ArcadeCapture capture = Capture(Files[0])[0];
        byte[] actual = Replay(capture);

        foreach ((int address, _, _) in capture.Ram)
        {
            byte[] expected = capture.After();
            expected[address] ^= 0x01;

            Assert.NotEqual(expected, actual);
        }
    }

    private static byte[] Replay(ArcadeCapture capture)
    {
        byte[] memory = capture.Before();

        ScoreAdd.Add(
            memory[PlayerNow],
            memory.AsSpan(ScoreP1, 3),
            memory.AsSpan(ScoreP2, 3),
            capture.In[ArcadeCapture.DE]);

        return memory;
    }

    private static List<ArcadeCapture> Capture(string file)
        => ArcadeCapture.Read("Items", "Captures", file);
}
