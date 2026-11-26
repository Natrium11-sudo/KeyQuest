using KeyQuest.Core.Logic;

namespace KeyQuest.Core.Models;

/// <summary>Prioritätsstufe eines Shortcuts. Wird aus dem gewichteten Score berechnet.</summary>
public enum Tier
{
    S = 0,
    A = 1,
    B = 2,
    C = 3
}

/// <summary>Ein Eintrag aus dem mitgelieferten Seed-Katalog (ohne Datenbank-Id).</summary>
public sealed record ShortcutSeed(
    string Keys,
    string Category,
    string Description,
    int Importance,
    int Frequency,
    int TimeSaving,
    int Difficulty,
    string WindowsVersion,
    string Tags);

/// <summary>Lernstand eines Shortcuts, gespeichert in der Tabelle <c>Progress</c>.</summary>
public sealed record ShortcutProgress(
    int ShortcutId,
    int Repetitions,
    double EaseFactor,
    int IntervalDays,
    DateTime DueUtc,
    int CorrectCount,
    int WrongCount,
    int StreakCorrect,
    DateTime? LastSeenUtc,
    int AvgReactionMs,
    int ReactionSamples,
    bool Mastered)
{
    public static ShortcutProgress CreateNew(int shortcutId, DateTime nowUtc) =>
        new(shortcutId, 0, 2.5, 0, nowUtc, 0, 0, 0, null, 0, 0, false);
}

/// <summary>
/// Ein Shortcut mit Lernstand. Die Eigenschaften sind unveränderlich; Listen werden nach
/// einer Antwort neu geladen. Score und Tier werden immer aus den Faktoren berechnet,
/// damit die Formel die einzige Quelle der Wahrheit bleibt.
/// </summary>
public sealed class ShortcutItem
{
    public int Id { get; init; }
    public string Keys { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int Importance { get; init; }
    public int Frequency { get; init; }
    public int TimeSaving { get; init; }
    public int Difficulty { get; init; }
    public string WindowsVersion { get; init; } = "10/11";
    public string Tags { get; init; } = string.Empty;
    public ShortcutProgress Progress { get; init; } = ShortcutProgress.CreateNew(0, DateTime.UtcNow);

    public double Score => Scoring.WeightedScore(Importance, Frequency, TimeSaving, Difficulty);
    public Tier Tier => Scoring.TierFor(Score);
    public string TierLabel => Tier.ToString();
    public string ScoreText => $"{Score:0.00} Punkte";
    public string DisplayKeys => KeyFormatter.Format(Keys);
    public string CategoryAndWindows => $"{Category} · Windows {WindowsVersion}";
    public bool IsDue => Progress.DueUtc <= DateTime.UtcNow;
    public bool IsMastered => Progress.Mastered;
    public bool IsDrillable => DrillPolicy.IsDrillable(Keys);

    public string DueText
    {
        get
        {
            var dueLocal = Progress.DueUtc.ToLocalTime();
            var today = DateTime.Today;
            if (dueLocal <= DateTime.Now)
            {
                return "Jetzt fällig";
            }

            if (dueLocal.Date == today)
            {
                return "Heute fällig";
            }

            if (dueLocal.Date == today.AddDays(1))
            {
                return "Morgen fällig";
            }

            return $"Fällig am {dueLocal:dd.MM.yyyy}";
        }
    }

    public string ProgressText => IsMastered
        ? "Gemeistert"
        : Progress.CorrectCount + Progress.WrongCount == 0
            ? "Neu"
            : $"{Progress.CorrectCount} richtig · {Progress.WrongCount} falsch";
}

/// <summary>Kennzahlen für Dashboard, Statistik und Badge-Prüfung.</summary>
public sealed record ProgressSummary(
    int TotalReviews,
    int TotalCorrect,
    int TotalDrills,
    int CurrentStreak,
    bool HasPerfectRound,
    bool LearnedAtNight,
    int SShortcuts,
    int SMastered,
    int TotalXp,
    int DueCount,
    int MasteredCount,
    int ShortcutCount,
    int AverageReactionMs)
{
    public double Accuracy => TotalReviews == 0 ? 0 : (double)TotalCorrect / TotalReviews;
    public bool HasActivity => TotalReviews > 0;
}

/// <summary>Gelernt-/offen-Zahlen einer Tier-Stufe.</summary>
public sealed record TierStat(Tier Tier, int Total, int Learned, int Due)
{
    public int Open => Math.Max(0, Total - Learned);
    public double LearnedRatio => Total == 0 ? 0 : (double)Learned / Total;
    public string TierLabel => $"{Tier}-Tier";
    public string TierShort => Tier.ToString();
    public string DetailText => $"{Learned} von {Total} gelernt · {Due} fällig";
}

/// <summary>Ein Tag in der Aktivitäts-Heatmap.</summary>
public sealed record HeatmapDay(DateOnly Day, int Xp, int Reviews)
{
    /// <summary>0 = keine Aktivität, 1-4 = Intensität.</summary>
    public int Level => Xp <= 0 ? 0 : Xp < 20 ? 1 : Xp < 50 ? 2 : Xp < 100 ? 3 : 4;
}

/// <summary>Eine abgeschlossene Session für die Wochenbestenliste.</summary>
public sealed record SessionEntry(DateTime StartedUtc, string Mode, int Total, int Correct, int Xp)
{
    public double Accuracy => Total == 0 ? 0 : (double)Correct / Total;
    public string AccuracyText => Accuracy.ToString("P0");
    public string XpText => $"{Xp} XP";
    public string DateText => StartedUtc.ToLocalTime().ToString("dd.MM. HH:mm");
    public string ModeText => Mode switch
    {
        "Quiz" => "Quiz",
        "Drill" => "Drill",
        "Daily" => "Tagesherausforderung",
        "Review" => "Wiederholung",
        _ => "Lernkarten"
    };
}
