// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Numerics;
using BenchmarkDotNet.Attributes;
using SharpKind.Assets;
using SharpKind.Fakes.Assets;

namespace SharpKind.Graphics.Benchmarks;

[JsonExporterAttribute.FullCompressed]
public class SoftwareGraphicsBenchmarks : IDisposable
{
    private const int ScreenHeightPixels = 512;
    private const int ScreenWidthPixels = 512;

    private readonly FastBitmap _fontBitmap;
    private SoftwareGraphics _graphics;
    private bool _isDisposed;

    public SoftwareGraphicsBenchmarks()
    {
        _fontBitmap = new(8, 8);
        _graphics = new(
            ScreenWidthPixels,
            ScreenHeightPixels,
            (_) => { },
            new Dictionary<string, FastBitmap>(StringComparer.Ordinal) { { "TestImage", new FastBitmap(16, 16) } },
            FontRasteriserSet.Only(new BitmapFontRasteriser(
                new Dictionary<string, BitmapFont>(StringComparer.Ordinal)
                {
                    {
                        "TestFont",
                        new BitmapFont(
                            _fontBitmap,
                            new BitmapFontAsset("test", new BitmapFontEntry { CellWidth = 8, CellHeight = 8, Columns = 1 }))
                    },
                })));
    }

    [Benchmark]
    public void Clear()
        => _graphics.Clear();

    public void Dispose()
    {
        // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    [Benchmark]
    public void DrawCircle()
        => _graphics.DrawCircle(new(255, 255), 100, BaseColors.White);

    [Benchmark]
    public void DrawCircleFilled()
        => _graphics.DrawCircleFilled(new(255, 255), 100, BaseColors.White);

    [Benchmark]
    public void DrawImage()
        => _graphics.DrawImage("TestImage", new(1, 1));

    [Benchmark]
    public void DrawImageCentre()
            => _graphics.DrawImageCentre("TestImage", 10f);

    [Benchmark]
    public void DrawLine()
        => _graphics.DrawLine(new(0, 0), new(512, 512), BaseColors.White);

    [Benchmark]
    public void DrawPixel()
        => _graphics.DrawPixel(new(255, 255), BaseColors.White);

    [Benchmark]
    public void DrawPolygon()
    {
        Vector2[] points = [new(0, 0), new(10, 0), new(10, 10), new(0, 10)];
        _graphics.DrawPolygon(points, BaseColors.White);
    }

    [Benchmark]
    public void DrawPolygonFilled()
    {
        Vector2[] tri = [new(1, 1), new(3, 1), new(2, 3)];
        _graphics.DrawPolygonFilled(tri, BaseColors.White);
    }

    // Rectangle functions
    [Benchmark]
    public void DrawRectangle()
        => _graphics.DrawRectangle(new(1, 1), 10, 6, BaseColors.White);

    [Benchmark]
    public void DrawRectangleCentre()
        => _graphics.DrawRectangleCentre(10f, 10, 6, BaseColors.White);

    [Benchmark]
    public void DrawRectangleFilled()
        => _graphics.DrawRectangleFilled(new(1, 1), 10, 6, BaseColors.White);

    // Text functions - use whitespace where appropriate to exercise early-return paths quickly
    [Benchmark]
    public void DrawTextCentreWhitespace()
        => _graphics.DrawTextCentre(0f, "   ", "TestFont", BaseColors.White);

    [Benchmark]
    public void DrawTextLeftWhitespace()
        => _graphics.DrawTextLeft(new(0, 0), " ", "TestFont", BaseColors.White);

    [Benchmark]
    public void DrawTextRightWhitespace()
        => _graphics.DrawTextRight(new(0, 0), string.Empty, "TestFont", BaseColors.White);

    // Triangle functions
    [Benchmark]
    public void DrawTriangle()
    {
        Vector2 a = new(1, 1);
        Vector2 b = new(3, 1);
        Vector2 c = new(2, 3);
        _graphics.DrawTriangle(a, b, c, BaseColors.White);
    }

    [Benchmark]
    public void DrawTriangleFilled()
    {
        Vector2 a = new(1, 1);
        Vector2 b = new(3, 1);
        Vector2 c = new(2, 3);
        _graphics.DrawTriangleFilled(a, b, c, BaseColors.White);
    }

    [Benchmark]
    public void Create()
        => _graphics = SoftwareGraphics.Create(ScreenWidthPixels, ScreenHeightPixels, (_) => { }, new FakeAssetLocator());

    [Benchmark]
    public float ScreenHeight()
        => _graphics.ScreenHeight;

    // Screen update and clip region
    [Benchmark]
    public void ScreenUpdate()
        => _graphics.ScreenUpdate();

    // Property getters
    [Benchmark]
    public float ScreenWidth()
        => _graphics.ScreenWidth;

    [Benchmark]
    public void SetClipRegion()
        => _graphics.SetClipRegion(new Vector2(1, 1), 10, 10);

    protected virtual void Dispose(bool disposing)
    {
        if (!_isDisposed)
        {
            if (disposing)
            {
                // dispose managed state (managed objects)
                _graphics?.Dispose();
                _fontBitmap?.Dispose();
            }

            // free unmanaged resources (unmanaged objects) and override finalizer
            // set large fields to null
            _isDisposed = true;
        }
    }
}
