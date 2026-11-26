using KeyQuest.Core.Data;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using Xunit;

namespace KeyQuest.Core.Tests;

public sealed class KeyChordTests
{
    [Theory]
    [InlineData("Strg+Umschalt+Esc")]
    [InlineData("umschalt+strg+escape")]
    [InlineData("CTRL + SHIFT + ESC")]
    [InlineData("  Shift + Ctrl + Esc  ")]
    public void ModifierOrderAndCaseAreIgnored(string text)
    {
        var chord = KeyChord.Parse(text);

        Assert.Equal(ChordModifiers.Ctrl | ChordModifiers.Shift, chord.Modifiers);
        Assert.Equal(DrillKey.Escape, chord.Key);
        Assert.Equal("ctrl+shift+escape", chord.Normalized);
    }

    [Fact]
    public void GermanFormattingUsesGermanNames() =>
        Assert.Equal("Strg + Umschalt + Esc", KeyFormatter.Format("umschalt+strg+esc", false));

    [Fact]
    public void EnglishFormattingIsOptional() =>
        Assert.Equal("Ctrl + Shift + Esc", KeyFormatter.Format("strg+umschalt+esc", true));

    [Fact]
    public void SpecialKeysAreParsed()
    {
        Assert.Equal(DrillKey.Period, KeyChord.Parse("Win+Punkt").Key);
        Assert.Equal(DrillKey.Left, KeyChord.Parse("Win+Pfeil links").Key);
        Assert.Equal(DrillKey.Home, KeyChord.Parse("Alt+Pos1").Key);
        Assert.Equal(DrillKey.Apps, KeyChord.Parse("Menü").Key);
    }

    [Fact]
    public void TwoMainKeysAreRejected() => Assert.False(KeyChord.TryParse("Strg+C+V", out _));

    [Theory]
    [InlineData("Win+L")]
    [InlineData("Win+E")]
    [InlineData("Alt+F4")]
    [InlineData("Alt+Tab")]
    [InlineData("Strg+Umschalt+Esc")]
    public void UnsafeSystemChordsAreNotDrillable(string keys) => Assert.False(DrillPolicy.IsDrillable(keys));

    [Theory]
    [InlineData("Strg+C")]
    [InlineData("Strg+S")]
    [InlineData("Strg+F")]
    [InlineData("Umschalt+Entf")]
    public void NormalChordsAreDrillable(string keys) => Assert.True(DrillPolicy.IsDrillable(keys));
}

public sealed class ScoringTests
{
    [Fact]
    public void FormulaUsesTheConfiguredWeights() =>
        Assert.Equal(4.6, Scoring.WeightedScore(5, 4, 5, 2));

    [Fact]
    public void ScoreIsRoundedToTwoDecimals() =>
        Assert.Equal(3.8, Scoring.WeightedScore(4, 3, 4, 1));

    [Theory]
    [InlineData(4.50, Tier.S)]
    [InlineData(4.49, Tier.A)]
    [InlineData(3.80, Tier.A)]
    [InlineData(3.79, Tier.B)]
    [InlineData(3.00, Tier.B)]
    [InlineData(2.99, Tier.C)]
    public void TierThresholdsMatchSpecification(double score, Tier expected) =>
        Assert.Equal(expected, Scoring.TierFor(score));

    [Theory]
    [InlineData(Tier.S, 20)]
    [InlineData(Tier.A, 15)]
    [InlineData(Tier.B, 10)]
    [InlineData(Tier.C, 5)]
    public void XpPerTierMatchesSpecification(Tier tier, int expected) =>
        Assert.Equal(expected, Scoring.XpFor(tier));

    [Fact]
    public void DrillBonusIsCappedAtTen() => Assert.Equal(10, XpRules.DrillTimeBonus(0));

    [Fact]
    public void DrillBonusEndsAtFourSeconds()
    {
        Assert.Equal(0, XpRules.DrillTimeBonus(4000));
        Assert.Equal(0, XpRules.DrillTimeBonus(9000));
    }
}

public sealed class SpacedRepetitionTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CorrectAnswersBuildIntervalsAndMastery()
    {
        var state = ShortcutProgress.CreateNew(1, Now);

        state = SpacedRepetition.Apply(state, true, Now);
        Assert.Equal(1, state.Repetitions);
        Assert.Equal(1, state.IntervalDays);
        Assert.Equal(Now.AddDays(1), state.DueUtc);

        state = SpacedRepetition.Apply(state, true, Now);
        Assert.Equal(2, state.Repetitions);
        Assert.Equal(3, state.IntervalDays);

        state = SpacedRepetition.Apply(state, true, Now);
        Assert.True(state.IntervalDays >= 4);

        state = SpacedRepetition.Apply(state, true, Now);
        Assert.Equal(4, state.Repetitions);
        Assert.True(state.Mastered);
    }

    [Fact]
    public void WrongAnswerResetsRepetitionsAndMastery()
    {
        var state = ShortcutProgress.CreateNew(1, Now);
        for (var i = 0; i < 4; i++)
        {
            state = SpacedRepetition.Apply(state, true, Now);
        }

        var wrong = SpacedRepetition.Apply(state, false, Now);

        Assert.False(wrong.Mastered);
        Assert.Equal(0, wrong.Repetitions);
        Assert.Equal(1, wrong.IntervalDays);
        Assert.Equal(1, wrong.WrongCount);
        Assert.Equal(4, wrong.CorrectCount);
    }
}

public sealed class LevelTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(99, 1)]
    [InlineData(100, 2)]
    [InlineData(249, 2)]
    [InlineData(250, 3)]
    [InlineData(450, 4)]
    public void LevelCurveUsesIncreasingThresholds(int xp, int expectedLevel) =>
        Assert.Equal(expectedLevel, Levels.ForXp(xp).Level);
}

public sealed class SeedTests
{
    private static readonly string[] SpecSTier =
    {
        "Win+L", "Strg+C", "Strg+V", "Strg+X", "Strg+Z", "Strg+Y", "Strg+S", "Alt+Tab",
        "Strg+Umschalt+Esc", "Win+D", "Strg+F", "Alt+F4", "Win+E", "Strg+A", "Strg+W",
        "Win+R", "Esc"
    };

    private static readonly string[] SpecATier =
    {
        "Win+V", "Win+Umschalt+S", "Win+Punkt", "Win+Z", "Strg+Umschalt+T",
        "Strg+Umschalt+N", "Alt+Leertaste", "Win+I"
    };

    [Fact]
    public void CatalogContainsAboutOneHundredTwentyShortcuts() =>
        Assert.InRange(SeedData.Shortcuts.Count, 120, 140);

    [Fact]
    public void EveryShortcutParsesAndIsUnique()
    {
        var normalized = SeedData.Shortcuts
            .Select(seed => KeyChord.Parse(seed.Keys).Normalized)
            .ToList();

        Assert.Equal(normalized.Count, normalized.Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(SpecSEntries))]
    public void SpecSShortcutsAreSTier(string keys) => AssertTier(keys, Tier.S);

    [Theory]
    [MemberData(nameof(SpecAEntries))]
    public void SpecAShortcutsAreATier(string keys) => AssertTier(keys, Tier.A);

    public static IEnumerable<object[]> SpecSEntries() => SpecSTier.Select(keys => new object[] { keys });

    public static IEnumerable<object[]> SpecAEntries() => SpecATier.Select(keys => new object[] { keys });

    [Fact]
    public void AllSevenCategoriesExist()
    {
        var categories = SeedData.Shortcuts.Select(seed => seed.Category).Distinct().ToList();

        Assert.Equal(7, categories.Count);
        Assert.Contains("Navigation", categories);
        Assert.Contains("Fenster & Snap", categories);
        Assert.Contains("Explorer/Dateien", categories);
        Assert.Contains("Text & Bearbeitung", categories);
        Assert.Contains("System & Power-User", categories);
        Assert.Contains("Browser", categories);
        Assert.Contains("Virtuelle Desktops", categories);
    }

    private static void AssertTier(string keys, Tier expected)
    {
        var seed = Assert.Single(SeedData.Shortcuts.Where(item => item.Keys == keys));
        var score = Scoring.WeightedScore(seed.Importance, seed.Frequency, seed.TimeSaving, seed.Difficulty);

        Assert.Equal(expected, Scoring.TierFor(score));
    }
}

public sealed class SessionPlannerTests
{
    private static List<ShortcutItem> Items() => SeedData.Shortcuts
        .Select((seed, index) => new ShortcutItem
        {
            Id = index + 1,
            Keys = seed.Keys,
            Category = seed.Category,
            Description = seed.Description,
            Importance = seed.Importance,
            Frequency = seed.Frequency,
            TimeSaving = seed.TimeSaving,
            Difficulty = seed.Difficulty,
            WindowsVersion = seed.WindowsVersion,
            Tags = seed.Tags
        })
        .ToList();

    [Fact]
    public void DailyChallengeIsStableForTheSameDay()
    {
        var day = new DateOnly(2026, 11, 26);
        var first = SessionPlanner.Daily(Items(), day, 5).Select(item => item.Id).ToList();
        var second = SessionPlanner.Daily(Items(), day, 5).Select(item => item.Id).ToList();

        Assert.Equal(5, first.Count);
        Assert.Equal(first, second);
    }

    [Fact]
    public void TierSessionFillsRequestedCount()
    {
        var session = SessionPlanner.ForTier(Items(), Tier.S, 10);
        Assert.Equal(10, session.Count);
    }

    [Fact]
    public void QuizHasFourOptionsAndExactlyOneCorrect()
    {
        var items = Items();
        var question = items.First(item => item.Keys == "Strg+C");
        var options = SessionPlanner.BuildQuizOptions(question, items);

        Assert.Equal(4, options.Count);
        Assert.Single(options.Where(option => option.IsCorrect));
        Assert.Contains(options, option => option.Text == question.Description && option.IsCorrect);
    }
}

public sealed class BadgeTests
{
    [Fact]
    public void TenCorrectAnswersUnlockFirstTen()
    {
        var summary = new ProgressSummary(
            TotalReviews: 10,
            TotalCorrect: 10,
            TotalDrills: 0,
            CurrentStreak: 0,
            HasPerfectRound: false,
            LearnedAtNight: false,
            SShortcuts: 17,
            SMastered: 0,
            TotalXp: 200,
            DueCount: 0,
            MasteredCount: 0,
            ShortcutCount: 129,
            AverageReactionMs: 0);

        var unlocked = BadgeEngine.EvaluateNew(summary, Array.Empty<string>());

        Assert.Contains(BadgeCatalog.FirstTen.Id, unlocked);
        Assert.DoesNotContain(BadgeCatalog.STierMastered.Id, unlocked);
    }

    [Fact]
    public void AlreadyUnlockedBadgesAreNotOfferedAgain()
    {
        var summary = new ProgressSummary(10, 10, 0, 0, false, false, 17, 0, 200, 0, 0, 129, 0);
        var unlocked = BadgeEngine.EvaluateNew(summary, new[] { BadgeCatalog.FirstTen.Id });

        Assert.DoesNotContain(BadgeCatalog.FirstTen.Id, unlocked);
    }
}
