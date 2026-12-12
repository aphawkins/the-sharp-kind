// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using System.Numerics;
using BubbleBobbleSharp.Abstractions.Views;
using BubbleBobbleSharp.Renditions.EightBit;
using SharpKind;
using SharpKind.Graphics;
using SharpKind.Graphics.Fakes;
using Xunit;

namespace BubbleBobbleSharpLib.Tests.Views;

// What the view puts on screen is one rectangle per sprite, so the recording surface proves the
// whole of it: how many are drawn, where they land, which sprite they come from and what colour the
// sheet was painted in.
public sealed class SpriteView8BitTests
{
    // The C64's own sprite origin for a 40-by-25 display, which is the only arithmetic between a
    // player's bytes and the screen: $1805 writes them to the registers untouched.
    private const float OriginX = 24;
    private const float OriginY = 50;

    // Where check_player_state starts a life, and the colours $05C5 gives the two players.
    private const byte SpawnX = 0x2C;
    private const byte SpawnY = 0xDD;
    private const byte PlayerTwoX = 0xEC;
    private const byte PlayerOneColour = 0x05;
    private const byte PlayerTwoColour = 0x03;

    // Class 0's colour, from $AB63.
    private const byte EnemyColour = 0x0C;

    // The last of the level's twenty-five rows, which is the floor the level is drawn inside.
    private const int FloorRow = 24;

    // A multicolour sprite: twelve entry numbers across in the sheet, 24 pixels on screen, 21 rows.
    private static readonly Vector2 SourceSize = new(12, 21);
    private static readonly Vector2 ScreenSize = new(24, 21);

    [Fact]
    public void DrawsOneSpriteAtThePositionThePlayersBytesName()
    {
        RecordingGraphics graphics = Draw(Model(state: [0x01, 0x00]));

        (_, Vector2 position, Vector2 size, _, Vector2 sourceSize) = Assert.Single(graphics.ImageParts);

        Assert.Equal(new(SpawnX - OriginX, SpawnY - OriginY), position);
        Assert.Equal(ScreenSize, size);
        Assert.Equal(SourceSize, sourceSize);
    }

    // A player at the position a life starts from stands with their feet on the floor: the sprite's
    // bottom edge meets the top of the level's last row, which is row 24 and so begins at pixel 192.
    // That is the one check here that ties the drawing offsets to the game's own numbers rather than
    // to the VIC-II's documentation - $DD and the two origins have to agree for it to land.
    [Fact]
    public void PutsAPlayerStartingALifeOnTheFloor()
    {
        RecordingGraphics graphics = Draw(Model(state: [0x01, 0x00]));

        (_, Vector2 position, Vector2 size, _, _) = Assert.Single(graphics.ImageParts);

        Assert.Equal(FloorRow * 8f, position.Y + size.Y);
    }

    // The sheet is the game's 97 sprites in one row, in the order they sit in memory from $5800, so
    // a sprite's index is its column and nothing has a row to work out.
    [Theory]
    [InlineData(0x00, 0)]
    [InlineData(0x04, 48)]
    [InlineData(0x1F, 372)]
    public void TakesTheSpriteFromItsColumnOfTheSheet(byte frame, float column)
    {
        RecordingGraphics graphics = Draw(Model(state: [0x01, 0x00], frame: [frame, 0x04]));

        (_, _, _, Vector2 sourcePosition, _) = Assert.Single(graphics.ImageParts);

        Assert.Equal(new(column, 0), sourcePosition);
    }

    // A slot whose bit in $D015 is clear is not drawn, whatever its registers hold.
    [Fact]
    public void DrawsNothingForADisabledSlot()
        => Assert.Empty(Draw(Model(state: [0x00, 0x00])).ImageParts);

    // Both players, each from the sheet painted in their own colour. $1805 walks the slots downwards,
    // so player two is written first and player one over it.
    [Fact]
    public void DrawsPlayerOneOverPlayerTwo()
    {
        RecordingGraphics graphics = Draw(Model(state: [0x01, 0x01]));

        Assert.Equal(2, graphics.ImageParts.Count);
        Assert.Equal(
            ["SpritesGame.Colour3", "SpritesGame.Colour5"],
            graphics.ImageParts.Select(x => x.ImageType),
            StringComparer.Ordinal);
        Assert.Equal(
            [PlayerTwoX - OriginX, SpawnX - OriginX],
            graphics.ImageParts.Select(x => x.Position.X));
    }

    // A multicolour sprite resolves its entries differently from a character: 01 and 11 are the pair
    // of registers every sprite on the screen shares, and only 10 is the sprite's own colour. $44E9
    // and $44EC set that pair to 1 and 2 and nothing writes them again.
    [Fact]
    public void PaintsTheSheetInTheSpritesOwnColour()
    {
        RecordingGraphics graphics = Draw(Model(state: [0x01, 0x00]));

        FastBitmap painted = graphics.Image("SpritesGame.Colour5");

        Assert.Equal(TestSurface.Colour(0), painted.GetPixel(0, 0));
        Assert.Equal(TestSurface.Colour(2), painted.GetPixel(1, 0));
        Assert.Equal(TestSurface.Colour(PlayerOneColour), painted.GetPixel(2, 0));
        Assert.Equal(TestSurface.Colour(1), painted.GetPixel(3, 0));
    }

    // An enemy of class 0 (state 2, base $73) in slot 2 on frame 9, where player one stands: pointer
    // $7C, the sheet's column $1C. $1805 writes slot 2 before slot 0,
    // so the enemy is drawn first and the player over it.
    [Fact]
    public void DrawsAnEnemyFromItsBaseUnderThePlayers()
    {
        byte[] state = [0x01, 0x00, 0x02, 0, 0, 0, 0, 0];
        byte[] frame = [0x00, 0x00, 0x09, 0, 0, 0, 0, 0];
        byte[] spriteBase = [0x60, 0x60, 0x73, 0, 0, 0, 0, 0];
        byte[] colour = [PlayerOneColour, PlayerTwoColour, EnemyColour, 0, 0, 0, 0, 0];
        byte[] position = [SpawnX, PlayerTwoX, SpawnX, 0, 0, 0, 0, 0];
        byte[] height = [SpawnY, SpawnY, SpawnY, 0, 0, 0, 0, 0];

        RecordingGraphics graphics = Draw(new(state, position, height, frame, spriteBase, colour, new byte[8], 0x05));

        Assert.Equal(
            ["SpritesGame.Colour12", "SpritesGame.Colour5"],
            graphics.ImageParts.Select(x => x.ImageType),
            StringComparer.Ordinal);
        Assert.Equal(new(0x1C * 12, 0), graphics.ImageParts[0].SourcePosition);
        Assert.Equal(new(0, 0), graphics.ImageParts[1].SourcePosition);
    }

    // An enemy that has become food (state $12, base $F2) names no sprite of the sheet: $2921 built its sprite from a block of
    // item art, 16 by 16 in the sprite's second and third bytes from its sixth row. Block 5, in slot 2.
    [Fact]
    public void DrawsAFoodFromItsItemArtInsideTheSprite()
    {
        RecordingGraphics graphics = Draw(FoodModel(art: 5, colour: 0x0A));

        (string image, Vector2 position, Vector2 size, Vector2 sourcePosition, Vector2 sourceSize) = Assert.Single(graphics.ImageParts);

        Assert.Equal("ItemChars.Colour10", image);
        Assert.Equal(new(SpawnX - OriginX + 8, SpawnY - OriginY + 5), position);
        Assert.Equal(new(16, 16), size);
        Assert.Equal(new(5 * 8, 0), sourcePosition);
        Assert.Equal(new(8, 16), sourceSize);
    }

    // A character's second background (entry 10) is the sprite's shared white (`$2996` swaps 10 and 11), and its colour RAM
    // (entry 11) the sprite's own. Its 00, the screen's black, is the sprite's transparency.
    [Fact]
    public void PaintsAFoodsArtWithItsBitPairsSwapped()
    {
        RecordingGraphics graphics = Draw(FoodModel(art: 5, colour: 0x0A));

        FastBitmap painted = graphics.Image("ItemChars.Colour10");

        Assert.Equal(BaseColors.TransparentBlack, painted.GetPixel(0, 0));
        Assert.Equal(TestSurface.Colour(2), painted.GetPixel(1, 0));
        Assert.Equal(TestSurface.Colour(1), painted.GetPixel(2, 0));
        Assert.Equal(TestSurface.Colour(0x0A), painted.GetPixel(3, 0));
    }

    [Fact]
    public void DrawsNoFoodForASlotWithoutArt()
    {
        SpriteModel model = FoodModel(art: -1, colour: 0x0A);

        Assert.Empty(Draw(model).ImageParts);
    }

    // The giant bonus is four sprites, slots 2 to 5, from base $F4: a block 48 across that the game builds at $7D00. A cake is the
    // whole block from slot 2's position; a melon's picture starts three rows above the lower pair; a diamond is only the lower
    // pair, at slot 4's position.
    [Theory]
    [InlineData(0, "BonusCake.Colour7", 42, 0x40 - OriginY)]
    [InlineData(1, "BonusMelon.Colour7", 24, 0x40 - OriginY + 18)]
    [InlineData(2, "BonusDiamond.Colour7", 21, 0x55 - OriginY)]
    public void DrawsTheGiantBonusFromItsSheet(int stage, string image, float height, float top)
    {
        RecordingGraphics graphics = Draw(BonusModel(stage));

        (string name, Vector2 position, Vector2 size, Vector2 sourcePosition, Vector2 sourceSize) = Assert.Single(graphics.ImageParts);

        Assert.Equal(image, name);
        Assert.Equal(new(0x80 - OriginX, top), position);
        Assert.Equal(new(48, height), size);
        Assert.Equal(new(0, 0), sourcePosition);
        Assert.Equal(new(24, height), sourceSize);
    }

    // The two sprites of a melon or a diamond that the block's sprite pointers name are beyond the sheet, and draw nothing.
    [Fact]
    public void DrawsNoGiantBonusWhenThereIsNone()
        => Assert.Empty(Draw(BonusModel(-1)).ImageParts);

    // $7D00: a sprite the game built is drawn from its bytes, three to a row, four multicolour pixels to a byte: 01 the first
    // shared colour (2), 10 the sprite's own and 11 the second shared colour (1). Expanded, it is twice the size.
    [Theory]
    [InlineData(0x00, 24, 21)]
    [InlineData(0x04, 48, 42)]
    public void DrawsASpriteTheGameBuiltFromItsBytes(byte expanded, float width, float height)
    {
        byte[] pictures = new byte[6 * SpriteModel.PictureBytes];
        pictures[SpriteModel.PictureBytes] = 0x1B;

        SpriteModel model = new(
            [0, 0, 0x14, 0, 0, 0, 0, 0],
            [0, 0, 0x78, 0, 0, 0, 0, 0],
            [0, 0, 0x7C, 0, 0, 0, 0, 0],
            new byte[8],
            [0, 0, 0xF5, 0, 0, 0, 0, 0],
            [0, 0, EnemyColour, 0, 0, 0, 0, 0],
            new byte[8],
            0x04)
        {
            Pictures = pictures,
            Expanded = expanded,
        };

        RecordingGraphics graphics = Draw(model);

        (string image, Vector2 position, Vector2 size, Vector2 sourcePosition, Vector2 sourceSize) =
            Assert.Single(graphics.ImageParts);
        FastBitmap bitmap = graphics.Images[image];

        Assert.Equal(new(0x78 - OriginX, 0x7C - OriginY), position);
        Assert.Equal(new(width, height), size);
        Assert.Equal(Vector2.Zero, sourcePosition);
        Assert.Equal(SourceSize, sourceSize);
        Assert.Equal(0u, bitmap.GetPixel(0, 0).Argb >> 24);
        Assert.Equal(TestSurface.Colour(2), bitmap.GetPixel(1, 0));
        Assert.Equal(TestSurface.Colour(EnemyColour), bitmap.GetPixel(2, 0));
        Assert.Equal(TestSurface.Colour(1), bitmap.GetPixel(3, 0));
        Assert.Equal(0u, bitmap.GetPixel(0, 1).Argb >> 24);
    }

    // The two players in slots 0 and 1, with the six enemy slots empty. A slot given a state is
    // enabled in $D015 and the rest are not.
    private static SpriteModel Model(byte[]? state = null, byte[]? frame = null)
    {
        byte[] states = new byte[SpriteModel.Capacity];
        byte[] frames = new byte[SpriteModel.Capacity];
        (state ?? [0x01, 0x01]).CopyTo(states, 0);
        (frame ?? [0x00, 0x04]).CopyTo(frames, 0);

        return new(
            states,
            [SpawnX, PlayerTwoX, 0, 0, 0, 0, 0, 0],
            [SpawnY, SpawnY, 0, 0, 0, 0, 0, 0],
            frames,
            [0x60, 0x60, 0, 0, 0, 0, 0, 0],
            [PlayerOneColour, PlayerTwoColour, 0, 0, 0, 0, 0, 0],
            new byte[SpriteModel.Capacity],
            (byte)Enumerable.Range(0, SpriteModel.Capacity).Where(i => states[i] != 0).Sum(i => 1 << i));
    }

    private static SpriteModel BonusModel(int stage)
    {
        byte[] state = [0, 0, 0x15, 0, 0, 0, 0, 0];
        byte[] frame = [0, 0, 0, 1, 2, 3, 0, 0];
        byte[] spriteBase = [0, 0, 0xF4, 0xF4, 0xF4, 0xF4, 0, 0];
        byte[] colour = [0, 0, 7, 7, 7, 7, 0, 0];
        byte[] x = [0, 0, 0x80, 0x98, 0x80, 0x98, 0, 0];
        byte[] y = [0, 0, 0x40, 0x40, 0x55, 0x55, 0, 0];

        return new(state, x, y, frame, spriteBase, colour, new byte[8], 0x3C)
        {
            BonusStage = stage,
        };
    }

    private static SpriteModel FoodModel(int art, byte colour)
    {
        byte[] state = [0, 0, 0x12, 0, 0, 0, 0, 0];
        byte[] frame = [0, 0, 0x02, 0, 0, 0, 0, 0];
        byte[] spriteBase = [0, 0, 0xF2, 0, 0, 0, 0, 0];
        byte[] position = [0, 0, SpawnX, 0, 0, 0, 0, 0];
        byte[] height = [0, 0, SpawnY, 0, 0, 0, 0, 0];

        return new(state, position, height, frame, spriteBase, [0, 0, colour, 0, 0, 0, 0, 0], new byte[8], 0x04)
        {
            FoodArt = [-1, -1, art, -1, -1, -1, -1, -1],
        };
    }

    private static RecordingGraphics Draw(SpriteModel model)
    {
        RecordingGraphics graphics = new(320, 200);
        EightBitRendition rendition = new();

        TestSurface surface = new(graphics, "SpritesGame", "ItemChars", "BonusCake", "BonusMelon", "BonusDiamond");

        rendition.CreateSpriteView(surface).Draw(model);

        return graphics;
    }
}
