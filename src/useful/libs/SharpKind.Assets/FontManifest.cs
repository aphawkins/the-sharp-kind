// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

namespace SharpKind.Assets;

//// JSON serializable

// Fonts grouped by kind, keyed by font type (Small/Large) matching FontKind. A kind with nothing declared is simply absent - only bitmap sheets are guaranteed.
public class FontManifest
{
    public IDictionary<string, BitmapFontEntry> Bitmap { get; init; } = new Dictionary<string, BitmapFontEntry>(StringComparer.Ordinal);

    public IDictionary<string, FonFontEntry> Fon { get; init; } = new Dictionary<string, FonFontEntry>(StringComparer.Ordinal);

    public IDictionary<string, TrueTypeFontEntry> TrueType { get; init; } =
        new Dictionary<string, TrueTypeFontEntry>(StringComparer.Ordinal);
}
