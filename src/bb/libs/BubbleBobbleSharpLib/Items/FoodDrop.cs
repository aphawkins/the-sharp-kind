// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using BubbleBobbleSharpLib.Enemies;
using BubbleBobbleSharpLib.Levels;
using BubbleBobbleSharpLib.Players;

namespace BubbleBobbleSharpLib.Items;

internal sealed class FoodDrop
{
    internal const byte FlyingState = 0x0B;
    internal const byte FallingState = 0x0C;
    internal const byte LandedState = 0x11;
    internal const byte FoodState = 0x12;

    private const byte RisingState = 0x0A;
    private const byte NoClassState = 0x0D;

    private const byte KillBubbleTimer = 0x07;
    private const byte KillFood = 0x09;
    private const byte KillColour = 0x0E;

    private const byte FlightPace = 0x03;

    private const byte RightWall = 0xF4;
    private const byte LeftWall = 0x24;

    private const byte Top = 0x15;
    private const byte Bottom = 0xF5;

    private const byte FallStep = 0x02;

    private const byte FirstRow = 0x1F;
    private const byte RowOrigin = 0x2D;

    private const int InsideLeft = 0x51;
    private const int UnderLeft = 0x79;

    private const byte FoodLife = 0xC8;

    private const byte FoodSpriteBase = 0xF2;

    private const byte Reach = 0x10;

    private const byte DeadState = 0x0F;

    private const byte LowScore = 0x50;

    private const int ScoreTable = 0x0A;

    private static readonly byte[] FlightFrames = [0x07, 0x05, 0x07, 0x07, 0x07, 0x03, 0x07, 0x03, 0x03, 0x01];

    // $A790-$A812: the food and score tables and the bytes after them. AttackTimer is a food's index, and
    // a boomerang's return ($64) or a shot's reload ($96 is past this) can leave it in a slot a bubble
    // already burst, so the lookups run on into the next table as the 6502's do.
    private static readonly byte[] Image =
    [
        0x7E, 0x08, 0x11, 0x02, 0x18, 0x0A, 0x1D, 0x29, 0x2B, 0x2C,
        0x22, 0x50, 0x01, 0x02, 0x03, 0x04, 0x05, 0x08, 0x09,
        0x0A, 0x03, 0x00, 0x04, 0x04,
        0x00, 0xFC, 0xFC, 0xFE, 0x02, 0x04, 0x02, 0xFE,
        0x54, 0x84, 0xB4, 0x54, 0x84, 0xB4,
        0x67, 0x67, 0x67, 0x91, 0x91, 0x91,
        0x78, 0x90, 0xA8, 0x78, 0x90, 0xA8,
        0x7C, 0x7C, 0x7C, 0x91, 0x91, 0x91,
        0x01, 0x1F, 0x0D, 0x07, 0x42, 0x4F, 0x4E, 0x55, 0x53, 0x05,
        0x1F, 0x08, 0x08, 0x25, 0x20, 0x20, 0x58, 0x03, 0x1F, 0x11, 0x08, 0x25, 0x20, 0x20, 0x58, 0x10,
        0x05, 0x1F,
        0x08, 0x0A, 0x50, 0x45, 0x52, 0x46, 0x45, 0x43, 0x54, 0x1F,
        0x08, 0x0C,
        0x21,
        0x20, 0x20, 0x20, 0x20, 0x20, 0x10,
        0x00, 0x09,
        0x1F, 0x0C, 0x07, 0x07, 0x50, 0x4C, 0x41, 0x59, 0x45, 0x52, 0x40,
        0x21, 0x1F, 0x0E, 0x09, 0x47, 0x45,
        0x54, 0x53, 0x10,
        0x4A, 0x4E, 0x52, 0x4A, 0x56, 0x5A,
    ];

    private static readonly byte[] Colours =
    [
        0x0C, 0x09, 0x09, 0x09, 0x0F, 0x0A, 0x0A, 0x0E, 0x0F, 0x0F, 0x0A, 0x0A, 0x0A, 0x0A, 0x0A, 0x0F,
        0x0B, 0x0F, 0x0A, 0x0C, 0x0D, 0x0F, 0x0F, 0x0A, 0x0D, 0x09, 0x0A, 0x0A, 0x0F, 0x0F, 0x0F, 0x09,
        0x0F, 0x0A, 0x0C, 0x0B, 0x0F, 0x0A, 0x0F, 0x0F, 0x0A, 0x0F, 0x0D, 0x0D, 0x0C, 0x0F, 0x0F,
    ];

    private readonly EntityTable _entities;
    private readonly Scores _scores;
    private readonly BbRandom _random;

    private bool _placed;

    internal FoodDrop(EntityTable entities, Scores scores, BbRandom random)
    {
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(scores);
        ArgumentNullException.ThrowIfNull(random);

        _entities = entities;
        _scores = scores;
        _random = random;
    }

    internal void BeginFrame()
        => _placed = false;

    internal void Kill(int enemy)
    {
        int slot = enemy + 2;
        byte kind = _entities.Slot(slot).State;

        if (kind == RisingState)
        {
            kind = _entities.Slot(slot).RiseCounter;
        }

        if (kind != NoClassState)
        {
            _entities.Slot(slot).LeftFlag = kind;
        }

        _entities.Slot(slot).State = FlyingState;
        _entities.EnemyCount--;
        _entities.Slot(slot).RiseCounter = (byte)((_random.Next() & 0x07) + 1);

        byte climb = (byte)((_random.Next() & 0x07) + 1);
        _entities.Slot(slot).FallCounter = climb;
        _entities.Slot(slot).RightFlag = climb;

        _entities.Slot(slot).GroundState = (byte)(_random.Next() & 0x01);
        _entities.Slot(slot).BubbleTimer = KillBubbleTimer;
        _entities.Slot(slot).AttackTimer = KillFood;
        _entities.Slot(slot).Colour = KillColour;
    }

    internal void Fly(int slot)
    {
        _entities.Slot(slot).BubbleTimer--;

        if ((sbyte)_entities.Slot(slot).BubbleTimer < 0)
        {
            _entities.Slot(slot).BubbleTimer = FlightPace;

            if ((sbyte)_entities.Slot(slot).FallCounter >= 0)
            {
                _entities.Slot(slot).RightFlag--;

                if (_entities.Slot(slot).RightFlag == 0)
                {
                    _entities.Slot(slot).FallCounter = (byte)(((_random.Next() & 0x07) + 1) | 0x80);
                }
            }
            else
            {
                _entities.Slot(slot).RightFlag++;

                if ((_entities.Slot(slot).RightFlag | 0x80) > _entities.Slot(slot).FallCounter)
                {
                    _entities.Slot(slot).X &= 0xFE;
                    _entities.Slot(slot).Y |= 0x01;
                    _entities.Slot(slot).State = FallingState;
                    return;
                }
            }
        }

        Travel(slot);
    }

    internal void Fall(int slot, in PlayerCell cell, SolidMap map)
    {
        Drop(slot, cell, map);
        Animate(slot);
    }

    // $273D-$277E: two pixels down, and a landing on the row a platform lines up with. The bonus round's tumble ($272F)
    // calls this without the animation.
    internal void Drop(int slot, in PlayerCell cell, SolidMap map)
        => Drop(slot, cell, map, LandedState);

    // $277F is the state a landing stores, which $2808 patches to the class of an enemy out of its bubble.
    internal void Drop(int slot, in PlayerCell cell, SolidMap map, byte landed)
    {
        ArgumentNullException.ThrowIfNull(map);

        byte y = unchecked((byte)(_entities.Slot(slot).Y + FallStep));

        if (y == Bottom)
        {
            y = Top;
        }

        _entities.Slot(slot).Y = y;

        if (y >= FirstRow
            && ((y - RowOrigin) & 0x07) == 0
            && !EnemyProbes.Blocked(cell, map, InsideLeft, InsideLeft + 1, InsideLeft + 2)
            && EnemyProbes.Blocked(cell, map, UnderLeft, UnderLeft + 1, UnderLeft + 2))
        {
            _entities.Slot(slot).State = landed;
        }
    }

    // $2928-$292E: which food a slot in state $12 is, from $A790 by AttackTimer. The game then reads its art from $A892 and
    // its colour from $A8E4, both of which end at food $2E.
    internal byte Number(int slot)
        => Image[_entities.Slot(slot).AttackTimer];

    internal void Land(int slot)
    {
        if (_placed)
        {
            return;
        }

        _placed = true;

        byte food = Image[_entities.Slot(slot).AttackTimer];

        _entities.Slot(slot).State++;
        _entities.Slot(slot).RiseCounter = FoodLife;
        _entities.Slot(slot).Frame = (byte)slot;
        _entities.Slot(slot).SpriteBase = FoodSpriteBase;
        _entities.Slot(slot).Colour = (byte)(Colours[food] & 0x07);
        _entities.Slot(slot).FlashTimer = 0;
    }

    internal void Wait(int slot)
    {
        _entities.Slot(slot).RiseCounter--;

        if (_entities.Slot(slot).RiseCounter == 0)
        {
            Clear(slot);
            return;
        }

        for (int player = 1; player >= 0; player--)
        {
            byte state = _entities.Slot(player).State;

            if (state is 0 or DeadState
                || Distance.Absolute(_entities.Slot(slot).X, _entities.Slot(player).X) >= Reach
                || Distance.Absolute(_entities.Slot(slot).Y, _entities.Slot(player).Y) >= Reach)
            {
                continue;
            }

            byte score = Image[ScoreTable + _entities.Slot(slot).AttackTimer];
            int index = Scores.Last(player);

            if (score != LowScore)
            {
                index--;
            }

            _scores.Add(index, score);
            Clear(slot);
            return;
        }
    }

    private void Travel(int slot)
    {
        byte speed = _entities.Slot(slot).RiseCounter;

        if (_entities.Slot(slot).GroundState == 0)
        {
            _entities.Slot(slot).X = unchecked((byte)(_entities.Slot(slot).X + speed));

            if (_entities.Slot(slot).X >= RightWall)
            {
                _entities.Slot(slot).X = RightWall;
                _entities.Slot(slot).GroundState++;
            }
        }
        else
        {
            _entities.Slot(slot).X = unchecked((byte)(_entities.Slot(slot).X - speed));

            if (_entities.Slot(slot).X < LeftWall)
            {
                _entities.Slot(slot).X = LeftWall;
                _entities.Slot(slot).GroundState--;
            }
        }

        byte climb = _entities.Slot(slot).RightFlag;

        if ((sbyte)_entities.Slot(slot).FallCounter >= 0)
        {
            _entities.Slot(slot).Y = unchecked((byte)(_entities.Slot(slot).Y - climb));

            if (_entities.Slot(slot).Y < Top)
            {
                _entities.Slot(slot).Y = Bottom;
            }
        }
        else
        {
            _entities.Slot(slot).Y = unchecked((byte)(_entities.Slot(slot).Y + climb));

            if (_entities.Slot(slot).Y >= Bottom)
            {
                _entities.Slot(slot).Y = Top;
            }
        }

        Animate(slot);
    }

    private void Animate(int slot)
    {
        _entities.Slot(slot).Heading++;

        int step = (_entities.Slot(slot).Heading >> 2) & 0x03;

        if (step != 0)
        {
            step += FlightFrames[_entities.Slot(slot).LeftFlag];
        }

        _entities.Slot(slot).Frame = (byte)step;
        _entities.Slot(slot).FlashTimer = 0;
    }

    private void Clear(int slot)
    {
        _entities.Slot(slot).X = 0;
        _entities.Slot(slot).Y = 0;
        _entities.Slot(slot).State = 0;
    }
}
