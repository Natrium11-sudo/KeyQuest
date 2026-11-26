using KeyQuest.Core.Localization;
using KeyQuest.Core.Models;

namespace KeyQuest.Core.Logic;

/// <summary>Eine Antwortoption im Quiz.</summary>
public sealed record QuizOptionData(string Keys, string Text, bool IsCorrect);

/// <summary>
/// Stellt Sessions zusammen. Innerhalb eines Tiers wird zufällig gemischt,
/// bei zu wenigen Einträgen mit den nächstbesten Shortcuts aufgefüllt.
/// </summary>
public static class SessionPlanner
{
    public static IReadOnlyList<ShortcutItem> ForTier(
        IEnumerable<ShortcutItem> source,
        Tier tier,
        int count,
        Random? random = null)
    {
        var rng = random ?? Random.Shared;
        var all = source.ToList();
        var selected = new List<ShortcutItem>(count);

        var preferred = all.Where(item => item.Tier == tier)
            .OrderBy(_ => rng.Next())
            .ToList();
        selected.AddRange(preferred.Take(count));

        if (selected.Count < count)
        {
            var fallback = all
                .Where(item => item.Tier != tier)
                .OrderByDescending(item => item.Tier == Tier.S ? 4 : item.Tier == Tier.A ? 3 : item.Tier == Tier.B ? 2 : 1)
                .ThenByDescending(item => item.Score)
                .ToList();

            foreach (var item in fallback)
            {
                if (selected.Count >= count) break;
                if (selected.All(existing => existing.Id != item.Id))
                {
                    selected.Add(item);
                }
            }
        }

        return selected;
    }

    /// <summary>Fällige Kürzel zuerst, danach die mit dem ältesten Fälligkeitsdatum.</summary>
    public static IReadOnlyList<ShortcutItem> Due(IEnumerable<ShortcutItem> source, int count, DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        return source
            .Where(item => item.Progress.DueUtc <= now)
            .OrderBy(item => item.Progress.DueUtc)
            .ThenByDescending(item => item.Score)
            .Take(count)
            .ToList();
    }

    /// <summary>Persönliche Startliste während des Onboardings.</summary>
    public static IReadOnlyList<ShortcutItem> Recommended(IEnumerable<ShortcutItem> source, string persona, int count = 6)
    {
        var tag = persona switch
        {
            "Developer" => "dev",
            "Power-User" => "power",
            _ => "office"
        };

        return source
            .Where(item => item.Tier is Tier.S or Tier.A)
            .OrderByDescending(item => item.Tags.Contains(tag, StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            .ThenByDescending(item => item.Score)
            .Take(count)
            .ToList();
    }

    /// <summary>
    /// Tagesherausforderung: fünf Kürzel, deterministisch aus dem Datum abgeleitet,
    /// damit sie über den Tag hinweg stabil bleibt (auch nach einem Neustart).
    /// </summary>
    public static IReadOnlyList<ShortcutItem> Daily(
        IEnumerable<ShortcutItem> source,
        DateOnly day,
        int count = 5)
    {
        var pool = source.Where(item => item.Tier is Tier.S or Tier.A).ToList();
        if (pool.Count < count)
        {
            pool = source.ToList();
        }

        return pool
            .OrderBy(item => StableRank(item.Id, day))
            .Take(count)
            .ToList();
    }

    private static uint StableRank(int id, DateOnly day)
    {
        unchecked
        {
            var value = (uint)id * 2654435761u;
            value ^= (uint)day.DayNumber * 2246822519u;
            value ^= value >> 13;
            return value;
        }
    }

    public static IReadOnlyList<QuizOptionData> BuildQuizOptions(
        ShortcutItem question,
        IReadOnlyList<ShortcutItem> pool,
        Random? random = null)
    {
        var rng = random ?? Random.Shared;
        var usedDescriptions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            question.DisplayDescription
        };

        var options = new List<QuizOptionData>
        {
            new(question.Keys, question.DisplayDescription, true)
        };

        var sameCategory = pool
            .Where(item => item.Id != question.Id && item.Category == question.Category)
            .OrderBy(_ => rng.Next())
            .ToList();

        var others = pool
            .Where(item => item.Id != question.Id && item.Category != question.Category)
            .OrderBy(_ => rng.Next())
            .ToList();

        foreach (var candidate in sameCategory.Concat(others))
        {
            if (options.Count >= 4) break;
            if (!usedDescriptions.Add(candidate.DisplayDescription)) continue;
            options.Add(new QuizOptionData(candidate.Keys, candidate.DisplayDescription, false));
        }

        // Bei sehr kleiner Datenbasis mit beliebigen Texten auffüllen.
        var fillers = new[]
        {
            Loc.T("Fenster schließen", "Close the window"),
            Loc.T("Zwischenablage öffnen", "Open the clipboard"),
            Loc.T("Screenshot aufnehmen", "Take a screenshot"),
            Loc.T("Einstellungen öffnen", "Open the settings")
        };

        foreach (var filler in fillers)
        {
            if (options.Count >= 4) break;
            if (usedDescriptions.Add(filler))
            {
                options.Add(new QuizOptionData(string.Empty, filler, false));
            }
        }

        return options.OrderBy(_ => rng.Next()).ToList();
    }
}
