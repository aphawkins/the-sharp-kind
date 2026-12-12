// 'Elite - The Sharp Kind' - Andy Hawkins 2023-2026.
// 'Elite - The New Kind' - C.J.Pinder 1999-2001.
// Elite (C) I.Bell & D.Braben 1984.

using System.Numerics;
using System.Runtime.InteropServices;

namespace EliteSharp.Abstractions.Views;

/// <summary>
/// One planet blob on the short range chart, in screen space.
/// <paramref name="Size"/> is the original's radius, already scaled.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct ShortRangeChartPlanet(Vector2 Position, float Size);
