using KeyQuest.Core.Data;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;

namespace KeyQuest.Core.Services;

/// <summary>Zentrale Gamification: Level, Badges und Session-Abschluss.</summary>
public sealed class GamificationService
{
    private readonly ProgressRepository _progress;
    private readonly SettingsService _settings;

    public GamificationService(ProgressRepository progress, SettingsService settings)
    {
        _progress = progress;
        _settings = settings;
    }

    public ProgressSummary GetSummary() => _progress.GetSummary();

    public LevelInfo GetLevel() => Levels.ForXp(_progress.GetTotalXp());

    public IReadOnlyList<BadgeProgress> GetBadges()
    {
        var summary = _progress.GetSummary();
        return BadgeEngine.BuildProgress(summary, _progress.GetUnlockedBadges());
    }

    public int GetDailyGoalXp() => _settings.Current.DailyGoalXp;

    /// <summary>
    /// Schließt eine Session ab: optional Tages-Challenge-Bonus, Session-Eintrag,
    /// Badge-Prüfung und Level-Vergleich.
    /// </summary>
    public CelebrationResult CompleteSession(
        string mode,
        DateTime startedUtc,
        int total,
        int correct,
        int xp,
        int levelBefore,
        bool addDailyBonus)
    {
        var bonus = addDailyBonus ? XpRules.DailyChallengeBonus : 0;
        if (bonus > 0)
        {
            _progress.AddBonusXp(bonus);
        }

        _progress.SaveSession(mode, startedUtc, DateTime.UtcNow, total, correct, xp + bonus);

        var summary = _progress.GetSummary();
        var unlocked = _progress.GetUnlockedBadges();
        var newIds = BadgeEngine.EvaluateNew(summary, unlocked.Keys.ToList());

        foreach (var id in newIds)
        {
            _progress.UnlockBadge(id);
        }

        var level = Levels.ForXp(summary.TotalXp);
        var badges = newIds
            .Select(BadgeCatalog.ById)
            .Where(definition => definition is not null)
            .Cast<BadgeDefinition>()
            .ToList();

        return new CelebrationResult(level.Level > levelBefore, level.Level, badges);
    }
}
