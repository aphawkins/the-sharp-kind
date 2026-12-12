// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Numerics;

namespace SharpKind.Graphics;

// The first step of every scanline triangle fill, software and SDL alike.
public static class TriangleSort
{
    // Sorts the corners so that A.Y <= B.Y <= C.Y, each keeping the value that belongs to it.
    public static ((Vector2 Point, T Value) A, (Vector2 Point, T Value) B, (Vector2 Point, T Value) C) ByY<T>(
        (Vector2 Point, T Value) a,
        (Vector2 Point, T Value) b,
        (Vector2 Point, T Value) c)
    {
        if (b.Point.Y < a.Point.Y)
        {
            (a, b) = (b, a);
        }

        if (c.Point.Y < a.Point.Y)
        {
            (a, c) = (c, a);
        }

        if (c.Point.Y < b.Point.Y)
        {
            (b, c) = (c, b);
        }

        return (a, b, c);
    }
}
