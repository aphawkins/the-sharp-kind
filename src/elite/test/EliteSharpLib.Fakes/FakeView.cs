// 'Elite - The Sharp Kind' - Andy Hawkins 2023-2026.
// 'Elite - The New Kind' - C.J.Pinder 1999-2001.
// Elite (C) I.Bell & D.Braben 1984.

using System.Diagnostics.CodeAnalysis;
using EliteSharpLib.Views;

namespace EliteSharpLib.Fakes;

[SuppressMessage(
    "Design",
    "MA0182",
    Justification = "Used by the test project through InternalsVisibleTo.")]
internal sealed class FakeView : IScreenController
{
    public void Draw()
    {
    }

    public void HandleInput()
    {
    }

    public void Reset()
    {
    }

    public void Update()
    {
    }
}
