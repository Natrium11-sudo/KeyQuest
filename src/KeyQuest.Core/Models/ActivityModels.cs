using KeyQuest.Core.Logic;

namespace KeyQuest.Core.Models;

/// <summary>Eine Zeile aus <c>DailyStats</c> (lokaler Kalendertag).</summary>
public sealed record DailyStatRow(
    DateOnly Day,
    int Xp,
    int Total,
    int Correct,
    int Drills,
    int ReactionMsSum,
    int ReactionSamples);

/// <summary>Modusnamen, die in der Datenbank gespeichert werden.</summary>
public static class SessionModes
{
    public const string Flashcards = "Flashcards";
    public const string Quiz = "Quiz";
    public const string Drill = "Drill";
    public const string Review = "Review";
    public const string Daily = "Daily";
}

/// <summary>Ergebnis einer abgeschlossenen Session für Level-Up und Badges.</summary>
public sealed record CelebrationResult(bool LeveledUp, int Level, IReadOnlyList<BadgeDefinition> NewBadges);

/// <summary>Ergebnis einer einzelnen Antwort (XP inklusive Drill-Zeitbonus).</summary>
public sealed record AnswerResult(int XpEarned, ShortcutProgress Progress, bool NewlyMastered);
