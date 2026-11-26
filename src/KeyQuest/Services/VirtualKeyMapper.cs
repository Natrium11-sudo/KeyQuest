using KeyQuest.Core.Logic;
using Microsoft.UI.Input;
using Windows.System;
using Windows.UI.Core;

namespace KeyQuest;

public static class VirtualKeyMapper
{
    public static bool IsModifier(VirtualKey key) => key is
        VirtualKey.Control or VirtualKey.Shift or VirtualKey.Menu or
        VirtualKey.LeftWindows or VirtualKey.RightWindows;

    public static ChordModifiers GetModifiers()
    {
        var modifiers = ChordModifiers.None;

        if (IsDown(VirtualKey.Control)) modifiers |= ChordModifiers.Ctrl;
        if (IsDown(VirtualKey.Shift)) modifiers |= ChordModifiers.Shift;
        if (IsDown(VirtualKey.Menu)) modifiers |= ChordModifiers.Alt;
        if (IsDown(VirtualKey.LeftWindows) || IsDown(VirtualKey.RightWindows)) modifiers |= ChordModifiers.Win;

        return modifiers;
    }

    public static DrillKey ToDrillKey(VirtualKey key)
    {
        if (key >= VirtualKey.A && key <= VirtualKey.Z)
        {
            return (DrillKey)((int)DrillKey.A + ((int)key - (int)VirtualKey.A));
        }

        if (key >= VirtualKey.Number0 && key <= VirtualKey.Number9)
        {
            return (DrillKey)((int)DrillKey.D0 + ((int)key - (int)VirtualKey.Number0));
        }

        if (key >= VirtualKey.NumberPad0 && key <= VirtualKey.NumberPad9)
        {
            return (DrillKey)((int)DrillKey.D0 + ((int)key - (int)VirtualKey.NumberPad0));
        }

        if (key >= VirtualKey.F1 && key <= VirtualKey.F12)
        {
            return (DrillKey)((int)DrillKey.F1 + ((int)key - (int)VirtualKey.F1));
        }

        var named = key switch
        {
            VirtualKey.Left => DrillKey.Left,
            VirtualKey.Right => DrillKey.Right,
            VirtualKey.Up => DrillKey.Up,
            VirtualKey.Down => DrillKey.Down,
            VirtualKey.Escape => DrillKey.Escape,
            VirtualKey.Tab => DrillKey.Tab,
            VirtualKey.Enter => DrillKey.Enter,
            VirtualKey.Space => DrillKey.Space,
            VirtualKey.Back => DrillKey.Backspace,
            VirtualKey.Delete => DrillKey.Delete,
            VirtualKey.Insert => DrillKey.Insert,
            VirtualKey.Home => DrillKey.Home,
            VirtualKey.End => DrillKey.End,
            VirtualKey.PageUp => DrillKey.PageUp,
            VirtualKey.PageDown => DrillKey.PageDown,
            VirtualKey.Pause => DrillKey.Pause,
            VirtualKey.Snapshot => DrillKey.PrintScreen,
            // VK_APPS (Kontextmenütaste) heißt in der WinRT-Enum "Application".
            VirtualKey.Application => DrillKey.Apps,
            VirtualKey.Add => DrillKey.Plus,
            VirtualKey.Subtract => DrillKey.Minus,
            VirtualKey.Decimal => DrillKey.Period,
            _ => DrillKey.None
        };

        if (named != DrillKey.None)
        {
            return named;
        }

        // OEM-Tasten haben je nach Layout unterschiedliche Bedeutungen;
        // die virtuellen Codes sind jedoch stabil.
        return (int)key switch
        {
            186 => DrillKey.Semicolon,
            187 => DrillKey.Plus,
            188 => DrillKey.Comma,
            189 => DrillKey.Minus,
            190 => DrillKey.Period,
            191 => DrillKey.Slash,
            192 => DrillKey.Grave,
            219 => DrillKey.BracketLeft,
            220 => DrillKey.Backslash,
            221 => DrillKey.BracketRight,
            222 => DrillKey.Quote,
            _ => DrillKey.None
        };
    }

    private static bool IsDown(VirtualKey key) =>
        InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
}
