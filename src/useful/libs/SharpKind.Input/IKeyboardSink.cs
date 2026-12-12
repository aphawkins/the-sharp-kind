// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

namespace SharpKind.Input;

/// <summary>
/// Producer-facing side of the keyboard: written to by input backends (e.g.
/// <c language="csharp">SDLInput</c>) as raw key events arrive. Game code should depend on
/// <see cref="IKeyboard"/> instead, so it can't inject key events.
/// </summary>
public interface IKeyboardSink
{
    public bool Close { get; set; }

    public void KeyDown(ConsoleKey key, ConsoleModifiers modifiers);

    public void KeyUp(ConsoleKey key, ConsoleModifiers modifiers);
}
