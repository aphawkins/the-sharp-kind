// 'Bubble Bobble - The Sharp Kind' - Andy Hawkins 2026.
// 'rebb64' - github.com/zaidka/rebb64.
// Bubble Bobble (C) Taito 1986. C64 conversion by Software Creations 1987.

using System.Globalization;
using System.Numerics;
using BubbleBobbleSharp.Abstractions.Views;
using BubbleBobbleSharp.Renditions.EightBit;
using BubbleBobbleSharpLib.Bubbles;
using BubbleBobbleSharpLib.Graphics;
using BubbleBobbleSharpLib.Items;
using BubbleBobbleSharpLib.Players;
using SharpKind.Assets;
using SharpKind.Assets.Palettes;
using SharpKind.Fakes;
using SharpKind.Graphics;
using SharpKind.Graphics.Fakes;
using Xunit;

namespace BubbleBobbleSharpLib.Tests.Views;

// The objects $E90E draws, pixel for pixel against the C64.
//
// Captures/objects-level-1.txt was read out of VICE running rebb64, on 2026-09-25, on level 1 with one
// player and no intervention: the stick blew bubbles and walked into one. Every pass the game stopped
// at $0A4B and the eighteen slots' $CA, $DC, $EE, $A9C4, $A9D6, $AA0C and $AA1E were recorded; then it
// stopped at the next $E90E and the frame was read with the binary monitor's display command (0x84),
// as C64 colour numbers.
//
// The screen is double-buffered ($D018 swaps between $41 and $53), so the frame on show at a pass's
// $E90E is the one drawn in the pass before last. Each case pairs one pass's bytes with the frame read
// a pass later. The level's picture starts at raster line 50, not 51: YSCROLL is 2. Each case's box is
// the 24x16 pixels at the port's own cell position, and every sample whose visible pixels all
// matched was kept, one per type, $A9C4 and $A9D6. Samples under a hardware sprite (the player) or
// under another bubble were left out.
//
// Not captured: pop frames other than 4 ($40 with $A9C4 0), and $A9C4 3 with $A9D6 4 or 6.
//
// Captures/shots-level-1.txt, read on 2026-09-27 the same way, is an intervention: at each case's
// $E90E one slot was written with a shot or the Baron. Case 12 is a plain bubble, as a control. The
// Baron cases also record $597F, and had $B4-$B9 cleared so no enemy covered them.
[Trait("Level", "Integration")]
public sealed class ObjectView8BitGoldenTests
{
    private const int LevelColours = 0x21;
    private const int CellWidth = 24;
    private const int CellHeight = 16;
    private const string Bubbles = "objects-level-1.txt";
    private const string Shots = "shots-level-1.txt";
    private const string Pops = "pops-level-1.txt";

    private static readonly string Rendition = Path.Combine(
        AppContext.BaseDirectory, "Renditions", "BubbleBobbleSharp.Renditions.EightBit");

    [Fact]
    public void TheCaptureCoversEveryShiftAndAPopFrame()
    {
        List<Case> cases = Cases(Bubbles);

        Assert.Equal(19, cases.Count);
        Assert.Equal([0, 1, 2, 3], cases.Select(c => (int)c.SubX).Distinct().Order());
        Assert.Equal([0, 2, 4, 6], cases.Select(c => (int)c.SubY).Distinct().Order());
        Assert.Contains(cases, c => c.Type == 0x40);
    }

    // An intervention, read on 2026-10-17 with `capture_objects.py`: at each case's $E90E a free slot was written with the type and
    // shifts under test (and the lives topped up), far from the enemies. Five of 94 cases were left out because a hardware sprite
    // covered the box. Every case's drawn type is the one written; by $0A4B a pop frame has stepped on.
    [Fact]
    public void ThePopCaptureCoversEveryPopFrameAndEveryBubbleTypeAtEveryShift()
    {
        List<Case> cases = Cases(Pops);

        Assert.Equal(89, cases.Count);
        Assert.Equal([0x3C, 0x3E, 0x40], cases.Where(c => c.Type >= 0x3C).Select(c => (int)c.Type).Distinct().Order());
        Assert.All(
            cases.Where(c => c.Type >= 0x3C).GroupBy(c => c.SubX),
            g => Assert.Equal([0, 2, 4, 6], g.Select(c => (int)c.SubY).Distinct().Order()));
        Assert.Equal(
            [0, 2, 4, 6, 8, 10, 12, 14, 16, 18, 20],
            cases.Where(c => c.Type <= 0x14).Select(c => (int)c.Type).Distinct().Order());
        Assert.Contains(cases, c => c.Type == 0x04 && c.SubX == 3 && c.SubY == 4);
        Assert.Contains(cases, c => c.Type == 0x04 && c.SubX == 3 && c.SubY == 6);
    }

    [Fact]
    public void TheShotCaptureCoversEveryTurnAndBothBarons()
    {
        List<Case> cases = Cases(Shots);

        Assert.Equal(18, cases.Count);
        Assert.Equal(
            [(0x00, 1), (0x28, 4), (0x2A, 2), (0x2C, 4), (0x2E, 3), (0x30, 3), (0x32, 1)],
            cases.GroupBy(c => (int)c.Type).Select(g => (g.Key, g.Count())).Order());
        Assert.Equal(
            [(0, 0), (0, 1), (1, 0), (1, 1)],
            cases.Where(c => c.Type is 0x2E or 0x30).Select(c => (c.Slot, (c.Counter >> 1) & 1)).Distinct().Order());
    }

    [Theory]
    [InlineData(Bubbles)]
    [InlineData(Shots)]
    [InlineData(Pops)]
    public void DrawsEachObjectPixelForPixelAsTheC64Does(string capture)
    {
        foreach (Case @case in Cases(capture))
        {
            RecordingGraphics graphics = new(320, 200);
            AssetSet assets = AssetSet.Load(AssetLocator.CreateFrom(Rendition, "8-bit"));
            graphics.SetImage("ObjectSprites", assets.Images["ObjectSprites"]);
            BbViewSurface surface = new(graphics, new ScreenLayout(320, 200), AssetLocator.CreateFrom(Rendition, "8-bit"));

            new EightBitRendition().CreateObjectView(surface).Draw(Model(@case));

            (string sheet, Vector2 position, _, Vector2 source, _) = Assert.Single(graphics.ImageParts);
            Assert.True(
                new Vector2(@case.Left, @case.Top) == position,
                string.Create(CultureInfo.InvariantCulture, $"{@case.Name}: drawn at {position}"));

            FastBitmap painted = graphics.Image(sheet);
            for (int y = 0; y < CellHeight; y++)
            {
                for (int x = 0; x < CellWidth; x++)
                {
                    uint argb = painted.GetPixel((int)source.X + (x / 2), (int)source.Y + y).Argb;
                    if ((argb >> 24) != 0)
                    {
                        Assert.True(
                            @case.Pixels[y][x] == Index(surface.Palette, argb),
                            string.Create(CultureInfo.InvariantCulture, $"{@case.Name}: pixel {x},{y}"));
                    }
                }
            }
        }
    }

    // BubblePop's own record of what $E90E drew, with the slot's position beside it.
    private static ObjectsModel Model(Case @case)
    {
        ObjectTable objects = new();
        EntityTable entities = new();
        Scores scores = new();
        BubblePop pop = new(
            objects,
            entities,
            new PlayerTable(),
            new(entities, scores, new(new FakeRandomSource())),
            scores,
            new(entities, new(new FakeRandomSource())));

        objects.Slot(@case.Slot).Type = @case.Type;
        objects.Slot(@case.Slot).Column = @case.Column;
        objects.Slot(@case.Slot).Row = @case.Row;
        objects.Slot(@case.Slot).SubX = @case.SubX;
        objects.Slot(@case.Slot).SubY = @case.SubY;
        objects.Slot(@case.Slot).X = @case.X;
        objects.Slot(@case.Slot).Y = @case.Y;
        pop.Counter = (byte)(@case.Counter - 1);
        pop.Update();

        return new(pop.Drawn, objects.Column.ToArray(), objects.Row.ToArray(), pop.DrawnSubY, LevelColours);
    }

    private static char Index(IPaletteCollection palette, uint argb)
    {
        for (int i = 0; i < 16; i++)
        {
            if (palette[i.ToString(CultureInfo.InvariantCulture)].Argb == argb)
            {
                return i.ToString("x", CultureInfo.InvariantCulture)[0];
            }
        }

        return '?';
    }

    private static List<Case> Cases(string capture)
    {
        string[] lines = File.ReadAllLines(
            Path.Combine(AppContext.BaseDirectory, "Views", "Captures", capture));
        List<Case> cases = [];
        for (int i = 0; i < lines.Length; i += 3 + CellHeight)
        {
            string[] head = lines[i].Split(' ');
            string[] bytes = lines[i + 1].Trim().Split(' ');
            string[] screen = lines[i + 2].Trim().Split(' ')[1].Split(',');
            cases.Add(new(
                lines[i],
                int.Parse(head[^1], CultureInfo.InvariantCulture),
                Hex(bytes[1]),
                Hex(bytes[3]),
                Hex(bytes[5]),
                Hex(bytes[7]),
                Hex(bytes[9]),
                Hex(bytes[11]),
                Hex(bytes[13]),
                bytes.Length > 15 ? Hex(bytes[15]) : (byte)0,
                int.Parse(screen[0], CultureInfo.InvariantCulture),
                int.Parse(screen[1], CultureInfo.InvariantCulture),
                [.. lines[(i + 3)..(i + 3 + CellHeight)].Select(l => l.Trim())]));
        }

        return cases;
    }

    private static byte Hex(string text)
        => byte.Parse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    private sealed record Case(
        string Name,
        int Slot,
        byte Type,
        byte Column,
        byte Row,
        byte SubX,
        byte SubY,
        byte X,
        byte Y,
        byte Counter,
        int Left,
        int Top,
        string[] Pixels);
}
