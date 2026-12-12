// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using BubbleBobbleSharpLib.Bubbles;
using BubbleBobbleSharpLib.Levels;
using BubbleBobbleSharpLib.Players;
using Xunit;

namespace BubbleBobbleSharpLib.Tests.Players;

// $1CBD, $1E6C and $2162: which of Phase 4's routines owns a frame.
//
// Nothing here re-proves the walk, the arc or the fall - each has its own tests, and the walk and
// the arc have golden traces behind them. What these cases prove is the chain of tests that picks
// between them, because that is all this class is: four questions asked in order, and a wrong
// answer to any of them sends the frame to the wrong routine.
//
// The player stands at $44/$55, which is a column boundary on a row boundary with a floor under it.
// That is the position the ground check at $21CD is written for, and every case below starts from it
// so that a test that changes the outcome has changed one thing.
public sealed class PlayerFrameTests
{
    private const byte StandX = 0x44;
    private const byte StandY = 0x55;

    // $51 from the cell at StandX/StandY: the floor a standing player is standing on.
    private const int FloorRow = 7;
    private const int FloorColumn = 6;

    // An idle port with one bit pulled low, which is what a pushed direction looks like.
    private const byte Right = Input.Idle & ~Input.Right;

    private const byte Up = Input.Idle & ~Input.Up;

    private const byte Fire = Input.Idle & ~Input.Fire;

    // $1CDB. A zero state byte is an empty slot, and the loop never calls $1E6C for it. Player two
    // is in exactly that state for the whole of a one-player game.
    [Fact]
    public void LeavesAnEmptySlotAlone()
    {
        (EntityTable entities, PlayerFrame frame) = Standing();
        entities.Slot(1).State = 0x00;
        entities.Slot(1).X = 0xEC;

        frame.Step([Right, Right], 0x01, Floor());

        Assert.Equal(0xEC, entities.Slot(1).X);
    }

    // $1E6C. A state with no translated handler is a named gap, not a silent skip.
    [Fact]
    public void AnUntranslatedStateIsAGap()
    {
        (EntityTable entities, PlayerFrame frame) = Standing();
        entities.Slot(0).State = 0x04;

        NotSupportedException gap = Assert.Throws<NotSupportedException>(() => frame.Step(0, Right, Floor()));
        Assert.Contains("is not translated", gap.Message, StringComparison.Ordinal);
    }

    // $21EB into $220C. Standing on a floor with the stick pushed, the walk owns the frame - two
    // pixels, which is the walk's step and not the steer's one.
    [Fact]
    public void WalksAPlayerStandingOnAFloor()
    {
        (EntityTable entities, PlayerFrame frame) = Standing();

        frame.Step(0, Right, Floor());

        Assert.Equal(StandX + 2, entities.Slot(0).X);
    }

    // $21CD into $21E5. No floor, and on a row boundary, so the ground byte comes out of $FF and
    // the fall runs on the same frame rather than on the next one.
    [Fact]
    public void StartsAFallWhenTheFloorIsGone()
    {
        (EntityTable entities, PlayerFrame frame) = Standing();

        frame.Step(0, Input.Idle, Open());

        Assert.Equal(0x00, entities.Slot(0).GroundState);
        Assert.Equal(StandY + 2, entities.Slot(0).Y);
    }

    // $21CD's first test. Off a row boundary the ground is not looked for at all, so a player part
    // way down a row keeps walking over a gap - they were standing a moment ago.
    [Fact]
    public void SkipsTheGroundCheckOffARowBoundary()
    {
        (EntityTable entities, PlayerFrame frame) = Standing();
        entities.Slot(0).Y = StandY + 1;

        frame.Step(0, Right, Open());

        Assert.Equal(0xFF, entities.Slot(0).GroundState);
        Assert.Equal(StandX + 2, entities.Slot(0).X);
    }

    // $21C5. Already off the ground with no arc running, and the frame belongs to $257C whatever
    // the stick is doing.
    [Fact]
    public void FallsWhileTheGroundByteSaysThereIsNoGround()
    {
        (EntityTable entities, PlayerFrame frame) = Standing();
        entities.Slot(0).GroundState = 0x00;

        frame.Step(0, Right, Floor());

        Assert.Equal(StandY + 2, entities.Slot(0).Y);
        Assert.Equal(StandX, entities.Slot(0).X);
    }

    // $21BD. A rise counter out of its idle means an arc is running, and the arc wins over both the
    // ground check and the stick - this is the case that keeps a player rising through a ceiling of
    // their own floor.
    [Fact]
    public void RunsTheArcWhileTheRiseCounterIsSet()
    {
        (EntityTable entities, PlayerFrame frame) = Standing();
        entities.Slot(0).RiseCounter = 0x0F;

        frame.Step(0, Input.Idle, Floor());

        // $ACCD's last entry is four, and the rise subtracts it.
        Assert.Equal(StandY - 4, entities.Slot(0).Y);
        Assert.Equal(0x0E, entities.Slot(0).RiseCounter);
    }

    // The trigger and the arc, through the chain rather than through $222B directly: up starts the
    // jump on one frame and the next frame is already rising.
    [Fact]
    public void JumpsOnUpAndRisesOnTheFrameAfter()
    {
        (EntityTable entities, PlayerFrame frame) = Standing();

        frame.Step(0, Up, Floor());

        Assert.Equal(0x0F, entities.Slot(0).RiseCounter);
        Assert.Equal(StandY, entities.Slot(0).Y);

        frame.Step(0, Up, Floor());

        Assert.Equal(StandY - 4, entities.Slot(0).Y);
    }

    // $21F3 to $2209. Nothing pushed, and the player breathes on a period of seven - a third of the
    // walk's pace, and the reason a standing player is not a still image.
    [Fact]
    public void AnimatesAnIdlePlayerEverySeventhFrame()
    {
        (EntityTable entities, PlayerFrame frame) = Standing();
        SolidMap floor = Floor();

        for (int tick = 0; tick < 6; tick++)
        {
            frame.Step(0, Input.Idle, floor);
        }

        Assert.Equal(0x00, entities.Slot(0).Frame);
        Assert.Equal(StandX, entities.Slot(0).X);

        frame.Step(0, Input.Idle, floor);

        Assert.Equal(0x01, entities.Slot(0).Frame);
        Assert.Equal(0x00, entities.Slot(0).AnimationTimer);
    }

    // $21F3's own test. A bubble timer that is not negative sends the idle arm to the movers instead
    // of to the breathing animation, so the counter at $21F5 never moves.
    //
    // The timer is set by blowing rather than by hand. It used to be set to $10 here, which is a
    // value the game cannot put in that byte for a player in state 1: $22EE writes $06 and nothing
    // else in Phase 4 or 5 writes it at all. Now that $2165 reads the same byte, an invented value
    // would be an invented frame of animation with it.
    [Fact]
    public void DoesNotAnimateAPlayerWhileTheyBlow()
    {
        (EntityTable entities, PlayerFrame frame) = Standing();
        SolidMap floor = Floor();

        frame.Step(0, Fire, floor);

        for (int tick = 0; tick < 6; tick++)
        {
            frame.Step(0, Input.Idle, floor);
        }

        Assert.Equal(0x00, entities.Slot(0).AnimationTimer);
        Assert.Equal(0x08, entities.Slot(0).Frame);

        // And it starts again the moment the blow ends, on that same frame: $21F3 reads the byte
        // after $2301 has already taken it back to $FF.
        frame.Step(0, Input.Idle, floor);

        Assert.Equal(0x01, entities.Slot(0).AnimationTimer);
        Assert.Equal(0x00, entities.Slot(0).Frame);
    }

    // $1CBD's loop reads both ports and walks both slots, and one player's stick never reaches the
    // other - which is the property Input.Read is built on, carried through the driver.
    [Fact]
    public void DrivesTheTwoPlayersFromTheirOwnSticks()
    {
        (EntityTable entities, PlayerFrame frame) = Standing();
        entities.Slot(1).State = PlayerFrame.PlayingState;
        entities.Slot(1).X = StandX;
        entities.Slot(1).Y = StandY;

        frame.Step([Right, Input.Idle], 0x01, Floor());

        Assert.Equal(StandX + 2, entities.Slot(0).X);
        Assert.Equal(StandX, entities.Slot(1).X);
    }

    // A player standing on a floor with nothing pushed stays exactly where they are. It reads as a
    // test of nothing, and it is the one that fails if the ground check is inverted.
    [Fact]
    public void LeavesAStandingPlayerWhereTheyAre()
    {
        (EntityTable entities, PlayerFrame frame) = Standing();

        frame.Step(0, Input.Idle, Floor());

        Assert.Equal(StandX, entities.Slot(0).X);
        Assert.Equal(StandY, entities.Slot(0).Y);
        Assert.Equal(0xFF, entities.Slot(0).GroundState);
    }

    // What $04BB and $05F5 leave a player at, which is where every case above starts.
    private static (EntityTable Entities, PlayerFrame Frame) Standing()
    {
        EntityTable entities = new();

        entities.Slot(0).State = PlayerFrame.PlayingState;
        entities.Slot(0).X = StandX;
        entities.Slot(0).Y = StandY;

        entities.Slot(0).RiseCounter = 0xFF;
        entities.Slot(0).FallCounter = 0xFF;
        entities.Slot(0).GroundState = 0xFF;
        entities.Slot(0).BubbleTimer = 0xFF;

        BubbleBlow blow = TestBlow.Of(entities);
        PlayerSteer steer = new(entities, blow);
        PlayerDescent descent = new(entities);

        PlayerFrame frame = new(
            entities,
            new PlayerMovement(entities, blow, TestBlow.NoRings()),
            new PlayerJump(entities, new PlayerDrift(entities, steer, TestBlow.NoRings()), new PlayerLanding(entities, descent)),
            new PlayerFall(entities, steer),
            blow,
            TestBlow.NoWater(entities));

        return (entities, frame);
    }

    private static SolidMap Open()
        => SolidMap.Build(Level(), []);

    private static SolidMap Floor()
        => SolidMap.Build(Level((FloorRow, FloorColumn)), []);

    private static Level Level(params (int Row, int Column)[] cells)
    {
        List<string> bitmap = [.. Enumerable.Repeat(new string('.', 32), 23)];

        foreach ((int row, int column) in cells)
        {
            bitmap[row - 1] = $"{bitmap[row - 1][..column]}#{bitmap[row - 1][(column + 1)..]}";
        }

        return new() { Number = 1, Bitmap = bitmap };
    }
}
