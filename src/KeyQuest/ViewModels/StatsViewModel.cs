using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using KeyQuest.Core.Data;
using KeyQuest.Core.Localization;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using KeyQuest.Core.Services;

namespace KeyQuest.ViewModels;

public partial class StatsViewModel : ObservableObject
{
    private readonly ProgressRepository _progress;
    private readonly GamificationService _gamification;

    public StatsViewModel(ProgressRepository progress, GamificationService gamification)
    {
        _progress = progress;
        _gamification = gamification;
    }

    public ObservableCollection<TierStat> TierStats { get; } = new();
    public ObservableCollection<BadgeProgress> Badges { get; } = new();
    public ObservableCollection<SessionEntry> Leaderboard { get; } = new();
    public IReadOnlyList<HeatmapDay> HeatmapDays { get; private set; } = Array.Empty<HeatmapDay>();

    [ObservableProperty] private string accuracyText = "0 %";
    [ObservableProperty] private double accuracyValue;
    [ObservableProperty] private string reactionText = "–";
    [ObservableProperty] private string reviewsText = "0";
    [ObservableProperty] private string streakText = Loc.T("0 Tage", "0 days");
    [ObservableProperty] private string xpText = "0";
    [ObservableProperty] private string levelText = "Level 1";
    [ObservableProperty] private double levelProgress;
    [ObservableProperty] private string masteredText = "0";
    [ObservableProperty] private string dueText = "0";
    [ObservableProperty] private string heatmapSubtitle = string.Empty;
    [ObservableProperty] private bool hasLeaderboard;
    [ObservableProperty] private bool hasActivity;

    public void Load()
    {
        var summary = _progress.GetSummary();
        var level = Levels.ForXp(summary.TotalXp);

        AccuracyText = summary.TotalReviews == 0 ? "–" : summary.Accuracy.ToString("P0");
        AccuracyValue = summary.Accuracy;
        ReactionText = summary.AverageReactionMs <= 0 ? "–" : $"{summary.AverageReactionMs / 1000.0:0.0} s";
        ReviewsText = summary.TotalReviews.ToString("N0");
        StreakText = summary.CurrentStreak == 1
            ? Loc.T("1 Tag", "1 day")
            : Loc.F($"{summary.CurrentStreak} Tage", $"{summary.CurrentStreak} days");
        XpText = summary.TotalXp.ToString("N0");
        LevelText = $"Level {level.Level} · {level.Title}";
        LevelProgress = level.Progress;
        MasteredText = summary.MasteredCount.ToString("N0");
        DueText = summary.DueCount.ToString("N0");
        HasActivity = summary.TotalReviews > 0;

        TierStats.Clear();
        foreach (var stat in _progress.GetTierStats())
        {
            TierStats.Add(stat);
        }

        Badges.Clear();
        foreach (var badge in _gamification.GetBadges()
                     .OrderByDescending(badge => badge.IsUnlocked)
                     .ThenByDescending(badge => badge.Progress))
        {
            Badges.Add(badge);
        }

        Leaderboard.Clear();
        foreach (var session in _progress.GetWeeklySessions())
        {
            Leaderboard.Add(session);
        }

        HasLeaderboard = Leaderboard.Count > 0;

        HeatmapDays = _progress.GetHeatmap(DateOnly.FromDateTime(DateTime.Now), 84);
        var active = HeatmapDays.Count(day => day.Xp > 0);
        HeatmapSubtitle = Loc.F(
            $"{active} aktive Tage in den letzten 12 Wochen",
            $"{active} active days in the last 12 weeks");
    }
}
