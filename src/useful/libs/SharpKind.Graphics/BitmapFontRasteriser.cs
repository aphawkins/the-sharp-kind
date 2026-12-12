// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Numerics;

namespace SharpKind.Graphics;

/// <summary>
/// Draws text from the renditions' own font sheets - the artwork each
/// rendition ships, in the two shapes <see cref="BitmapFont"/> describes.
/// </summary>
public sealed class BitmapFontRasteriser : IFontRasteriser
{
    private readonly IDictionary<string, BitmapFont> _fonts;

    public BitmapFontRasteriser(IDictionary<string, BitmapFont> fonts)
    {
        ArgumentNullException.ThrowIfNull(fonts);

        _fonts = fonts;
    }

    public FastBitmap Rasterise(string text, string fontType, FastColor color)
    {
        ArgumentNullException.ThrowIfNull(text);

        BitmapFont font = _fonts[fontType];

        // Sized for the worst case (every glyph as wide as its cell), then cut down once actual widths are known for proportional sheets.
        using FastBitmap temp = new(text.Length * font.DrawnCellWidth, font.CellHeight);
        int totalWidth = 0;

        foreach (char letter in text)
        {
            totalWidth += !font.Has(letter)
                    ? MissingWidth(font)
                    : font.IsProportional
                        ? AppendProportionalGlyph(font, temp, totalWidth, letter, color)
                        : AppendGridGlyph(font, temp, totalWidth, letter, color);
        }

        return temp.Resize(totalWidth, font.CellHeight);
    }

    // Measured from the sheet directly - going via the backends' colour-keyed text cache would fill it with an entry per colour ever measured in.
    public Vector2 Measure(string text, string fontType)
    {
        ArgumentNullException.ThrowIfNull(text);

        BitmapFont font = _fonts[fontType];

        if (string.IsNullOrWhiteSpace(text))
        {
            return new(0, font.CellHeight);
        }

        int width = 0;
        foreach (char letter in text)
        {
            width += !font.Has(letter)
                    ? MissingWidth(font)
                    : font.IsProportional
                        ? ProportionalGlyphWidth(font, letter)
                        : font.DrawnCellWidth;
        }

        return new(width, font.CellHeight);
    }

    // A character with no cell leaves a space-width gap rather than a substitute glyph (unlike the .fon rasteriser), keeping the line readable.
    private static int MissingWidth(BitmapFont font)
        => font.IsProportional ? ProportionalGlyphWidth(font, ' ') : font.DrawnCellWidth;

    // Ink takes the requested colour, background becomes transparent, everything else copies through - letting a glyph carry more than one colour.
    private static FastColor Recolour(BitmapFont font, int x, int y, in FastColor color)
    {
        FastColor pixelColor = font.Image.GetPixel(x, y);

        return pixelColor == font.Ink ? color : pixelColor == font.Background ? BaseColors.TransparentBlack : pixelColor;
    }

    // Monospaced: every glyph fills its cell, so there is nothing to measure
    // and no marker to look for.
    private static int AppendGridGlyph(BitmapFont font, FastBitmap temp, int left, char letter, in FastColor color)
    {
        (int originX, int originY) = font.CellOrigin(letter);

        for (int y = 0; y < font.CellHeight; y++)
        {
            for (int x = 0; x < font.CellWidth; x++)
            {
                FastColor pixel = Recolour(font, originX + x, originY + y, color);

                for (int stretch = 0; stretch < font.WidthScale; stretch++)
                {
                    temp.SetPixel(left + (x * font.WidthScale) + stretch, y, pixel);
                }
            }
        }

        return font.DrawnCellWidth;
    }

    // Width half of AppendProportionalGlyph; Recolour leaves magenta alone so markers stay put regardless of text colour.
    private static int ProportionalGlyphWidth(BitmapFont font, char letter)
    {
        (int originX, int originY) = font.CellOrigin(letter);
        int maxCharWidth = 0;

        // The first row is always read; a magenta pixel where a later row would start ends the glyph.
        for (int charY = 0;
            charY <= font.Image.Height && (charY == 0 || font.Image.GetPixel(originX, originY + charY) != BaseColors.Magenta);
            charY++)
        {
            int rowWidth = 1;
            for (int charX = 1;
                charX <= font.Image.Width && font.Image.GetPixel(originX + charX, originY + charY) != BaseColors.Magenta;
                charX++)
            {
                rowWidth = charX + 1;
            }

            maxCharWidth = Math.Max(maxCharWidth, rowWidth);
        }

        return maxCharWidth;
    }

    // Variable width: a magenta marker ends each row of the glyph, and a
    // magenta pixel where the next row would start ends the glyph.
    private static int AppendProportionalGlyph(BitmapFont font, FastBitmap temp, int left, char letter, in FastColor color)
    {
        (int originX, int originY) = font.CellOrigin(letter);
        int maxCharWidth = 0;
        FastColor pixelColor = Recolour(font, originX, originY, color);

        for (int charY = 0;
            charY <= font.Image.Height && (charY == 0 || pixelColor != BaseColors.Magenta);
            charY++)
        {
            int rowWidth = 0;
            for (int charX = 0;
                charX <= font.Image.Width && (charX == 0 || pixelColor != BaseColors.Magenta);
                charX++)
            {
                temp.SetPixel(left + charX, charY, pixelColor);
                rowWidth = charX + 1;
                pixelColor = Recolour(font, originX + rowWidth, originY + charY, color);
            }

            maxCharWidth = Math.Max(maxCharWidth, rowWidth);
            pixelColor = Recolour(font, originX, originY + charY + 1, color);
        }

        return maxCharWidth;
    }
}
