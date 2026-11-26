using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KeyQuest.Core.Data;
using KeyQuest.Core.Localization;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using KeyQuest.Core.Services;
using static KeyQuest.Core.Models.SessionModes;

namespace KeyQuest.ViewModels;

public partial class QuizViewModel : ObservableObject
{
    private readonly ShortcutRepository _shortcuts;
    private readonly ProgressRepository _progress;
    private readonly GamificationService _gamification;
    private readonly SettingsService _settings;
    private readonly FeedbackService _feedback;
    private readonly Stopwatch _watch = new();

    private List<ShortcutItem> _questions = new();
    private IReadOnlyList<ShortcutItem> _all = Array.Empty<ShortcutItem>();
    private ShortcutItem? _current;
    private int _index;
    private int _levelBefore;
    private DateTime _startedUtc;
    private bool _isDaily;
    private int _generation;

    public QuizViewModel(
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

    public ObservableCollection<QuizOption> Options { get; } = new();

    [ObservableProperty] private string headerTitle = "Quiz";
    [ObservableProperty] private string progressText = "0 / 0";
    [ObservableProperty] private double progressValue;
    [ObservableProperty] private string questionText = string.Empty;
    [ObservableProperty] private string questionCategory = string.Empty;
    [ObservableProperty] private int questionNumber;
    [ObservableProperty] private int totalQuestions;
    [ObservableProperty] private bool isAnswered;
    [ObservableProperty] private bool isFinished;
    [ObservableProperty] private string feedbackText = string.Empty;
    [ObservableProperty] private bool hasFeedback;
    [ObservableProperty] private int correctCount;
    [ObservableProperty] private int wrongCount;
    [ObservableProperty] private int xpEarned;
    [ObservableProperty] private string summaryText = string.Empty;
    [ObservableProperty] private bool isLevelUp;
    [ObservableProperty] private string levelUpText = string.Empty;
    [ObservableProperty] private bool hasNewBadges;
    [ObservableProperty] private string newBadgesText = string.Empty;

    public void Start(string? parameter)
    {
        _generation++;
        _isDaily = string.Equals(parameter, "daily", StringComparison.OrdinalIgnoreCase);

        _all = _shortcuts.GetAll();
        var tier = _settings.Current.DefaultTierValue;

        _questions = (_isDaily
                ? SessionPlanner.Daily(_all, DateOnly.FromDateTime(DateTime.Now), 5)
                : SessionPlanner.ForTier(_all, tier, 10))
            .ToList();

        _index = 0;
        CorrectCount = 0;
        WrongCount = 0;
        XpEarned = 0;
        IsFinished = false;
        IsAnswered = false;
        HasFeedback = false;
        IsLevelUp = false;
        HasNewBadges = false;
        LevelUpText = string.Empty;
        NewBadgesText = string.Empty;
        SummaryText = string.Empty;
        ProgressValue = 0;
        HeaderTitle = _isDaily
            ? Loc.T("Tagesherausforderung", "Daily challenge")
            : $"Quiz · {tier}-Tier";

        _startedUtc = DateTime.UtcNow;
        _levelBefore = _gamification.GetLevel().Level;

        if (_questions.Count == 0)
        {
            IsFinished = true;
            SummaryText = Loc.T("Keine Fragen verfügbar.", "No questions available.");
            return;
        }

        ShowQuestion();
    }

    private void ShowQuestion()
    {
        _current = _questions[_index];
        QuestionText = _current.Description;
        QuestionCategory = $"{_current.Category} · {_current.TierLabel}-Tier";
        QuestionNumber = _index + 1;
        TotalQuestions = _questions.Count;
        ProgressText = $"{QuestionNumber} / {TotalQuestions}";
        ProgressValue = (double)_index / _questions.Count;

        Options.Clear();
        foreach (var option in SessionPlanner.BuildQuizOptions(_current, _all))
        {
            Options.Add(new QuizOption(option.Keys, option.Text, option.IsCorrect));
        }

        IsAnswered = false;
        HasFeedback = false;
        FeedbackText = string.Empty;
        _watch.Restart();
    }

    public void Select(QuizOption option)
    {
        if (IsAnswered || IsFinished || _current is null)
        {
            return;
        }

        IsAnswered = true;
        var correct = option.IsCorrect;

        foreach (var candidate in Options)
        {
            candidate.Mark(candidate.IsCorrect, ReferenceEquals(candidate, option));
        }

        var reactionMs = (int)_watch.ElapsedMilliseconds;
        var result = _progress.RecordAnswer(
            _current.Id,
            correct,
            _isDaily ? Daily : Quiz,
            reactionMs);

        XpEarned += result.XpEarned;

        if (correct)
        {
            CorrectCount++;
            FeedbackText = Loc.F($"Richtig! +{result.XpEarned} XP", $"Correct! +{result.XpEarned} XP");
            _feedback.Correct();
        }
        else
        {
            WrongCount++;
            FeedbackText = Loc.F(
                $"Leider falsch. Richtig wäre: {KeyFormatter.Format(_current.Keys)}",
                $"Not quite. Correct answer: {KeyFormatter.Format(_current.Keys)}");
            _feedback.Wrong();
        }

        HasFeedback = true;
        _ = AdvanceAsync(_generation, correct);
    }

    public void SelectIndex(int index)
    {
        if (index >= 0 && index < Options.Count)
        {
            Select(Options[index]);
        }
    }

    /// <summary>Bricht ausstehende Verzögerungen ab, wenn die Seite verlassen wird.</summary>
    public void Stop() => _generation++;

    private async Task AdvanceAsync(int generation, bool correct)
    {
        await Task.Delay(correct ? 850 : 1500);

        if (generation != _generation)
        {
            return;
        }

        _index++;
        if (_index >= _questions.Count)
        {
            Finish();
            return;
        }

        ShowQuestion();
    }

    private void Finish()
    {
        _generation++;
        var total = CorrectCount + WrongCount;
        var bonus = _isDaily && CorrectCount >= 4 && !_progress.HasDailyChallengeSuccess(DateTime.Today)
            ? XpRules.DailyChallengeBonus
            : 0;

        if (total > 0)
        {
            var celebration = _gamification.CompleteSession(
                _isDaily ? Daily : Quiz,
                _startedUtc,
                total,
                CorrectCount,
                XpEarned,
                _levelBefore,
                addDailyBonus: bonus > 0);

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
        IsAnswered = true;
        HasFeedback = false;
        ProgressValue = 1;
        SummaryText = Loc.F(
            $"{CorrectCount} von {total} richtig · {XpEarned + bonus} XP",
            $"{CorrectCount} of {total} correct · {XpEarned + bonus} XP");
    }

    [RelayCommand]
    private void Retry() => Start(_isDaily ? "daily" : "tier");

    [RelayCommand]
    private void Back() => NavigationService.Go(Route.Learn);
}
