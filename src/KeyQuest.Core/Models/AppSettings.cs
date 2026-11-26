namespace KeyQuest.Core.Models;

/// <summary>Alle lokal gespeicherten Einstellungen. Werte werden als Key/Value in SQLite abgelegt.</summary>
public sealed class AppSettings
{
    public const string ThemeSystem = "System";
    public const string ThemeLight = "Hell";
    public const string ThemeDark = "Dunkel";

    public const string PersonaDeveloper = "Developer";
    public const string PersonaOffice = "Office";
    public const string PersonaPower = "Power-User";

    public const string LanguageGerman = "de";
    public const string LanguageEnglish = "en";

    public const int DefaultDailyGoalXp = 50;
    public const int MinDailyGoalXp = 10;
    public const int MaxDailyGoalXp = 500;

    public string Theme { get; set; } = ThemeSystem;
    public bool SoundsEnabled { get; set; } = true;
    public bool ConfettiEnabled { get; set; } = true;
    public int DailyGoalXp { get; set; } = DefaultDailyGoalXp;
    public string DefaultTier { get; set; } = "S";
    public bool EnglishKeyNames { get; set; }
    public string Language { get; set; } = LanguageGerman;
    public bool OnboardingCompleted { get; set; }
    public string Persona { get; set; } = PersonaOffice;

    public Tier DefaultTierValue =>
        Enum.TryParse<Tier>(DefaultTier, ignoreCase: true, out var tier) ? tier : Tier.S;

    public string PersonaTitle => Persona switch
    {
        PersonaDeveloper => "Developer",
        PersonaPower => "Power-User",
        _ => "Office"
    };

    public static IReadOnlyDictionary<string, string> Defaults { get; } = new Dictionary<string, string>
    {
        ["theme"] = ThemeSystem,
        ["sounds"] = "1",
        ["confetti"] = "1",
        ["dailyGoalXp"] = DefaultDailyGoalXp.ToString(System.Globalization.CultureInfo.InvariantCulture),
        ["defaultTier"] = "S",
        ["englishKeys"] = "0",
        ["language"] = LanguageGerman,
        ["onboardingDone"] = "0",
        ["persona"] = PersonaOffice
    };

    public static AppSettings FromDictionary(IReadOnlyDictionary<string, string> values)
    {
        var settings = new AppSettings
        {
            Theme = values.TryGetValue("theme", out var theme) && theme is ThemeSystem or ThemeLight or ThemeDark
                ? theme
                : ThemeSystem,
            SoundsEnabled = ReadBool(values, "sounds", true),
            ConfettiEnabled = ReadBool(values, "confetti", true),
            EnglishKeyNames = ReadBool(values, "englishKeys", false),
            Language = values.TryGetValue("language", out var language) && language == LanguageEnglish
                ? LanguageEnglish
                : LanguageGerman,
            OnboardingCompleted = ReadBool(values, "onboardingDone", false),
            DefaultTier = values.TryGetValue("defaultTier", out var tier) && tier is "S" or "A" or "B" or "C"
                ? tier
                : "S",
            Persona = values.TryGetValue("persona", out var persona) && persona is PersonaDeveloper or PersonaOffice or PersonaPower
                ? persona
                : PersonaOffice
        };

        if (values.TryGetValue("dailyGoalXp", out var goalText) &&
            int.TryParse(goalText, System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out var goal))
        {
            settings.DailyGoalXp = Math.Clamp(goal, MinDailyGoalXp, MaxDailyGoalXp);
        }

        return settings;
    }

    public Dictionary<string, string> ToDictionary() => new()
    {
        ["theme"] = Theme,
        ["sounds"] = SoundsEnabled ? "1" : "0",
        ["confetti"] = ConfettiEnabled ? "1" : "0",
        ["dailyGoalXp"] = DailyGoalXp.ToString(System.Globalization.CultureInfo.InvariantCulture),
        ["defaultTier"] = DefaultTier,
        ["englishKeys"] = EnglishKeyNames ? "1" : "0",
        ["language"] = Language,
        ["onboardingDone"] = OnboardingCompleted ? "1" : "0",
        ["persona"] = Persona
    };

    public AppSettings Clone() => new()
    {
        Theme = Theme,
        SoundsEnabled = SoundsEnabled,
        ConfettiEnabled = ConfettiEnabled,
        DailyGoalXp = DailyGoalXp,
        DefaultTier = DefaultTier,
        EnglishKeyNames = EnglishKeyNames,
        Language = Language,
        OnboardingCompleted = OnboardingCompleted,
        Persona = Persona
    };

    private static bool ReadBool(IReadOnlyDictionary<string, string> values, string key, bool fallback)
    {
        if (!values.TryGetValue(key, out var text))
        {
            return fallback;
        }

        return text is "1" or "true" or "True" or "ja";
    }
}
