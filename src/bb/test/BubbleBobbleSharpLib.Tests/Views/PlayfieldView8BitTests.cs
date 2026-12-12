// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using System.Numerics;
using BubbleBobbleSharp.Abstractions.Views;
using BubbleBobbleSharp.Renditions.EightBit;
using SharpKind.Graphics;
using SharpKind.Graphics.Fakes;
using Xunit;

namespace BubbleBobbleSharpLib.Tests.Views;

// The view's whole job is putting a character where the game left it, so the recording surface proves
// it outright: which sheet each character came from, which part of it, and where it landed.
public sealed class PlayfieldView8BitTests
{
    // A level's colour byte: entry 01 is painted colour 6 and entry 10 colour 9.
    private const int Colours = 0x69;

    // Entry 11 is the cell's colour RAM, which game-loop.s fills the playfield with as $0D - and in
    // multicolour mode only its low three bits are a colour.
    private const int ColourRam = 0x0D & 0x07;

    // A multicolour character: four pixels wide in the sheet, eight on screen, eight rows tall.
    private static readonly Vector2 SourceSize = new(4, 8);
    private static readonly Vector2 ScreenSize = new(8, 8);

    [Fact]
    public void DrawsNothingForAnEmptyLevel()
    {
        RecordingGraphics graphics = Draw(new(0, Colours, Empty()));

        Assert.Empty(graphics.ImageParts);
    }

    // The level's own tile is one of a hundred in the tile sheet, ten to the row.
    [Fact]
    public void TakesTheLevelsTileFromTheTileSheet()
    {
        byte[] characters = Empty();
        characters[(3 * PlayfieldModel.Columns) + 5] = PlayfieldModel.LevelTile;

        RecordingGraphics graphics = Draw(new(23, Colours, characters));

        (string sheet, Vector2 position, Vector2 size, Vector2 sourcePosition, Vector2 sourceSize) =
            Assert.Single(graphics.ImageParts);

        Assert.Equal("LevelTiles.Recoloured", sheet);
        Assert.Equal(new(12, 16), sourcePosition);
        Assert.Equal(new(40, 24), position);
        Assert.Equal(ScreenSize, size);
        Assert.Equal(SourceSize, sourceSize);
    }

    // The six characters a tile's edges and shadow are drawn with are a row of their own sheet, in the
    // order the screen codes run in.
    [Theory]
    [InlineData(0x0A, 0)]
    [InlineData(0x0C, 8)]
    [InlineData(0x0F, 20)]
    public void TakesATilesEdgesFromTheEdgeSheet(byte character, float sourceX)
    {
        byte[] characters = Empty();
        characters[0] = character;

        RecordingGraphics graphics = Draw(new(0, Colours, characters));

        (string sheet, Vector2 position, Vector2 size, Vector2 sourcePosition, _) =
            Assert.Single(graphics.ImageParts);

        Assert.Equal("TileEdges.Recoloured", sheet);
        Assert.Equal(new(sourceX, 0), sourcePosition);
        Assert.Equal(Vector2.Zero, position);
        Assert.Equal(ScreenSize, size);
    }

    // Every cell of the level, and the last of them at the bottom right of the screen.
    [Fact]
    public void CoversTheWholeOfTheLevel()
    {
        byte[] characters = Empty();
        Array.Fill(characters, PlayfieldModel.LevelTile);

        RecordingGraphics graphics = Draw(new(0, Colours, characters));

        Assert.Equal(PlayfieldModel.Columns * PlayfieldModel.Rows, graphics.ImageParts.Count);
        Assert.Equal(Vector2.Zero, graphics.ImageParts[0].Position);
        Assert.Equal(new(248, 192), graphics.ImageParts[^1].Position);
    }

    // The sheets as exported hold entry numbers wearing the colours of the same number. What the level
    // paints them is its colour byte's two nibbles, and the colour RAM the playfield is filled with.
    [Fact]
    public void PaintsBothSheetsInTheLevelsColours()
    {
        RecordingGraphics graphics = Draw(new(0, Colours, Empty()));

        foreach (string sheet in new[] { "LevelTiles.Recoloured", "TileEdges.Recoloured" })
        {
            FastBitmap painted = graphics.Image(sheet);

            // Entry 00 is the screen's own background, which the sheets carry as a pixel nothing draws.
            Assert.Equal(TestSurface.Colour(0), painted.GetPixel(0, 0));
            Assert.Equal(TestSurface.Colour(6), painted.GetPixel(1, 0));
            Assert.Equal(TestSurface.Colour(9), painted.GetPixel(2, 0));
            Assert.Equal(TestSurface.Colour(ColourRam), painted.GetPixel(3, 0));
        }
    }

    // A level lasts many frames, and the repaint is per level rather than per frame.
    [Fact]
    public void PaintsOnceForAsLongAsTheLevelWearsTheSameColours()
    {
        RecordingGraphics graphics = new(320, 200);
        IView<PlayfieldModel> view = new EightBitRendition().CreatePlayfieldView(
            new TestSurface(graphics, "LevelTiles", "TileEdges"));

        view.Draw(new(0, Colours, Empty()));
        FastBitmap painted = graphics.Image("LevelTiles.Recoloured");

        view.Draw(new(0, Colours, Empty()));
        Assert.Same(painted, graphics.Image("LevelTiles.Recoloured"));

        view.Draw(new(0, 0x12, Empty()));
        Assert.NotSame(painted, graphics.Image("LevelTiles.Recoloured"));
    }

    // $2E15: a wiped row's cells inside the walls are solid blocks in the colour RAM's low three bits ($0B: 3), and the level's
    // tile stays, painted with $0B as its colour RAM. The walls' columns and the rows above are as they were.
    [Fact]
    public void DrawsAWipedRowAsBlocksAndTheTileInTheWipedColours()
    {
        byte[] characters = Empty();
        characters[(24 * PlayfieldModel.Columns) + 5] = PlayfieldModel.LevelTile;

        RecordingGraphics graphics = Draw(new PlayfieldModel(0, Colours, characters).Wiped(1));

        (string sheet, Vector2 position, _, _, _) = Assert.Single(graphics.ImageParts);

        Assert.Equal("LevelTilesWiped.Recoloured", sheet);
        Assert.Equal(new(40, 192), position);
        Assert.Equal(TestSurface.Colour(0x0B & 0x07), graphics.Images[sheet].GetPixel(3, 0));
        Assert.Equal(27, graphics.FilledRectangles.Count);
        Assert.All(graphics.FilledRectangles, r => Assert.Equal(TestSurface.Colour(3), r.Colour));
        Assert.All(graphics.FilledRectangles, r => Assert.Equal(192f, r.Position.Y));
        Assert.DoesNotContain(graphics.FilledRectangles, r => r.Position.X is < 16 or >= 240);
    }

    // $3621: the super bonus room's characters $60-$7F, and its walls $10-$14 (the same as $60-$64), come from its own sheet in
    // its colour RAM ($09: 1). Its edges are blank, and $1A and $1B are the scroll's.
    [Theory]
    [InlineData(0x60, 0)]
    [InlineData(0x77, 0x17 * 4)]
    [InlineData(0x7F, 0x1F * 4)]
    [InlineData(0x10, 0)]
    [InlineData(0x14, 16)]
    public void TakesTheSuperRoomsCharactersFromItsOwnSheet(byte character, float sourceX)
    {
        byte[] characters = Empty();
        characters[(3 * PlayfieldModel.Columns) + 5] = character;

        RecordingGraphics graphics = Draw(PlayfieldModel.SuperBonusRoom(Colours, characters));

        (string sheet, Vector2 position, Vector2 size, Vector2 sourcePosition, _) = Assert.Single(graphics.ImageParts);

        Assert.Equal("SuperRoomChars.Recoloured", sheet);
        Assert.Equal(new(sourceX, 0), sourcePosition);
        Assert.Equal(new(40, 24), position);
        Assert.Equal(ScreenSize, size);
        Assert.Equal(TestSurface.Colour(PlayfieldModel.SuperRoomColourRam & 0x07), graphics.Images[sheet].GetPixel(3, 0));
    }

    [Theory]
    [InlineData(0x0A)]
    [InlineData(0x0F)]
    [InlineData(0x15)]
    [InlineData(0x1A)]
    [InlineData(0x1B)]
    [InlineData(0x47)]
    public void DrawsNothingForTheSuperRoomsOtherCharacters(byte character)
    {
        byte[] characters = Empty();
        characters[0] = character;

        RecordingGraphics graphics = Draw(PlayfieldModel.SuperBonusRoom(Colours, characters));

        Assert.Empty(graphics.ImageParts);
    }

    // $370C: a block of item art $2A at the cell of $46, in colour RAM $0F (7).
    [Fact]
    public void DrawsTheSuperRoomsBlocksFromTheItemArt()
    {
        byte[] characters = Empty();
        characters[(2 * PlayfieldModel.Columns) + 2] = PlayfieldModel.SuperRoomBlock;

        RecordingGraphics graphics = Draw(PlayfieldModel.SuperBonusRoom(Colours, characters));

        (string sheet, Vector2 position, Vector2 size, Vector2 sourcePosition, Vector2 sourceSize) =
            Assert.Single(graphics.ImageParts);

        Assert.Equal("ItemChars.SuperRoom.Recoloured", sheet);
        Assert.Equal(new(0x2A * 8, 0), sourcePosition);
        Assert.Equal(new(8, 16), sourceSize);
        Assert.Equal(new(16, 16), position);
        Assert.Equal(new(16, 16), size);
    }

    // The room keeps being the room in other colours and as the scroll moves it.
    [Fact]
    public void KeepsTheSuperRoomThroughColoursAndTheScroll()
    {
        PlayfieldModel room = PlayfieldModel.SuperBonusRoom(Colours, Empty());

        Assert.True(room.WithColours(0x12).SuperRoom);
        Assert.True(room.Scrolled(3, 2, 20).SuperRoom);
        Assert.True(room.Wiped(1).SuperRoom);
        Assert.False(new PlayfieldModel(0, Colours, Empty()).SuperRoom);
    }

    // $3AB8: the HURRY UP! text's nine letters across columns 12-20 of its row, each over the level's character under it, which
    // is drawn again in the text's colour RAM; at row 11 the level is cleared to black around the letters first.
    [Fact]
    public void DrawsTheHurryUpTextOverTheLevel()
    {
        byte[] characters = Empty();
        characters[(11 * PlayfieldModel.Columns) + 12] = PlayfieldModel.LevelTile;

        RecordingGraphics graphics = Draw(new PlayfieldModel(23, Colours, characters).WithHurry(new(11, 0x0C, Backed: true)));

        Assert.Equal(
            [
                "LevelTiles.Recoloured",
                "LevelTilesHurry.Recoloured",
                "HurryChars.Backing.Recoloured",
                "HurryChars.Letters.Recoloured",
            ],
            graphics.ImageParts.Take(4).Select(part => part.ImageType),
            StringComparer.Ordinal);
        Assert.All(graphics.ImageParts.Take(4).Skip(1), part => Assert.Equal(new(96, 88), part.Position));

        List<(string ImageType, Vector2 Position, Vector2 Size, Vector2 SourcePosition, Vector2 SourceSize)> letters =
            [
                .. graphics.ImageParts
                    .Where(part => string.Equals(part.ImageType, "HurryChars.Letters.Recoloured", StringComparison.Ordinal)),
            ];
        Assert.Equal(9, letters.Count);
        Assert.Equal(new(160, 88), letters[^1].Position);
        Assert.Equal(new(32, 0), letters[^1].SourcePosition);
        Vector2 backingSource = graphics.ImageParts
            .Last(part => string.Equals(part.ImageType, "HurryChars.Backing.Recoloured", StringComparison.Ordinal))
            .SourcePosition;
        Assert.Equal(new(32, 8), backingSource);

        Assert.Equal(TestSurface.Colour(4), graphics.Image("HurryChars.Letters.Recoloured").GetPixel(3, 0));
        Assert.Equal(TestSurface.Colour(0), graphics.Image("HurryChars.Backing.Recoloured").GetPixel(3, 0));
        Assert.Equal(TestSurface.Colour(4), graphics.Image("LevelTilesHurry.Recoloured").GetPixel(3, 0));
    }

    // Off row 11 the letters are only ORed in.
    [Fact]
    public void DrawsTheHurryUpTextWithoutItsBackingOffRowEleven()
    {
        RecordingGraphics graphics = Draw(new PlayfieldModel(0, Colours, Empty()).WithHurry(new(24, 0x0F, Backed: false)));

        Assert.Equal(9, graphics.ImageParts.Count);
        Assert.All(graphics.ImageParts, part => Assert.Equal("HurryChars.Letters.Recoloured", part.ImageType));
        Assert.Equal(new(96, 192), graphics.ImageParts[0].Position);
    }

    private static byte[] Empty()
    {
        byte[] characters = new byte[PlayfieldModel.Columns * PlayfieldModel.Rows];
        Array.Fill(characters, PlayfieldModel.Space);

        return characters;
    }

    private static RecordingGraphics Draw(PlayfieldModel model)
    {
        RecordingGraphics graphics = new(320, 200);
        EightBitRendition rendition = new();

        rendition
            .CreatePlayfieldView(new TestSurface(graphics, "LevelTiles", "TileEdges", "SuperRoomChars", "ItemChars", "HurryChars"))
            .Draw(model);

        return graphics;
    }
}
