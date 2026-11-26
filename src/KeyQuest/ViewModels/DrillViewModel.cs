using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KeyQuest.Core.Data;
using KeyQuest.Core.Localization;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using KeyQuest.Core.Services;
using Microsoft.UI.Xaml;

namespace KeyQuest.ViewModels;

public partial class DrillViewModel : ObservableObject, IDisposable
{
    private readonly ShortcutRepository _shortcuts;
    private readonly ProgressRepository _progress;
    private readonly GamificationService _gamification;
    private readonly SettingsService _settings;
    private readonly FeedbackService _feedback;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly List<ShortcutItem> _queue = new();
    private readonly Stopwatch _reaction = new();

    private ShortcutItem? _current;
    private int _index;
    private int _levelBefore;
    private DateTime _startedUtc;
    private int _generation;
    private bool _resolving;
    private bool _disposed;

    public const int RoundSeconds = 60;

    public DrillViewModel(
        ShortcutRepository shortcuts,
        ProgressRepository progress,
        GamificationService gamification,
        SettingsService settings,
        FeedbackService feedback)
    {
        _shortcuts = shortcuts;
        _progress = progress;
        _gamification = gamification;
        _settings = settings;
        _feedback = feedback;
        _timer.Tick += OnTick;
    }

    [ObservableProperty] private string headerTitle = "Drill";
    [ObservableProperty] private string currentKeys = string.Empty;
    [ObservableProperty] private string currentDescription = string.Empty;
    [ObservableProperty] private string currentMeta = string.Empty;
    [ObservableProperty] private string pressedKeysText = "…";
    [ObservableProperty] private int remainingSeconds = RoundSeconds;
    [ObservableProperty] private string timerText = "01:00";
    [ObservableProperty] private double timerProgress = 1;
    [ObservableProperty] private string feedbackText = string.Empty;
    [ObservableProperty] private bool feedbackIsCorrect;
    [ObservableProperty] private bool hasFeedback;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CorrectCountText))]
    private int correctCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WrongCountText))]
    private int wrongCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(XpEarnedText))]
    private int xpEarned;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StreakText))]
    private int currentStreak;

    public string CorrectCountText => CorrectCount.ToString();
    public string WrongCountText => WrongCount.ToString();
    public string XpEarnedText => XpEarned.ToString();
    public string StreakText => CurrentStreak.ToString();
    [ObservableProperty] private bool isRunning;
    [ObservableProperty] private bool isFinished;
    [ObservableProperty] private bool isEmpty;
    [ObservableProperty] private int skippedCount;
    [ObservableProperty] private bool hasSkipped;
    [ObservableProperty] private string skippedText = string.Empty;
    [ObservableProperty] private string progressText = "0 / 0";
    [ObservableProperty] private string summaryText = string.Empty;
    [ObservableProperty] private bool isLevelUp;
    [ObservableProperty] private string levelUpText = string.Empty;
    [ObservableProperty] private bool hasNewBadges;
    [ObservableProperty] private string newBadgesText = string.Empty;

    public void Start()
    {
        _timer.Stop();
        _generation++;
        _resolving = false;
        _queue.Clear();
        _current = null;
        _index = 0;

        CorrectCount = 0;
        WrongCount = 0;
        XpEarned = 0;
        CurrentStreak = 0;
        IsFinished = false;
        IsEmpty = false;
        IsRunning = false;
        HasFeedback = false;
        IsLevelUp = false;
        HasNewBadges = false;
        LevelUpText = string.Empty;
        NewBadgesText = string.Empty;
        SummaryText = string.Empty;
        PressedKeysText = "…";
        RemainingSeconds = RoundSeconds;
        UpdateTimer();

        var all = _shortcuts.GetAll();
        var drillable = all.Where(item => item.IsDrillable).ToList();
        SkippedCount = all.Count - drillable.Count;
        HasSkipped = SkippedCount > 0;
        SkippedText = Loc.F(
            $"{SkippedCount} Systemkürzel werden im Drill übersprungen (Win-Taste, Alt+F4, Task-Manager), damit Windows nichts Ungewolltes ausführt.",
            $"{SkippedCount} system shortcuts are skipped in the drill (Windows key, Alt+F4, Task Manager) so Windows does not trigger unintended actions.");

        var tier = _settings.Current.DefaultTierValue;
        _queue.AddRange(SessionPlanner.ForTier(drillable, tier, 15));
        HeaderTitle = $"Drill · {tier}-Tier";
        ProgressText = $"0 / {_queue.Count}";

        _startedUtc = DateTime.UtcNow;
        _levelBefore = _gamification.GetLevel().Level;

        if (_queue.Count == 0)
        {
            IsEmpty = true;
            SummaryText = Loc.T("Keine drillbaren Kürzel gefunden.", "No drillable shortcuts found.");
            return;
        }

        ShowCurrent();
        IsRunning = true;
        _timer.Start();
    }

    private void ShowCurrent()
    {
        _current = _queue[_index];
        CurrentKeys = _current.Keys;
        CurrentDescription = _current.DisplayDescription;
        CurrentMeta = $"{_current.CategoryAndWindows} · {_current.TierLabel}-Tier";
        PressedKeysText = "…";
        HasFeedback = false;
        FeedbackText = string.Empty;
        ProgressText = $"{Math.Min(_index + 1, _queue.Count)} / {_queue.Count}";
        _reaction.Restart();
    }

    public void UpdatePressed(ChordModifiers modifiers)
    {
        if (!IsRunning || IsFinished)
        {
            return;
        }

        PressedKeysText = KeyFormatter.FormatPressed(modifiers, DrillKey.None);
    }

    public void HandleKey(DrillKey key, ChordModifiers modifiers)
    {
        if (!IsRunning || IsFinished || _resolving || _current is null)
        {
            return;
        }

        PressedKeysText = KeyFormatter.FormatPressed(modifiers, key);

        if (key == DrillKey.None)
        {
            return;
        }

        if (!KeyChord.TryParse(_current.Keys, out var expected))
        {
            return;
        }

        if (DrillPolicy.Matches(expected, modifiers, key))
        {
            RegisterCorrect();
        }
        else
        {
            RegisterWrong();
        }
    }

    private void RegisterCorrect()
    {
        if (_current is null)
        {
            return;
        }

        var reactionMs = (int)_reaction.ElapsedMilliseconds;
        var result = _progress.RecordAnswer(_current.Id, true, SessionModes.Drill, reactionMs);

        XpEarned += result.XpEarned;
        CorrectCount++;
        CurrentStreak++;
        FeedbackText = Loc.F($"Richtig  +{result.XpEarned} XP", $"Correct  +{result.XpEarned} XP");
        FeedbackIsCorrect = true;
        HasFeedback = true;
        _feedback.Correct();

        _ = AdvanceAsync(600);
    }

    private void RegisterWrong()
    {
        if (_current is null)
        {
            return;
        }

        _progress.RecordAnswer(_current.Id, false, SessionModes.Drill, (int)_reaction.ElapsedMilliseconds);
        WrongCount++;
        CurrentStreak = 0;
        FeedbackText = Loc.F(
            $"Falsch – richtig wäre: {KeyFormatter.Format(_current.Keys)}",
            $"Wrong – correct answer: {KeyFormatter.Format(_current.Keys)}");
        FeedbackIsCorrect = false;
        HasFeedback = true;
        _feedback.Wrong();

        _ = AdvanceAsync(1300);
    }

    [RelayCommand]
    private void Skip() => RegisterWrong();

    private async Task AdvanceAsync(int delayMs)
    {
        _resolving = true;
        var generation = _generation;
        await Task.Delay(delayMs);

        if (generation != _generation || IsFinished)
        {
            return;
        }

        _resolving = false;
        _index++;

        if (_index >= _queue.Count)
        {
            Finish();
            return;
        }

        ShowCurrent();
    }

    private void OnTick(object? sender, object e)
    {
        if (!IsRunning || IsFinished)
        {
            return;
        }

        RemainingSeconds = Math.Max(0, RemainingSeconds - 1);
        UpdateTimer();

        if (RemainingSeconds <= 0)
        {
            Finish();
        }
    }

    private void UpdateTimer()
    {
        TimerText = TimeSpan.FromSeconds(RemainingSeconds).ToString(@"mm\:ss");
        TimerProgress = RemainingSeconds / (double)RoundSeconds;
    }

    private void Finish()
    {
        _timer.Stop();
        IsRunning = false;
        _generation++;
        _resolving = false;

        var total = CorrectCount + WrongCount;

        if (total > 0)
        {
            var celebration = _gamification.CompleteSession(
                SessionModes.Drill,
                _startedUtc,
                total,
                CorrectCount,
                XpEarned,
                _levelBefore,
                addDailyBonus: false);

            if (celebration.LeveledUp)
            {
                IsLevelUp = true;
                LevelUpText = Loc.F($"Level {celebration.Level} erreicht!",
                    $"Reached level {celebration.Level}!");
                _feedback.LevelUp();
            }
            else if (celebration.NewBadges.Count > 0)
            {
                _feedback.Celebrate();
            }

            if (celebration.NewBadges.Count > 0)
            {
                HasNewBadges = true;
                NewBadgesText = Loc.T("Neue Badges: ", "New badges: ") +
                                 string.Join(", ", celebration.NewBadges.Select(b => b.Title));
            }
        }

        IsFinished = true;
        HasFeedback = false;
        TimerProgress = 0;
        SummaryText = Loc.F(
            $"{CorrectCount} richtig · {WrongCount} falsch · {XpEarned} XP",
            $"{CorrectCount} correct · {WrongCount} wrong · {XpEarned} XP");
    }

    [RelayCommand]
    private void Restart() => Start();

    [RelayCommand]
    private void Back() => NavigationService.Go(Route.Learn);

    public void Stop()
    {
        _timer.Stop();
        IsRunning = false;
        _generation++;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _timer.Stop();
        _timer.Tick -= OnTick;
        _generation++;
    }
}
