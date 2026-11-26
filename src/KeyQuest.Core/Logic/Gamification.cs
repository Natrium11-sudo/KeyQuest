using KeyQuest.Core.Models;

namespace KeyQuest.Core.Logic;

public static class XpRules
{
    public const int DailyChallengeBonus = 25;

    public static int ForTier(Tier tier) => Scoring.XpFor(tier);

    /// <summary>
    /// Zeitbonus im Drill: schnelle Antworten geben bis zu 10 XP zusätzlich,
    /// ab vier Sekunden keinen Bonus mehr.
    /// </summary>
    public static int DrillTimeBonus(int reactionMs)
    {
        var bonus = (int)Math.Round((4000 - reactionMs) / 400.0, MidpointRounding.AwayFromZero);
        return Math.Clamp(bonus, 0, 10);
    }
}

public sealed record LevelInfo(int Level, int XpIntoLevel, int XpForNextLevel, int TotalXp)
{
    public double Progress => XpForNextLevel <= 0 ? 1 : Math.Clamp((double)XpIntoLevel / XpForNextLevel, 0, 1);
    public int XpToNextLevel => Math.Max(0, XpForNextLevel - XpIntoLevel);
    public string Title => Levels.TitleFor(Level);
}

public static class Levels
{
    /// <summary>
    /// Level 1 startet bei 0 XP. Für Level 2 werden 100 XP benötigt, danach
    /// steigt der Bedarf pro Stufe um 50 XP (250, 450, 700, 1000 …).
    /// </summary>
    public static LevelInfo ForXp(int totalXp)
    {
        var remaining = Math.Max(0, totalXp);
        var level = 1;
        var need = 100;

        while (remaining >= need && level < 999)
        {
            remaining -= need;
            level++;
            need += 50;
        }

        return new LevelInfo(level, remaining, need, Math.Max(0, totalXp));
    }

    public static string TitleFor(int level) => level switch
    {
        <= 1 => "Tastatur-Neuling",
        2 => "Kürzel-Sammler",
        3 => "Shortcut-Späher",
        4 => "Tastenprofi",
        5 => "Kürzelmeister",
        6 => "Tastatur-Virtuose",
        _ => "Shortcut-Legende"
    };
}

public sealed record BadgeDefinition(string Id, string Title, string Description, string Glyph, int Target);

public sealed record BadgeProgress(
    BadgeDefinition Definition,
    int Current,
    int Target,
    bool IsUnlocked,
    DateTime? UnlockedUtc)
{
    public string Title => Definition.Title;
    public string Description => Definition.Description;
    public string Glyph => Definition.Glyph;
    public double Progress => Target <= 0 ? 1 : Math.Clamp((double)Current / Target, 0, 1);
    public string ProgressText => IsUnlocked
        ? "Freigeschaltet"
        : $"{Math.Min(Current, Target)} / {Math.Max(1, Target)}";
}

public static class BadgeCatalog
{
    public static readonly BadgeDefinition FirstTen = new(
        "first10", "Erste 10", "Beantworte zehn Kürzel richtig.", "\uE73E", 10);

    public static readonly BadgeDefinition STierMastered = new(
        "s-mastered", "S-Tier gemeistert", "Meistere jedes S-Tier-Kürzel (viermal richtig in Folge).", "\uE734", 0);

    public static readonly BadgeDefinition StreakSeven = new(
        "streak7", "7 Tage am Stück", "Lerne an sieben Tagen hintereinander.", "\uE787", 7);

    public static readonly BadgeDefinition PerfectRound = new(
        "perfect", "Perfekte Runde", "Beantworte eine Runde mit mindestens 10 von 10 richtig.", "\uE930", 1);

    public static readonly BadgeDefinition DrillsHundred = new(
        "drills100", "100 Drills", "Absolviere hundert Drill-Aufgaben.", "\uE765", 100);

    public static readonly BadgeDefinition NightOwl = new(
        "night", "Nachtlerner", "Lerne zwischen 22 und 5 Uhr.", "\uE708", 1);

    public static IReadOnlyList<BadgeDefinition> All { get; } = new[]
    {
        FirstTen, STierMastered, StreakSeven, PerfectRound, DrillsHundred, NightOwl
    };

    public static BadgeDefinition? ById(string id) => All.FirstOrDefault(b => b.Id == id);
}

public static class BadgeEngine
{
    /// <summary>Liefert die Ids aller Badges, die jetzt neu erreicht wurden.</summary>
    public static IReadOnlyList<string> EvaluateNew(ProgressSummary summary, IReadOnlyCollection<string> alreadyUnlocked)
    {
        var result = new List<string>();

        void Check(string id, bool achieved)
        {
            if (achieved && !alreadyUnlocked.Contains(id))
            {
                result.Add(id);
            }
        }

        Check(BadgeCatalog.FirstTen.Id, summary.TotalCorrect >= BadgeCatalog.FirstTen.Target);
        Check(BadgeCatalog.STierMastered.Id,
            summary.SShortcuts > 0 && summary.SMastered >= summary.SShortcuts);
        Check(BadgeCatalog.StreakSeven.Id, summary.CurrentStreak >= BadgeCatalog.StreakSeven.Target);
        Check(BadgeCatalog.PerfectRound.Id, summary.HasPerfectRound);
        Check(BadgeCatalog.DrillsHundred.Id, summary.TotalDrills >= BadgeCatalog.DrillsHundred.Target);
        Check(BadgeCatalog.NightOwl.Id, summary.LearnedAtNight);

        return result;
    }

    public static IReadOnlyList<BadgeProgress> BuildProgress(
        ProgressSummary summary,
        IReadOnlyDictionary<string, DateTime> unlocked)
    {
        var list = new List<BadgeProgress>(BadgeCatalog.All.Count);

        foreach (var definition in BadgeCatalog.All)
        {
            var (current, target) = definition.Id switch
            {
                "first10" => (summary.TotalCorrect, definition.Target),
                "s-mastered" => (summary.SMastered, summary.SShortcuts),
                "streak7" => (summary.CurrentStreak, definition.Target),
                "perfect" => (summary.HasPerfectRound ? 1 : 0, 1),
                "drills100" => (summary.TotalDrills, definition.Target),
                _ => (summary.LearnedAtNight ? 1 : 0, 1)
            };

            var isUnlocked = unlocked.TryGetValue(definition.Id, out var unlockedUtc);
            list.Add(new BadgeProgress(definition, current, target, isUnlocked, isUnlocked ? unlockedUtc : null));
        }

        return list;
    }
}
