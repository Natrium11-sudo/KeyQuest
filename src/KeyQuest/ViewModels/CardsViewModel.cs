using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KeyQuest.Core.Data;
using KeyQuest.Core.Localization;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using KeyQuest.Core.Services;
using static KeyQuest.Core.Models.SessionModes;

namespace KeyQuest.ViewModels;

public partial class CardsViewModel : ObservableObject
{
    private readonly ShortcutRepository _shortcuts;
    private readonly ProgressRepository _progress;
    private readonly GamificationService _gamification;
    private readonly SettingsService _settings;
    private readonly FeedbackService _feedback;

    private readonly List<ShortcutItem> _queue = new();
    private readonly Dictionary<int, int> _attempts = new();
    private ShortcutItem? _current;
    private string _mode = "flash";
    private int _index;
    private int _initialTotal;
    private DateTime _startedUtc;
    private int _levelBefore;

    public CardsViewModel(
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
    }

    [ObservableProperty] private string headerTitle = Loc.T("Lernkarten", "Flashcards");
    [ObservableProperty] private string headerSubtitle = string.Empty;
    [ObservableProperty] private string progressText = "0 / 0";
    [ObservableProperty] private double progressValue;
    [ObservableProperty] private bool isRevealed;
    [ObservableProperty] private bool isFinished;
    [ObservableProperty] private bool isEmpty;
    [ObservableProperty] private bool canAnswer;
    [ObservableProperty] private string currentKeys = string.Empty;
    [ObservableProperty] private string currentDescription = string.Empty;
    [ObservableProperty] private string currentMeta = string.Empty;
    [ObservableProperty] private string summaryText = string.Empty;
    [ObservableProperty] private bool isLevelUp;
    [ObservableProperty] private string levelUpText = string.Empty;
    [ObservableProperty] private bool hasNewBadges;
    [ObservableProperty] private string newBadgesText = string.Empty;
    [ObservableProperty] private int correctCount;
    [ObservableProperty] private int wrongCount;
    [ObservableProperty] private int xpEarned;

    public void Start(string mode)
    {
        _mode = string.Equals(mode, "review", StringComparison.OrdinalIgnoreCase) ? "review" : "flash";
        _queue.Clear();
        _attempts.Clear();
        _current = null;
        _index = 0;

        CorrectCount = 0;
        WrongCount = 0;
        XpEarned = 0;
        IsFinished = false;
        IsEmpty = false;
        IsRevealed = false;
        IsLevelUp = false;
        HasNewBadges = false;
        LevelUpText = string.Empty;
        NewBadgesText = string.Empty;
        SummaryText = string.Empty;
        ProgressValue = 0;

        var all = _shortcuts.GetAll();

        if (_mode == "review")
        {
            HeaderTitle = Loc.T("Wiederholung", "Review");
            HeaderSubtitle = Loc.T(
                "Fällige Kürzel zuerst – falsche Antworten kommen zurück.",
                "Due shortcuts first – wrong answers come back.");
            _queue.AddRange(SessionPlanner.Due(all, 15));
        }
        else
        {
            HeaderTitle = Loc.F($"Lernkarten · {_settings.Current.DefaultTier}-Tier",
                $"Flashcards · {_settings.Current.DefaultTier}-Tier");
            HeaderSubtitle = Loc.T(
                "Erst überlegen, dann aufdecken und ehrlich bewerten.",
                "Think first, then reveal and rate honestly.");
            _queue.AddRange(SessionPlanner.ForTier(all, _settings.Current.DefaultTierValue, 15));
        }

        _initialTotal = _queue.Count;
        _startedUtc = DateTime.UtcNow;
        _levelBefore = _gamification.GetLevel().Level;

        if (_queue.Count == 0)
        {
            IsEmpty = true;
            CanAnswer = false;
            CurrentKeys = string.Empty;
            CurrentDescription = string.Empty;
            CurrentMeta = string.Empty;
            ProgressText = "0 / 0";
            SummaryText = _mode == "review"
                ? Loc.T("Nichts fällig. Alles im grünen Bereich.",
                    "Nothing due. You are all caught up.")
                : Loc.T("Keine Kürzel verfügbar.", "No shortcuts available.");
            return;
        }

        ShowCurrent();
    }

    private void ShowCurrent()
    {
        _current = _queue[_index];
        CurrentKeys = _current.Keys;
        CurrentDescription = _current.DisplayDescription;
        CurrentMeta = $"{_current.CategoryAndWindows} · {_current.DueText}";
        IsRevealed = false;
        CanAnswer = true;

        var answered = CorrectCount + WrongCount;
        var shown = Math.Min(answered + 1, _initialTotal);
        ProgressText = $"{shown} / {_initialTotal}";
        ProgressValue = _initialTotal == 0 ? 0 : Math.Min(1.0, (double)answered / _initialTotal);
    }

    [RelayCommand]
    private void Reveal()
    {
        if (CanAnswer && !IsFinished)
        {
            IsRevealed = true;
        }
    }

    [RelayCommand]
    private void Known() => Answer(true);

    [RelayCommand]
    private void Unknown() => Answer(false);

    [RelayCommand]
    private void Restart() => Start(_mode);

    [RelayCommand]
    private void Back() => NavigationService.Go(Route.Learn);

    private void Answer(bool correct)
    {
        if (_current is null || IsFinished || IsEmpty || !IsRevealed)
        {
            return;
        }

        var recordedMode = _mode == "review" ? Review : Flashcards;
        var result = _progress.RecordAnswer(_current.Id, correct, recordedMode, 0);
        XpEarned += result.XpEarned;

        if (correct)
        {
            CorrectCount++;
            _feedback.Correct();
        }
        else
        {
            WrongCount++;
            _feedback.Wrong();

            if (_mode == "review" && _attempts.GetValueOrDefault(_current.Id) < 2)
            {
                _attempts[_current.Id] = _attempts.GetValueOrDefault(_current.Id) + 1;
                _queue.Add(_current);
            }
        }

        _index++;
        if (_index >= _queue.Count)
        {
            Finish();
            return;
        }

        ShowCurrent();
    }

    private void Finish()
    {
        var total = CorrectCount + WrongCount;
        var mode = _mode == "review" ? Review : Flashcards;

        if (total > 0)
        {
            var celebration = _gamification.CompleteSession(
                mode, _startedUtc, total, CorrectCount, XpEarned, _levelBefore, addDailyBonus: false);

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
        IsRevealed = false;
        CanAnswer = false;
        ProgressValue = 1;
        SummaryText = Loc.F(
            $"{CorrectCount} von {total} richtig · {XpEarned} XP",
            $"{CorrectCount} of {total} correct · {XpEarned} XP");
    }
}
