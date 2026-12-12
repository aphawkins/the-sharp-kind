// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using BubbleBobbleSharpLib.Bubbles;
using BubbleBobbleSharpLib.Levels;
using BubbleBobbleSharpLib.Players;
using SharpKind;
using Xunit;

namespace BubbleBobbleSharpLib.Tests;

// The game loop over every level: what the port has translated, run together in the reference's
// order, for two minutes of play from each level's start.
[Trait("Level", "Integration")]
public sealed class GameLoopTests
{
    // Two minutes at twenty-five passes a second.
    private const int Passes = 3000;

    // A port byte reads $FF idle, and a bit goes clear while its direction is pushed.
    private const byte Idle = 0xFF;
    private const byte PushRight = Idle & unchecked((byte)~0x08);
    private const byte PushLeft = Idle & unchecked((byte)~0x04);
    private const byte PushUp = Idle & unchecked((byte)~0x01);
    private const byte PushFire = Idle & unchecked((byte)~0x10);

    private static readonly LevelStore LevelSet = LevelStore.Read(Path.Combine(
        AppContext.BaseDirectory,
        "Renditions",
        "BubbleBobbleSharp.Renditions.EightBit",
        "Assets",
        "Levels",
        "levels.json"));

    private static readonly ZoneStore Zones = ZoneStore.Read(Path.Combine(
        AppContext.BaseDirectory,
        "Renditions",
        "BubbleBobbleSharp.Renditions.EightBit",
        "Assets",
        "Levels",
        "zones.json"));

    public static TheoryData<int> Levels()
    {
        TheoryData<int> levels = [];

        for (int level = 1; level <= LevelStore.Count; level++)
        {
            levels.Add(level);
        }

        return levels;
    }

    // Idle, then the stick in a fixed pattern: walk, jump, blow, in both directions.
    //
    // A run may stop early on one thing only: a routine the port has not translated, which throws
    // NotSupportedException and names its address - a special item's effect, most often. Anything
    // else thrown is a fault.
    [Theory]
    [MemberData(nameof(Levels))]
    public void RunsTwoMinutesFromTheStartOfEveryLevel(int number)
    {
        GameLoop loop = Start(number, seed: number);

        try
        {
            for (int pass = 0; pass < Passes; pass++)
            {
                loop.Pass([Stick(pass), Idle]);
            }
        }
        catch (NotSupportedException gap)
        {
            Assert.Contains("is not translated", gap.Message, StringComparison.Ordinal);
            return;
        }

        // $1D32 can kill the player, who dies, respawns, or is out and joins again with the fire button.
        Assert.Contains(loop.Entities.Slot(0).State, (byte[])[0x00, 0x01, 0x0E, 0x0F, 0x10]);
    }

    // A level starts with its enemies in slots 2 onwards, both items hidden, and the one player up.
    [Fact]
    public void StartsALevel()
    {
        GameLoop loop = Start(1, seed: 1);

        Assert.Equal(1, loop.Entities.Slot(0).State);
        Assert.Equal(0, loop.Entities.Slot(1).State);
        Assert.Equal(LevelSet.Level(1).Enemies.Count, loop.Entities.EnemyCount);
        Assert.All(loop.Items.Type.ToArray(), t => Assert.True(t >= 0x80));
        Assert.All(loop.Objects.Type.ToArray(), t => Assert.Equal(ObjectTable.FreeType, t));
    }

    // The main loop takes three frames a pass in VICE and the IRQ runs on every second one, so of three ticks two are
    // passes: `$13BE` takes one off every slot's clock (`$A9FA`) in each pass, and the IRQ's players and enemies move in all three.
    [Fact]
    public void TwoTicksInThreeAreMainLoopPasses()
    {
        const byte Clock = 0x80;
        const int Ticks = 30;

        GameLoop loop = Start(1, seed: 1);
        loop.Objects.Flags.Fill(Clock);
        byte counter = loop.Objects.Slot(0).Flags;

        for (int tick = 0; tick < Ticks; tick++)
        {
            loop.Tick([Idle, Idle]);
        }

        Assert.Equal(Ticks / 3 * 2, counter - loop.Objects.Slot(0).Flags);
    }

    // $05F5 readies all eight slots, not just the players: no jump, no fall, on the ground, out of a
    // bubble, with no leap, no climb and no flash for an enemy.
    [Fact]
    public void StartsEverySlotIdle()
    {
        GameLoop loop = Start(1, seed: 1);
        EntityTable entities = loop.Entities;

        for (int slot = 0; slot < EntityTable.Capacity; slot++)
        {
            Assert.Equal(0xFF, entities.Slot(slot).RiseCounter);
            Assert.Equal(0xFF, entities.Slot(slot).FallCounter);
            Assert.Equal(0xFF, entities.Slot(slot).GroundState);
            Assert.Equal(0xFF, entities.Slot(slot).BubbleTimer);
            Assert.Equal(0x00, entities.Slot(slot).LeapFlag);
            Assert.Equal(0x00, entities.Slot(slot).ClimbFlag);
            Assert.False(entities.Slot(slot).ClimbNext);
        }

        for (int slot = PlayerTable.Capacity; slot < EntityTable.Capacity; slot++)
        {
            Assert.Equal(0x00, entities.Slot(slot).FlashTimer);
        }
    }

    // Level 1's enemies start at the top and fall onto the top platform, where VICE has them at $65.
    // They need $17BE's drop target and $05F5's idle jump counters to stop there, not fall through.
    [Fact]
    public void Level1EnemiesLandOnTheTopPlatform()
    {
        const byte TopPlatform = 0x65;
        const int LandingPasses = 95;

        GameLoop loop = Start(1, seed: 1);
        int last = 1 + LevelSet.Level(1).Enemies.Count;

        for (int pass = 0; pass < LandingPasses; pass++)
        {
            loop.Pass([Idle, Idle]);

            for (int slot = 2; slot <= last; slot++)
            {
                Assert.InRange(loop.Entities.Slot(slot).Y, 0x15, TopPlatform);
            }
        }

        for (int slot = 2; slot <= last; slot++)
        {
            Assert.Equal(TopPlatform, loop.Entities.Slot(slot).Y);
            Assert.Equal(0xFF, loop.Entities.Slot(slot).GroundState);
        }
    }

    // $1CBD runs in every pass, so a held stick moves the player a walk step a pass.
    [Fact]
    public void MovesThePlayerEachPass()
    {
        GameLoop loop = Start(1, seed: 1);
        byte x = loop.Entities.Slot(0).X;

        loop.Pass([PushRight, Idle]);
        loop.Pass([PushRight, Idle]);

        Assert.NotEqual(x, loop.Entities.Slot(0).X);
    }

    // $052A, then $045C: player 2 presses fire and joins with four lives, and the next pass takes one and
    // starts the respawn.
    [Fact]
    public void ASecondPlayerJoinsOnFire()
    {
        GameLoop loop = Start(1, seed: 1);

        loop.Pass([Idle, PushFire]);

        Assert.Equal(PlayerFrame.DeadState, loop.Entities.Slot(1).State);
        Assert.Equal(4, loop.PlayerTable.Lives[1]);

        loop.Pass([Idle, Idle]);

        Assert.Equal(PlayerRespawn.RespawningState, loop.Entities.Slot(1).State);
        Assert.Equal(3, loop.PlayerTable.Lives[1]);
        Assert.Equal(PlayerRespawn.SpawnX[1], loop.Entities.Slot(1).X);
    }

    // $392A, $09FD, $06AB: a level starts with thirty seconds, and a second is fifty IRQ frames, twenty-five passes.
    [Fact]
    public void TheLevelClockRunsASecondEveryTwentyFivePasses()
    {
        GameLoop loop = Start(1, seed: 1);

        Assert.Equal(0x1E, loop.Timer.Seconds);

        for (int pass = 0; pass < 24; pass++)
        {
            loop.Pass([Idle, Idle]);
        }

        Assert.Equal(0x1E, loop.Timer.Seconds);

        loop.Pass([Idle, Idle]);

        Assert.Equal(0x1D, loop.Timer.Seconds);
        Assert.Equal(0x32, loop.Timer.Frames);
    }

    // $0A64: only both players out ends the game. A player in any state, dying or waiting to respawn, is in it.
    [Theory]
    [InlineData(0x00, 0x00, true)]
    [InlineData(0x01, 0x00, false)]
    [InlineData(0x00, 0x01, false)]
    [InlineData(0x0F, 0x00, false)]
    [InlineData(0x00, 0x10, false)]
    public void TheGameIsOverOnlyWhenBothPlayersAreOut(byte one, byte two, bool over)
    {
        GameLoop loop = Start(1, seed: 1);
        loop.Entities.Slot(0).State = one;
        loop.Entities.Slot(1).State = two;

        Assert.Equal(over, loop.IsOver);
    }

    // $0A99-$0AA5: the game over holds for $96 frames, seventy-five passes, and nothing moves in them.
    [Fact]
    public void ARunOutOfPlayersHoldsForSeventyFivePassesThenFinishes()
    {
        GameLoop loop = Start(1, seed: 1);
        loop.Entities.Slot(0).State = 0;
        byte enemy = loop.Entities.Slot(2).X;

        for (int pass = 1; pass < 75; pass++)
        {
            loop.Pass([Idle, Idle]);
            Assert.False(loop.Finished);
        }

        loop.Pass([Idle, Idle]);

        Assert.True(loop.Finished);
        Assert.Equal(enemy, loop.Entities.Slot(2).X);
    }

    // $0A64 comes after $045C, whose $052A lets a player who holds fire as the last life goes join again
    // before the game is judged over; without fire, that pass is the last.
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void TheLastLifeGoingLeavesTheGameOverUnlessFireIsDown(bool fire, bool over)
    {
        GameLoop loop = Start(1, seed: 1);
        loop.Entities.Slot(0).State = PlayerFrame.DeadState;
        loop.PlayerTable.Lives[0] = 0;

        loop.Pass([fire ? PushFire : Idle, Idle]);

        Assert.Equal(over, loop.IsOver);
    }

    // A new level starts the wait again.
    [Fact]
    public void AGameStartsNotFinished()
    {
        GameLoop loop = Start(1, seed: 1);
        loop.Entities.Slot(0).State = 0;

        for (int pass = 0; pass < 80; pass++)
        {
            loop.Pass([Idle, Idle]);
        }

        Assert.True(loop.Finished);

        loop = Start(1, seed: 1);

        Assert.False(loop.Finished);
        Assert.False(loop.IsOver);
    }

    // $0A6E-$0A96 against VICE: Captures/nextlevel-level-1.txt holds the game at $0A6E, at $09DC and at the next
    // level's first pass, from a level 1 whose last enemy was written away ($4A) and whose bonus round was ($68).
    // The dump is: $10, $21, $37, $4A, $2A-$2D, $A9B1, $B2-$B3, $BA-$BB, $C2-$C3, $8520-$8521, $8548-$8549, and more.
    [Fact]
    public void GoesOnToTheNextLevelWithTheRoundAndThePlayersOfTheOneBefore()
    {
        const int Subflg = 0;
        const int States = 9;
        const int X = 11;
        const int Y = 13;
        const int Frame = 15;
        const int Colour = 17;
        const int Round = 39;

        string path = Path.Combine(AppContext.BaseDirectory, "Levels", "Captures", "nextlevel-level-1.txt");
        Dictionary<string, byte[]> dumps = File.ReadAllLines(path)
            .Select(line => line.Split(' '))
            .ToDictionary(parts => parts[0], parts => Convert.FromHexString(parts[1]), StringComparer.Ordinal);
        byte[] complete = dumps["complete"];
        byte[] init = dumps["level-init"];
        byte[] first = dumps["first-pass"];

        GameLoop loop = Start(complete[Subflg] + 1, seed: 1);
        loop.Entities.Slot(0).State = complete[States];
        loop.Entities.Slot(1).State = complete[States + 1];

        int number = loop.EndLevel()!.Value;

        Assert.Equal(init[Subflg] + 1, number);
        Assert.Equal(init[Round], loop.PlayerTable.Round[0]);
        Assert.Equal(init[Round + 1], loop.PlayerTable.Round[1]);

        loop.Start(LevelSet.Level(number), Zones.Zones(number), number, next: true);

        Assert.Equal(first[States], loop.Entities.Slot(0).State);
        Assert.Equal(first[States + 1], loop.Entities.Slot(1).State);
        Assert.Equal(first[X], loop.Entities.Slot(0).X);
        Assert.Equal(first[Y], loop.Entities.Slot(0).Y);
        Assert.Equal(first[Frame], loop.Entities.Slot(0).Frame);
        Assert.Equal(first[Colour], loop.Entities.Slot(0).Colour);
    }

    // Fire makes a bubble three passes later, and the loop then carries it away from the player.
    [Fact]
    public void BlowsAndMovesABubble()
    {
        GameLoop loop = Start(1, seed: 1);
        const int slot = ObjectTable.Capacity - 1;

        loop.Pass([PushFire, Idle]);

        int pass = 1;

        while (loop.Objects.Slot(slot).Type == ObjectTable.FreeType && pass++ < 10)
        {
            loop.Pass([Idle, Idle]);
        }

        byte x = loop.Objects.Slot(slot).X;

        for (int i = 0; i < 10; i++)
        {
            loop.Pass([Idle, Idle]);
        }

        Assert.NotEqual(ObjectTable.FreeType, loop.Objects.Slot(slot).Type);
        Assert.NotEqual(x, loop.Objects.Slot(slot).X);
    }

    // The picture of a bubble is made at the top of a pass, at the place the pass before left it: its row and its
    // line in the row have to be the pair the object had then. Mixing the row it moved to with the line it was
    // drawn at made a rising bubble jump a row too far every fourth pass.
    [Fact]
    public void ARisingBubbleIsDrawnWhereItWasNotWhereItHasMovedTo()
    {
        GameLoop loop = Start(1, seed: 1);
        const int slot = ObjectTable.Capacity - 1;
        loop.Pass([PushFire, Idle]);
        (byte Row, byte SubY, byte Column)? before = null;
        int checkedPasses = 0;

        for (int pass = 0; pass < 60; pass++)
        {
            loop.Pass([Idle, Idle]);

            if (before is { } previous && loop.Pop.Drawn[slot] != BubblePop.NotDrawn)
            {
                Assert.Equal(previous.Row, loop.Pop.DrawnRow[slot]);
                Assert.Equal(previous.SubY, loop.Pop.DrawnSubY[slot]);
                Assert.Equal(previous.Column, loop.Pop.DrawnColumn[slot]);
                checkedPasses++;
            }

            before = loop.Objects.Slot(slot).Type == ObjectTable.FreeType
                ? null
                : (loop.Objects.Slot(slot).Row, loop.Objects.Slot(slot).SubY, loop.Objects.Slot(slot).Column);
        }

        Assert.True(checkedPasses > 30);
    }

    // Two seconds of each.
    private static byte Stick(int pass)
    {
        int phase = pass / 50;

        return (phase % 6) switch
        {
            0 => Idle,
            1 => PushRight,
            2 => PushRight & PushUp,
            3 => PushFire,
            4 => PushLeft,
            _ => PushLeft & PushFire,
        };
    }

    private static GameLoop Start(int number, int seed)
    {
        GameLoop loop = new(new(new RandomSource(new Random(seed))), 1);
        loop.Start(LevelSet.Level(number), Zones.Zones(number), number);
        return loop;
    }
}
