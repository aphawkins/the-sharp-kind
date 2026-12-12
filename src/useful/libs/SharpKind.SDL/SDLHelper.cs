// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using SDL;
using static SDL.SDL3;

namespace SharpKind.SDL;

internal static class SDLHelper
{
    internal static void Throw(string? methodName)
        => throw new SDLException($"SDL3 Error. Method '{methodName}' failed. Error: " + SDL_GetError());

    internal static (ConsoleKey Key, ConsoleModifiers Modifiers) KeyConverter(SDL_Keycode sdlKey)
        => sdlKey is SDL_Keycode.SDLK_LCTRL or SDL_Keycode.SDLK_RCTRL
            ? (ConsoleKey.None, ConsoleModifiers.Control)
            : (ToConsoleKey(sdlKey), ConsoleModifiers.None);

    private static ConsoleKey ToConsoleKey(SDL_Keycode sdlKey)
        => sdlKey switch
        {
            SDL_Keycode.SDLK_BACKSPACE => ConsoleKey.Backspace,
            SDL_Keycode.SDLK_SLASH => ConsoleKey.Oem2,
            SDL_Keycode.SDLK_DOWN => ConsoleKey.DownArrow,
            SDL_Keycode.SDLK_TAB => ConsoleKey.Tab,
            SDL_Keycode.SDLK_RETURN => ConsoleKey.Enter,
            SDL_Keycode.SDLK_ESCAPE => ConsoleKey.Escape,
            SDL_Keycode.SDLK_SPACE => ConsoleKey.Spacebar,
            SDL_Keycode.SDLK_COMMA => ConsoleKey.OemComma,
            SDL_Keycode.SDLK_LEFT => ConsoleKey.LeftArrow,
            SDL_Keycode.SDLK_PERIOD => ConsoleKey.OemPeriod,
            SDL_Keycode.SDLK_RIGHT => ConsoleKey.RightArrow,
            SDL_Keycode.SDLK_UP => ConsoleKey.UpArrow,
            _ => ToRangeKey(sdlKey),
        };

    // Letters, digits and function keys are each a run, in the same order, in both enumerations.
    private static ConsoleKey ToRangeKey(SDL_Keycode sdlKey)
        => sdlKey switch
        {
            >= SDL_Keycode.SDLK_A and <= SDL_Keycode.SDLK_Z => ConsoleKey.A + (int)(sdlKey - SDL_Keycode.SDLK_A),
            >= SDL_Keycode.SDLK_0 and <= SDL_Keycode.SDLK_9 => ConsoleKey.D0 + (int)(sdlKey - SDL_Keycode.SDLK_0),
            >= SDL_Keycode.SDLK_F1 and <= SDL_Keycode.SDLK_F12 => ConsoleKey.F1 + (int)(sdlKey - SDL_Keycode.SDLK_F1),
            _ => ConsoleKey.None,
        };
}
