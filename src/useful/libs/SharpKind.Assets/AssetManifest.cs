// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

namespace SharpKind.Assets;

//// JSON serializable

public class AssetManifest
{
    // What this rendition says its own colours are limited to, checked at
    // load. A rendition that declares nothing is unconstrained.
    public AssetColourLimits Colours { get; set; } = new();

    public string Palette { get; set; } = string.Empty;

    public IDictionary<string, string> Images { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    public IDictionary<string, string> Sfx { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    public IDictionary<string, string> Music { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    public IDictionary<string, string> SoundFonts { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    // Every kind of font, under one section, mirroring the single Fonts
    // folder the files themselves share.
    public FontManifest Fonts { get; init; } = new();

    public IDictionary<string, string> Models { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);
}
