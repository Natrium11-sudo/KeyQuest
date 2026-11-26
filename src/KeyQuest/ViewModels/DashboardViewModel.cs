using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KeyQuest.Core.Data;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using KeyQuest.Core.Services;

namespace KeyQuest.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly ShortcutRepository _shortcuts;
    private readonly ProgressRepository _progress;
    private readonly GamificationService _gamification;
    private readonly SettingsService _settings;

    public DashboardViewModel(
        ShortcutRepository shortcuts,
        ProgressRepository progress,
        GamificationService gamification,
        SettingsService settings)
    {
        _shortcuts = shortcuts;
        _progress = progress;
        _gamification = gamification;
        _settings = settings;
    }

    public ObservableCollection<DayBar> WeekBars { get; } = new();
    public ObservableCollection<BadgeProgress> NextBadges { get; } = new();

    [ObservableProperty] private string greeting = "Willkommen";
    [ObservableProperty] private string personaText = string.Empty;
    [ObservableProperty] private int todayXp;
    [ObservableProperty] private int dailyGoal = 50;
    [ObservableProperty] private double goalProgress;
    [ObservableProperty] private string goalText = "0 / 50 XP";
    [ObservableProperty] private bool goalReached;
    [ObservableProperty] private int streakDays;
    [ObservableProperty] private string streakText = "0 Tage";
    [ObservableProperty] private int level = 1;
    [ObservableProperty] private string levelTitle = string.Empty;
    [ObservableProperty] private double levelProgress;
    [ObservableProperty] private string levelText = string.Empty;
    [ObservableProperty] private int xpTotal;
    [ObservableProperty] private int dueCount;
    [ObservableProperty] private int masteredCount;
    [ObservableProperty] private int totalCount;
    [ObservableProperty] private string dueCountText = "0";
    [ObservableProperty] private string masteredCountText = "0";
    [ObservableProperty] private string masteredText = "0 gemeistert";
    [ObservableProperty] private string totalCountText = "0";
    [ObservableProperty] private string xpTotalText = "0";
    [ObservableProperty] private int weekXp;
    [ObservableProperty] private string weekXpText = "0 XP";
    [ObservableProperty] private string recommendedTitle = string.Empty;
    [ObservableProperty] private string recommendedSubtitle = string.Empty;
    [ObservableProperty] private string recommendedKeys = string.Empty;
    [ObservableProperty] private string recommendedAction = "Jetzt lernen";
    [ObservableProperty] private Route recommendedRoute = Route.Cards;
    [ObservableProperty] private string recommendedParameter = "flash";
    [ObservableProperty] private bool dailyChallengeDone;
    [ObservableProperty] private string dailyChallengeText = "5 Kürzel · +25 XP Bonus";
    [ObservableProperty] private bool canStartDailyChallenge = true;
    [ObservableProperty] private bool hasNextBadges;

    public void Load()
    {
        var all = _shortcuts.GetAll();
        var summary = _progress.GetSummary();
        var levelInfo = Levels.ForXp(summary.TotalXp);

        Greeting = DateTime.Now.Hour switch
        {
            < 11 => "Guten Morgen",
            < 18 => "Guten Tag",
            _ => "Guten Abend"
        };

        PersonaText = $"Startliste: {_settings.Current.PersonaTitle}";

        TodayXp = _progress.GetTodayXp();
        DailyGoal = Math.Max(AppSettings.MinDailyGoalXp, _settings.Current.DailyGoalXp);
        GoalProgress = Math.Min(1.0, (double)TodayXp / DailyGoal);
        GoalText = $"{TodayXp} / {DailyGoal} XP";
        GoalReached = TodayXp >= DailyGoal;

        StreakDays = summary.CurrentStreak;
        StreakText = summary.CurrentStreak == 1 ? "1 Tag" : $"{summary.CurrentStreak} Tage";

        Level = levelInfo.Level;
        LevelTitle = levelInfo.Title;
        LevelProgress = levelInfo.Progress;
        LevelText = $"Level {levelInfo.Level} · {levelInfo.Title}";
        XpTotal = summary.TotalXp;

        DueCount = summary.DueCount;
        MasteredCount = summary.MasteredCount;
        TotalCount = summary.ShortcutCount;
        DueCountText = summary.DueCount.ToString("N0");
        MasteredCountText = summary.MasteredCount.ToString("N0");
        MasteredText = $"{summary.MasteredCount} gemeistert";
        TotalCountText = summary.ShortcutCount.ToString("N0");
        XpTotalText = summary.TotalXp.ToString("N0");

        var due = SessionPlanner.Due(all, 1).FirstOrDefault();
        if (due is not null)
        {
            RecommendedTitle = due.Description;
            RecommendedKeys = due.Keys;
            RecommendedSubtitle = $"Fällig · {due.Category} · {due.TierLabel}-Tier";
            RecommendedAction = "Jetzt wiederholen";
            RecommendedRoute = Route.Cards;
            RecommendedParameter = "review";
        }
        else
        {
            var rec = SessionPlanner.Recommended(all, _settings.Current.Persona, 1).FirstOrDefault()
                      ?? all.FirstOrDefault();

            if (rec is not null)
            {
                RecommendedTitle = rec.Description;
                RecommendedKeys = rec.Keys;
                RecommendedSubtitle = $"{rec.TierLabel}-Tier · {rec.Category}";
                RecommendedAction = "Karteikarten starten";
                RecommendedRoute = Route.Cards;
                RecommendedParameter = "flash";
            }
        }

        BuildWeek();
        BuildBadges();

        DailyChallengeDone = _progress.HasDailyChallengeSuccess(DateTime.Today);
        CanStartDailyChallenge = !DailyChallengeDone;
        DailyChallengeText = DailyChallengeDone
            ? "Heute erledigt · +25 XP"
            : "5 Kürzel · +25 XP Bonus";
    }

    private void BuildWeek()
    {
        WeekBars.Clear();
        var today = DateOnly.FromDateTime(DateTime.Now);
        var start = today.AddDays(-6);
        var stats = _progress.GetDailyStats(start, today).ToDictionary(row => row.Day);
        var max = Math.Max(20, stats.Values.Select(row => row.Xp).DefaultIfEmpty(0).Max());

        WeekXp = stats.Values.Sum(row => row.Xp);
        WeekXpText = $"{WeekXp} XP";

        for (var day = start; day <= today; day = day.AddDays(1))
        {
            stats.TryGetValue(day, out var row);
            var xp = row?.Xp ?? 0;
            var height = 6 + 58.0 * xp / max;
            WeekBars.Add(new DayBar(WeekdayLabel(day.DayOfWeek), xp, height, day == today ? 1.0 : 0.55));
        }
    }

    private void BuildBadges()
    {
        NextBadges.Clear();
        foreach (var badge in _gamification.GetBadges()
                     .Where(badge => !badge.IsUnlocked)
                     .OrderByDescending(badge => badge.Progress)
                     .ThenBy(badge => badge.Title)
                     .Take(3))
        {
            NextBadges.Add(badge);
        }

        HasNextBadges = NextBadges.Count > 0;
    }

    private static string WeekdayLabel(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Mo",
        DayOfWeek.Tuesday => "Di",
        DayOfWeek.Wednesday => "Mi",
        DayOfWeek.Thursday => "Do",
        DayOfWeek.Friday => "Fr",
        DayOfWeek.Saturday => "Sa",
        _ => "So"
    };

    [RelayCommand]
    private void ContinueLearning() => NavigationService.Go(RecommendedRoute, RecommendedParameter);

    [RelayCommand]
    private void StartDailyChallenge() => NavigationService.Go(Route.Quiz, "daily");

    [RelayCommand]
    private void OpenLibrary() => NavigationService.Go(Route.Library);
}
