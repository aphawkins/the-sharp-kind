// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using System.Numerics;
using BubbleBobbleSharp.Abstractions.Views;
using BubbleBobbleSharp.Renditions.EightBit;
using SharpKind.Graphics.Fakes;
using Xunit;

namespace BubbleBobbleSharpLib.Tests.Views;

// $1B7D's water cells and $1319's strips of fire: each a character of effect-chars.tga at a level cell.
public sealed class EffectsView8BitTests
{
    private const int Colours = 0x69;

    private static readonly byte[] Columns = [10, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19];
    private static readonly byte[] Rows = [8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 8];
    private static readonly byte[] None = [0, 0, 0, 0, 0];

    [Fact]
    public void DrawsNothingWithNoWaterAndNoFire()
        => Assert.Empty(Draw(water: false, None, None, None, None).ImageParts);

    // The tail is not drawn; the other ten cells are, head first. `$AD1E` puts row 4 at the top of the screen, so row 8 is
    // drawn on the screen's fifth row.
    [Fact]
    public void DrawsTenWaterCellsButNotTheTail()
    {
        RecordingGraphics graphics = Draw(water: true, None, None, None, None);
        BbViewLayout layout = new(320, 200);

        Assert.Equal(10, graphics.ImageParts.Count);
        Assert.All(graphics.ImageParts, part => Assert.Equal("EffectChars.Water.Recoloured", part.ImageType));
        Assert.Equal(layout.Playfield.Cell(19, 4), graphics.ImageParts[0].Position);
        Assert.Equal(layout.Playfield.Cell(10, 4), graphics.ImageParts[9].Position);
        Assert.Equal(new Vector2(8, 8), graphics.ImageParts[0].Size);
        Assert.Equal(new Vector2(4, 0), graphics.ImageParts[0].SourcePosition);
        Assert.Equal(new Vector2(4, 8), graphics.ImageParts[0].SourceSize);
    }

    // $1B8B and $1B8F: a row above 4 or at $1D is not drawn.
    [Fact]
    public void DoesNotDrawWaterOutsideTheLevel()
    {
        byte[] rows = [0x1D, 0x1D, 0x03, 0x04, 0x1C, 0x1D, 0x1D, 0x1D, 0x1D, 0x1D, 0x1D];

        RecordingGraphics graphics = Draw(water: true, None, None, None, None, rows);

        Assert.Equal(2, graphics.ImageParts.Count);
    }

    // A strip is as many cells as its length, in the character its timer chose.
    [Fact]
    public void DrawsAStripAsALengthOfOneCharacter()
    {
        byte[] columns = [5, 0, 0, 0, 0];
        byte[] rows = [12, 0, 0, 0, 0];
        byte[] lengths = [3, 0, 0, 0, 0];
        byte[] characters = [0x41, 0, 0, 0, 0];

        RecordingGraphics graphics = Draw(water: false, columns, rows, lengths, characters);
        BbViewLayout layout = new(320, 200);

        Assert.Equal(3, graphics.ImageParts.Count);
        Assert.All(graphics.ImageParts, part => Assert.Equal("EffectChars.Fire.Recoloured", part.ImageType));
        Assert.Equal(layout.Playfield.Cell(5, 12), graphics.ImageParts[0].Position);
        Assert.Equal(layout.Playfield.Cell(7, 12), graphics.ImageParts[2].Position);
        Assert.Equal(new Vector2(12, 0), graphics.ImageParts[0].SourcePosition);
    }

    // Water's colour RAM is $0B, so entry 11 is 3; the fire wears the playfield's $0D, so 5.
    [Fact]
    public void PaintsTheWaterCyanAndTheFireInThePlayfieldColour()
    {
        byte[] characters = [0x1C, 0, 0, 0, 0];
        byte[] lengths = [1, 0, 0, 0, 0];

        RecordingGraphics graphics = Draw(water: true, None, None, lengths, characters);

        Assert.Equal(TestSurface.Colour(3), graphics.Image("EffectChars.Water.Recoloured").GetPixel(3, 0));
        Assert.Equal(TestSurface.Colour(5), graphics.Image("EffectChars.Fire.Recoloured").GetPixel(3, 0));
    }

    // $3F28's ten characters, in their four by four cells from the one two rows above the object's: all of the picture at once.
    [Fact]
    public void DrawsTheGiantBubbleAsOnePictureAtItsCell()
    {
        RecordingGraphics graphics = new(320, 200);
        BbViewLayout layout = new(320, 200);

        new EightBitRendition().CreateEffectsView(new TestSurface(graphics, "EffectChars", "GiantBubble"))
            .Draw(new EffectsModel(waterRunning: false, Columns, Rows, None, None, None, None, Colours)
            {
                ShowsGiant = true,
                GiantColumn = 12,
                GiantRow = 7,
            });

        (string imageType, Vector2 position, Vector2 size, _, Vector2 sourceSize) = Assert.Single(graphics.ImageParts);

        Assert.Equal("GiantBubble.Recoloured", imageType);
        Assert.Equal(layout.Playfield.Cell(12, 7), position);
        Assert.Equal(new Vector2(32, 32), size);
        Assert.Equal(new Vector2(16, 32), sourceSize);
    }

    [Fact]
    public void DrawsNoGiantBubbleUnlessItIsSweeping()
        => Assert.Empty(Draw(water: false, None, None, None, None).ImageParts);

    private static RecordingGraphics Draw(bool water, byte[] columns, byte[] rows, byte[] lengths, byte[] characters)
        => Draw(water, columns, rows, lengths, characters, Rows);

    private static RecordingGraphics Draw(bool water, byte[] columns, byte[] rows, byte[] lengths, byte[] characters, byte[] waterRows)
    {
        RecordingGraphics graphics = new(320, 200);
        EightBitRendition rendition = new();

        rendition.CreateEffectsView(new TestSurface(graphics, "EffectChars"))
            .Draw(new EffectsModel(water, Columns, waterRows, columns, rows, lengths, characters, Colours));

        return graphics;
    }
}
