// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using SharpKind.Fakes.Input;

namespace SharpKind.Input.Tests;

public class IKeyboardTests
{
    [Fact]
    public void InitialStateIsNotPressedCloseFalseLastPressedDefault()
    {
        FakeKeyboard kb = new();

        Assert.False(kb.Close);
        Assert.False(kb.IsPressed(ConsoleKey.A));
        Assert.False(kb.IsPressed(ConsoleModifiers.Shift));
        (ConsoleKey key, ConsoleModifiers modifiers) = kb.LastPressed();
        Assert.Equal(default, key);
        Assert.Equal(default, modifiers);
    }

    [Fact]
    public void KeyDownSetsPressedLastPressedAndKeyUpRemovesPressed()
    {
        FakeKeyboard kb = new();

        kb.KeyDown(ConsoleKey.A, ConsoleModifiers.Shift);
        Assert.True(kb.IsPressed(ConsoleKey.A));
        Assert.True(kb.IsPressed(ConsoleModifiers.Shift));

        (ConsoleKey key, ConsoleModifiers modifiers) = kb.LastPressed();
        Assert.Equal(ConsoleKey.A, key);
        Assert.Equal(ConsoleModifiers.Shift, modifiers);

        kb.KeyUp(ConsoleKey.A, ConsoleModifiers.Shift);
        Assert.False(kb.IsPressed(ConsoleKey.A));
        Assert.False(kb.IsPressed(ConsoleModifiers.Shift));
    }

    [Fact]
    public void IsHeldReflectsContinuousKeyStateAcrossRepeatedPolls()
    {
        FakeKeyboard kb = new();

        kb.KeyDown(ConsoleKey.UpArrow, ConsoleModifiers.None);

        Assert.True(kb.IsHeld(ConsoleKey.UpArrow));
        Assert.True(kb.IsHeld(ConsoleKey.UpArrow)); // unlike IsPressed, repeated reads don't clear it

        kb.KeyUp(ConsoleKey.UpArrow, ConsoleModifiers.None);
        Assert.False(kb.IsHeld(ConsoleKey.UpArrow));
    }

    [Fact]
    public void ClearPressedRemovesAllPressed()
    {
        FakeKeyboard kb = new();

        kb.KeyDown(ConsoleKey.A, ConsoleModifiers.None);
        kb.KeyDown(ConsoleKey.B, ConsoleModifiers.Control);
        Assert.True(kb.IsPressed(ConsoleKey.A));
        Assert.True(kb.IsPressed(ConsoleKey.B));

        kb.ClearPressed();
        Assert.False(kb.IsPressed(ConsoleKey.A));
        Assert.False(kb.IsPressed(ConsoleKey.B));
    }

    [Fact]
    public void IsPressedConsumesAPressSoOnlyOneReaderActsOnIt()
    {
        FakeKeyboard kb = new();

        kb.KeyDown(ConsoleKey.M, ConsoleModifiers.None);

        Assert.True(kb.IsPressed(ConsoleKey.M));
        Assert.False(kb.IsPressed(ConsoleKey.M)); // the second reader sees nothing
    }

    [Fact]
    public void IsHeldReflectsContinuousModifierStateWithoutConsumingIt()
    {
        FakeKeyboard kb = new();

        // Ctrl arrives as its own event, keyless, and stays down while held.
        kb.KeyDown(ConsoleKey.None, ConsoleModifiers.Control);
        kb.KeyDown(ConsoleKey.M, ConsoleModifiers.None);

        Assert.True(kb.IsHeld(ConsoleModifiers.Control));
        Assert.True(kb.IsHeld(ConsoleModifiers.Control)); // repeated reads don't clear it
        Assert.True(kb.IsPressed(ConsoleKey.M));

        kb.KeyUp(ConsoleKey.None, ConsoleModifiers.Control);
        Assert.False(kb.IsHeld(ConsoleModifiers.Control));
    }

    [Fact]
    public void PollDoesNotThrowAndCloseCanBeSetByImplementation()
    {
        FakeKeyboard kb = new();

        // Poll is a no-op in the fake, but should not throw in real usage
        kb.Poll();

        // demonstrate Close is readable; implementation may control it
        kb.SetClose(value: true);
        Assert.True(kb.Close);
    }
}
