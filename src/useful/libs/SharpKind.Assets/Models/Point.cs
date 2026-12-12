// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Numerics;

namespace SharpKind.Assets.Models;

public sealed record Point
{
    public required IList<FaceNormal> FaceNormals { get; init; }

    public Vector4 Coords { get; set; }
}
