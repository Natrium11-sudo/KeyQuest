namespace KeyQuest.Core.Localization;

/// <summary>
/// Zentrale, UI-freie Lokalisierung. Die App hält die Sprache in den Einstellungen;
/// Texte werden an der Stelle ihres Entstehens zweisprachig hinterlegt. So gibt es
/// keine Ressourcen-IDs, die auseinanderlaufen können.
/// </summary>
public static class Loc
{
    public const string German = "de";
    public const string English = "en";

    public static string Language { get; private set; } = German;

    public static bool IsEnglish => Language == English;

    /// <summary>Wird ausgelöst, wenn die Sprache gewechselt hat.</summary>
    public static event EventHandler? LanguageChanged;

    public static void SetLanguage(string? language)
    {
        var normalized = string.Equals(language, English, StringComparison.OrdinalIgnoreCase)
            ? English
            : German;

        if (normalized == Language)
        {
            return;
        }

        Language = normalized;
        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Wählt den Text passend zur aktuellen Sprache.</summary>
    public static string T(string german, string english) => IsEnglish ? english : german;

    /// <summary>Formatiert den Text der aktuellen Sprache mit Argumenten.</summary>
    public static string F(string germanFormat, string englishFormat, params object?[] args) =>
        string.Format(IsEnglish ? englishFormat : germanFormat, args);
}
