using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KeyQuest.Core.Data;
using KeyQuest.Core.Localization;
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

    [ObservableProperty] private string greeting = Loc.T("Willkommen", "Welcome");
    [ObservableProperty] private string personaText = string.Empty;
    [ObservableProperty] private int todayXp;
    [ObservableProperty] private int dailyGoal = 50;
    [ObservableProperty] private double goalProgress;
    [ObservableProperty] private string goalText = "0 / 50 XP";
    [ObservableProperty] private bool goalReached;
    [ObservableProperty] private int streakDays;
    [ObservableProperty] private string streakText = Loc.T("0 Tage", "0 days");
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
    [ObservableProperty] private string masteredText = Loc.T("0 gemeistert", "0 mastered");
    [ObservableProperty] private string totalCountText = "0";
    [ObservableProperty] private string xpTotalText = "0";
    [ObservableProperty] private int weekXp;
    [ObservableProperty] private string weekXpText = "0 XP";
    [ObservableProperty] private string recommendedTitle = string.Empty;
    [ObservableProperty] private string recommendedSubtitle = string.Empty;
    [ObservableProperty] private string recommendedKeys = string.Empty;
    [ObservableProperty] private string recommendedAction = Loc.T("Jetzt lernen", "Learn now");
    [ObservableProperty] private Route recommendedRoute = Route.Cards;
    [ObservableProperty] private string recommendedParameter = "flash";
    [ObservableProperty] private bool dailyChallengeDone;
    [ObservableProperty] private string dailyChallengeText = Loc.T("5 Kürzel · +25 XP Bonus", "5 shortcuts · +25 XP bonus");
    [ObservableProperty] private bool canStartDailyChallenge = true;
    [ObservableProperty] private bool hasNextBadges;

    public void Load()
    {
        var all = _shortcuts.GetAll();
        var summary = _progress.GetSummary();
        var levelInfo = Levels.ForXp(summary.TotalXp);

        Greeting = DateTime.Now.Hour switch
        {
            < 11 => Loc.T("Guten Morgen", "Good morning"),
            < 18 => Loc.T("Guten Tag", "Good afternoon"),
            _ => Loc.T("Guten Abend", "Good evening")
        };

        PersonaText = Loc.F($"Startliste: {_settings.Current.PersonaTitle}",
            $"Starter list: {_settings.Current.PersonaTitle}");

        TodayXp = _progress.GetTodayXp();
        DailyGoal = Math.Max(AppSettings.MinDailyGoalXp, _settings.Current.DailyGoalXp);
        GoalProgress = Math.Min(1.0, (double)TodayXp / DailyGoal);
        GoalText = $"{TodayXp} / {DailyGoal} XP";
        GoalReached = TodayXp >= DailyGoal;

        StreakDays = summary.CurrentStreak;
        StreakText = summary.CurrentStreak == 1
            ? Loc.T("1 Tag", "1 day")
            : Loc.F($"{summary.CurrentStreak} Tage", $"{summary.CurrentStreak} days");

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
        MasteredText = Loc.F($"{summary.MasteredCount} gemeistert", $"{summary.MasteredCount} mastered");
        TotalCountText = summary.ShortcutCount.ToString("N0");
        XpTotalText = summary.TotalXp.ToString("N0");

        var due = SessionPlanner.Due(all, 1).FirstOrDefault();
        if (due is not null)
        {
            RecommendedTitle = due.DisplayDescription;
            RecommendedKeys = due.Keys;
            RecommendedSubtitle = Loc.F(
                $"Fällig · {due.DisplayCategory} · {due.TierLabel}-Tier",
                $"Due · {due.DisplayCategory} · {due.TierLabel}-Tier");
            RecommendedAction = Loc.T("Jetzt wiederholen", "Review now");
            RecommendedRoute = Route.Cards;
            RecommendedParameter = "review";
        }
        else
        {
            var rec = SessionPlanner.Recommended(all, _settings.Current.Persona, 1).FirstOrDefault()
                      ?? all.FirstOrDefault();

            if (rec is not null)
            {
                RecommendedTitle = rec.DisplayDescription;
                RecommendedKeys = rec.Keys;
                RecommendedSubtitle = $"{rec.TierLabel}-Tier · {rec.DisplayCategory}";
                RecommendedAction = Loc.T("Karteikarten starten", "Start flashcards");
                RecommendedRoute = Route.Cards;
                RecommendedParameter = "flash";
            }
        }

        BuildWeek();
        BuildBadges();

        DailyChallengeDone = _progress.HasDailyChallengeSuccess(DateTime.Today);
        CanStartDailyChallenge = !DailyChallengeDone;
        DailyChallengeText = DailyChallengeDone
            ? Loc.T("Heute erledigt · +25 XP", "Done today · +25 XP")
            : Loc.T("5 Kürzel · +25 XP Bonus", "5 shortcuts · +25 XP bonus");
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
        DayOfWeek.Monday => Loc.T("Mo", "Mon"),
        DayOfWeek.Tuesday => Loc.T("Di", "Tue"),
        DayOfWeek.Wednesday => Loc.T("Mi", "Wed"),
        DayOfWeek.Thursday => Loc.T("Do", "Thu"),
        DayOfWeek.Friday => Loc.T("Fr", "Fri"),
        DayOfWeek.Saturday => Loc.T("Sa", "Sat"),
        _ => Loc.T("So", "Sun")
    };

    [RelayCommand]
    private void ContinueLearning() => NavigationService.Go(RecommendedRoute, RecommendedParameter);

    [RelayCommand]
    private void StartDailyChallenge() => NavigationService.Go(Route.Quiz, "daily");

    [RelayCommand]
    private void OpenLibrary() => NavigationService.Go(Route.Library);
}
