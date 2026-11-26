using System.Diagnostics.CodeAnalysis;

namespace KeyQuest.Core.Logic;

/// <summary>Modifier einer Tastenkombination. Mehrere Werte können kombiniert werden.</summary>
[Flags]
public enum ChordModifiers
{
    None = 0,
    Ctrl = 1,
    Shift = 2,
    Alt = 4,
    Win = 8
}

/// <summary>
/// Plattformunabhängige Haupttaste. Die WinUI-Schicht übersetzt
/// <c>Windows.System.VirtualKey</c> in diese Werte.
/// </summary>
public enum DrillKey
{
    None = 0,
    A, B, C, D, E, F, G, H, I, J, K, L, M,
    N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
    D0, D1, D2, D3, D4, D5, D6, D7, D8, D9,
    F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
    Left, Right, Up, Down,
    Escape, Tab, Enter, Space, Backspace, Delete, Insert,
    Home, End, PageUp, PageDown,
    Pause, Period, Comma, Plus, Minus,
    Slash, Backslash, Semicolon, Quote, BracketLeft, BracketRight, Grave,
    Apps, PrintScreen
}

/// <summary>
/// Eine normalisierte Tastenkombination. Reihenfolge der Modifier und
/// Groß-/Kleinschreibung spielen beim Vergleich keine Rolle.
/// </summary>
public sealed class KeyChord : IEquatable<KeyChord>
{
    private KeyChord(ChordModifiers modifiers, DrillKey key, string keyToken)
    {
        Modifiers = modifiers;
        Key = key;
        KeyToken = keyToken;
    }

    public ChordModifiers Modifiers { get; }
    public DrillKey Key { get; }
    public string KeyToken { get; }
    public bool IsValid => Key != DrillKey.None;
    public bool HasWin => Modifiers.HasFlag(ChordModifiers.Win);

    /// <summary>Kanonische, sprachunabhängige Darstellung, z. B. <c>Ctrl+Shift+Escape</c>.</summary>
    public string Normalized
    {
        get
        {
            var parts = new List<string>(5);
            if (Modifiers.HasFlag(ChordModifiers.Ctrl)) parts.Add("ctrl");
            if (Modifiers.HasFlag(ChordModifiers.Shift)) parts.Add("shift");
            if (Modifiers.HasFlag(ChordModifiers.Alt)) parts.Add("alt");
            if (Modifiers.HasFlag(ChordModifiers.Win)) parts.Add("win");
            parts.Add(KeyToken.ToLowerInvariant());
            return string.Join("+", parts);
        }
    }

    public static bool TryParse(string? text, [NotNullWhen(true)] out KeyChord? chord)
    {
        chord = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var modifiers = ChordModifiers.None;
        TokenInfo? main = null;

        var parts = text.Split('+', StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            if (part.Length == 0)
            {
                continue;
            }

            if (!KeyTokens.TryLookup(part, out var token))
            {
                return false;
            }

            if (token.IsModifier)
            {
                modifiers |= token.Modifier;
            }
            else if (main is null)
            {
                main = token;
            }
            else
            {
                // Zwei Haupttasten sind keine gültige Kombination.
                return false;
            }
        }

        if (main is null)
        {
            return false;
        }

        chord = new KeyChord(modifiers, main.Drill, main.Canonical);
        return true;
    }

    public static KeyChord Parse(string text) =>
        TryParse(text, out var chord) ? chord : throw new FormatException($"Ungültiges Tastenkürzel: {text}");

    public bool Equals(KeyChord? other) =>
        other is not null && Modifiers == other.Modifiers && Key == other.Key;

    public override bool Equals(object? obj) => Equals(obj as KeyChord);

    public override int GetHashCode() => HashCode.Combine(Modifiers, Key);

    public override string ToString() => KeyFormatter.Format(this);
}

/// <summary>Anzeige und Normalisierung von Tastennamen (deutsch/englisch).</summary>
public static class KeyFormatter
{
    /// <summary>Wird aus den Einstellungen gesetzt. Bei Wechsel lädt die Oberfläche neu.</summary>
    public static bool UseEnglish { get; set; }

    public static string Format(string? keys, bool? english = null)
    {
        if (string.IsNullOrWhiteSpace(keys))
        {
            return string.Empty;
        }

        return KeyChord.TryParse(keys, out var chord)
            ? Format(chord, english)
            : keys;
    }

    public static string Format(KeyChord chord, bool? english = null) =>
        string.Join(" + ", Parts(chord, english));

    public static IReadOnlyList<string> Parts(string? keys, bool? english = null)
    {
        if (string.IsNullOrWhiteSpace(keys))
        {
            return Array.Empty<string>();
        }

        return KeyChord.TryParse(keys, out var chord)
            ? Parts(chord, english)
            : new[] { keys };
    }

    public static IReadOnlyList<string> Parts(KeyChord chord, bool? english = null)
    {
        var useEnglish = english ?? UseEnglish;
        var parts = new List<string>(5);

        if (chord.Modifiers.HasFlag(ChordModifiers.Ctrl)) parts.Add(ModifierDisplay(ChordModifiers.Ctrl, useEnglish));
        if (chord.Modifiers.HasFlag(ChordModifiers.Shift)) parts.Add(ModifierDisplay(ChordModifiers.Shift, useEnglish));
        if (chord.Modifiers.HasFlag(ChordModifiers.Alt)) parts.Add(ModifierDisplay(ChordModifiers.Alt, useEnglish));
        if (chord.Modifiers.HasFlag(ChordModifiers.Win)) parts.Add(ModifierDisplay(ChordModifiers.Win, useEnglish));

        if (chord.Key != DrillKey.None)
        {
            parts.Add(KeyTokens.Display(chord.Key, useEnglish));
        }

        return parts;
    }

    /// <summary>Live-Anzeige der gerade gedrückten Tasten im Drill.</summary>
    public static string FormatPressed(ChordModifiers modifiers, DrillKey key, bool? english = null)
    {
        var useEnglish = english ?? UseEnglish;
        var parts = new List<string>(5);
        if (modifiers.HasFlag(ChordModifiers.Ctrl)) parts.Add(ModifierDisplay(ChordModifiers.Ctrl, useEnglish));
        if (modifiers.HasFlag(ChordModifiers.Shift)) parts.Add(ModifierDisplay(ChordModifiers.Shift, useEnglish));
        if (modifiers.HasFlag(ChordModifiers.Alt)) parts.Add(ModifierDisplay(ChordModifiers.Alt, useEnglish));
        if (modifiers.HasFlag(ChordModifiers.Win)) parts.Add(ModifierDisplay(ChordModifiers.Win, useEnglish));
        if (key != DrillKey.None) parts.Add(KeyTokens.Display(key, useEnglish));
        return parts.Count == 0 ? "…" : string.Join(" + ", parts);
    }

    public static string Display(DrillKey key, bool? english = null) =>
        KeyTokens.Display(key, english ?? UseEnglish);

    private static string ModifierDisplay(ChordModifiers modifier, bool english) => modifier switch
    {
        ChordModifiers.Ctrl => english ? "Ctrl" : "Strg",
        ChordModifiers.Shift => english ? "Shift" : "Umschalt",
        ChordModifiers.Alt => "Alt",
        ChordModifiers.Win => "Win",
        _ => string.Empty
    };
}

/// <summary>Erkennt gefahrlose Kürzel für den Drill.</summary>
public static class DrillPolicy
{
    /// <summary>
    /// Windows fängt viele Kürzel selbst ab (Win+L sperrt den PC, Alt+F4 schließt
    /// die App, Strg+Umschalt+Esc öffnet den Task-Manager). Diese werden im Drill
    /// nicht abgefragt, sondern nur in Quiz und Lernkarten geübt.
    /// </summary>
    public static bool IsDrillable(string keys) =>
        KeyChord.TryParse(keys, out var chord) && IsDrillable(chord);

    public static bool IsDrillable(KeyChord chord)
    {
        if (!chord.IsValid || chord.Key == DrillKey.Plus)
        {
            // "+" benötigt auf deutschen Tastaturen zusätzlich Umschalt.
            return false;
        }

        if (chord.HasWin)
        {
            return false;
        }

        if (chord.Modifiers == ChordModifiers.Alt &&
            chord.Key is DrillKey.Tab or DrillKey.Escape or DrillKey.F4 or DrillKey.Space or DrillKey.Enter)
        {
            return false;
        }

        if (chord.Modifiers == ChordModifiers.Ctrl && chord.Key == DrillKey.Escape) return false;
        if (chord.Modifiers == (ChordModifiers.Ctrl | ChordModifiers.Shift) && chord.Key == DrillKey.Escape) return false;
        if (chord.Modifiers.HasFlag(ChordModifiers.Ctrl) && chord.Modifiers.HasFlag(ChordModifiers.Alt) &&
            chord.Key is DrillKey.Delete or DrillKey.Tab) return false;

        return true;
    }

    /// <summary>Vergleicht eine echte Eingabe mit dem erwarteten Kürzel.</summary>
    public static bool Matches(KeyChord expected, ChordModifiers pressedModifiers, DrillKey pressedKey) =>
        expected.Key == pressedKey && expected.Modifiers == pressedModifiers;
}

/// <summary>Interne Nachschlagetabelle für Tastennamen und Aliase.</summary>
internal sealed record TokenInfo(
    string Canonical,
    string German,
    string English,
    DrillKey Drill,
    ChordModifiers Modifier,
    bool IsModifier);

internal static class KeyTokens
{
    private static readonly Dictionary<string, TokenInfo> Aliases = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<DrillKey, TokenInfo> ByKey = new();

    static KeyTokens()
    {
        Add("Ctrl", "Strg", "Ctrl", DrillKey.None, ChordModifiers.Ctrl, true,
            "strg", "ctrl", "control", "steuerung");
        Add("Shift", "Umschalt", "Shift", DrillKey.None, ChordModifiers.Shift, true,
            "umschalt", "shift", "umschalttaste");
        Add("Alt", "Alt", "Alt", DrillKey.None, ChordModifiers.Alt, true, "alt");
        Add("Win", "Win", "Win", DrillKey.None, ChordModifiers.Win, true,
            "win", "windows", "meta", "start", "windowstaste");

        Add("Escape", "Esc", "Esc", DrillKey.Escape, aliases: new[] { "esc", "escape" });
        Add("Tab", "Tab", "Tab", DrillKey.Tab, aliases: new[] { "tab", "tabulator" });
        Add("Enter", "Enter", "Enter", DrillKey.Enter, aliases: new[] { "enter", "eingabe", "return" });
        Add("Space", "Leertaste", "Space", DrillKey.Space, aliases: new[] { "leertaste", "space", "leerzeichen" });
        Add("Backspace", "Rücktaste", "Backspace", DrillKey.Backspace, aliases: new[] { "rücktaste", "rucktaste", "backspace" });
        Add("Delete", "Entf", "Delete", DrillKey.Delete, aliases: new[] { "entf", "delete", "del" });
        Add("Insert", "Einfg", "Insert", DrillKey.Insert, aliases: new[] { "einfg", "insert", "ins" });
        Add("Home", "Pos1", "Home", DrillKey.Home, aliases: new[] { "pos1", "home" });
        Add("End", "Ende", "End", DrillKey.End, aliases: new[] { "ende", "end" });
        Add("PageUp", "Bild auf", "Page Up", DrillKey.PageUp, aliases: new[] { "bildauf", "pageup", "pgup" });
        Add("PageDown", "Bild ab", "Page Down", DrillKey.PageDown, aliases: new[] { "bildab", "pagedown", "pgdn" });
        Add("Up", "Pfeil oben", "Up", DrillKey.Up, aliases: new[] { "pfeiloben", "up", "arrowup", "↑" });
        Add("Down", "Pfeil unten", "Down", DrillKey.Down, aliases: new[] { "pfeilunten", "down", "arrowdown", "↓" });
        Add("Left", "Pfeil links", "Left", DrillKey.Left, aliases: new[] { "pfeillinks", "left", "arrowleft", "←" });
        Add("Right", "Pfeil rechts", "Right", DrillKey.Right, aliases: new[] { "pfeilrechts", "right", "arrowright", "→" });
        Add("Pause", "Pause", "Pause", DrillKey.Pause, aliases: new[] { "pause", "pausentaste", "break" });
        Add("Period", "Punkt", "Period", DrillKey.Period, aliases: new[] { "punkt", "period", "dot", ".", "oemperiod" });
        Add("Comma", "Komma", "Comma", DrillKey.Comma, aliases: new[] { "komma", "comma", "," });
        Add("Plus", "Plus", "Plus", DrillKey.Plus, aliases: new[] { "plus", "add", "oemplus" });
        Add("Minus", "Minus", "Minus", DrillKey.Minus, aliases: new[] { "minus", "subtract", "oemminus" });
        Add("Slash", "Schrägstrich", "Slash", DrillKey.Slash, aliases: new[] { "schrägstrich", "slash", "/" });
        Add("Backslash", "Backslash", "Backslash", DrillKey.Backslash, aliases: new[] { "backslash", "\\" });
        Add("Semicolon", "Semikolon", "Semicolon", DrillKey.Semicolon, aliases: new[] { "semikolon", "semicolon", ";" });
        Add("Quote", "Anführungszeichen", "Quote", DrillKey.Quote, aliases: new[] { "anführungszeichen", "quote", "'" });
        Add("BracketLeft", "Eckige Klammer links", "Left Bracket", DrillKey.BracketLeft, aliases: new[] { "bracketleft", "[" });
        Add("BracketRight", "Eckige Klammer rechts", "Right Bracket", DrillKey.BracketRight, aliases: new[] { "bracketright", "]" });
        Add("Grave", "Akzent", "Grave", DrillKey.Grave, aliases: new[] { "grave", "`" });
        Add("Apps", "Menü", "Menu", DrillKey.Apps, aliases: new[] { "menü", "menu", "apps", "kontextmenü", "kontextmenütaste" });
        Add("PrintScreen", "Druck", "Print Screen", DrillKey.PrintScreen, aliases: new[] { "druck", "printscreen", "print", "drucktaste" });

        for (var c = 'A'; c <= 'Z'; c++)
        {
            Add(c.ToString(), c.ToString(), c.ToString(), Enum.Parse<DrillKey>(c.ToString()));
        }

        for (var d = 0; d <= 9; d++)
        {
            Add(d.ToString(), d.ToString(), d.ToString(), Enum.Parse<DrillKey>("D" + d));
        }

        for (var f = 1; f <= 12; f++)
        {
            Add("F" + f, "F" + f, "F" + f, Enum.Parse<DrillKey>("F" + f));
        }
    }

    private static void Add(
        string canonical,
        string german,
        string english,
        DrillKey drill,
        ChordModifiers modifier = ChordModifiers.None,
        bool isModifier = false,
        params string[] aliases)
    {
        var info = new TokenInfo(canonical, german, english, drill, modifier, isModifier);

        Aliases[Normalize(canonical)] = info;
        if (isModifier)
        {
            foreach (var alias in aliases)
            {
                Aliases[Normalize(alias)] = info;
            }
        }
        else
        {
            foreach (var alias in aliases)
            {
                Aliases[Normalize(alias)] = info;
            }

            if (drill != DrillKey.None)
            {
                ByKey.TryAdd(drill, info);
            }
        }
    }

    private static string Normalize(string value) =>
        value.Trim().ToLowerInvariant().Replace(" ", string.Empty);

    public static bool TryLookup(string token, [NotNullWhen(true)] out TokenInfo? info) =>
        Aliases.TryGetValue(Normalize(token), out info);

    public static string Display(DrillKey key, bool english)
    {
        if (key == DrillKey.None)
        {
            return string.Empty;
        }

        return ByKey.TryGetValue(key, out var info)
            ? english ? info.English : info.German
            : key.ToString();
    }
}
