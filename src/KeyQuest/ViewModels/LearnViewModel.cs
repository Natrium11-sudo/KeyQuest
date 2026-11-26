using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using KeyQuest.Core.Data;
using KeyQuest.Core.Localization;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using KeyQuest.Core.Services;

namespace KeyQuest.ViewModels;

public partial class LearnViewModel : ObservableObject
{
    private readonly ShortcutRepository _shortcuts;
    private readonly ProgressRepository _progress;
    private readonly SettingsService _settings;
    private bool _loading;

    public LearnViewModel(ShortcutRepository shortcuts, ProgressRepository progress, SettingsService settings)
    {
        _shortcuts = shortcuts;
        _progress = progress;
        _settings = settings;
    }

    public ObservableCollection<ModeCard> Modes { get; } = new();

    public IReadOnlyList<string> TierOptions { get; } = new[]
    {
        Loc.T("S – Sofort lernen", "S – Learn now"),
        Loc.T("A – Sehr nützlich", "A – Very useful"),
        Loc.T("B – Kenne ich später", "B – Learn later"),
        Loc.T("C – Nischenwissen", "C – Niche knowledge")
    };

    [ObservableProperty] private int selectedTierIndex;
    [ObservableProperty] private string tierHint = string.Empty;

    public void Load()
    {
        _loading = true;
        SelectedTierIndex = (int)_settings.Current.DefaultTierValue;
        _loading = false;
        Rebuild();
    }

    partial void OnSelectedTierIndexChanged(int value)
    {
        if (_loading)
        {
            return;
        }

        _settings.Update(settings => settings.DefaultTier = ((Tier)Math.Clamp(value, 0, 3)).ToString());
        Rebuild();
    }

    private void Rebuild()
    {
        var all = _shortcuts.GetAll();
        var tier = (Tier)Math.Clamp(SelectedTierIndex, 0, 3);
        var tierItems = all.Where(item => item.Tier == tier).ToList();
        var drillable = tierItems.Count(item => item.IsDrillable);
        var due = _progress.GetSummary().DueCount;

        Modes.Clear();
        Modes.Add(new ModeCard(
            Loc.T("Lernkarten", "Flashcards"),
            Loc.T("Kürzel ansehen, Lösung aufdecken und ehrlich bewerten.",
                "Look at the shortcut, reveal the answer and rate it honestly."),
            "\uE8F1",
            Loc.F($"{tierItems.Count} Kürzel im {tier}-Tier",
                $"{tierItems.Count} shortcuts in the {tier} tier"),
            "cards-flash"));

        Modes.Add(new ModeCard(
            "Quiz",
            Loc.T("Vier Optionen, zehn Fragen und sofortiges Feedback.",
                "Four options, ten questions and instant feedback."),
            "\uE9D9",
            Loc.F($"{Math.Min(10, Math.Max(1, all.Count))} Fragen",
                $"{Math.Min(10, Math.Max(1, all.Count))} questions"),
            "quiz"));

        Modes.Add(new ModeCard(
            "Drill",
            Loc.T("Echte Tastatureingabe gegen die 60-Sekunden-Uhr.",
                "Real keyboard input against the 60-second clock."),
            "\uE765",
            Loc.F($"{drillable} drillbare Kürzel", $"{drillable} drillable shortcuts"),
            "drill"));

        Modes.Add(new ModeCard(
            Loc.T("Wiederholung", "Review"),
            Loc.T("Spaced Repetition: fällige Kürzel zuerst, Fehler kommen zurück.",
                "Spaced repetition: due shortcuts first, mistakes come back."),
            "\uE895",
            Loc.F($"{due} insgesamt fällig", $"{due} due in total"),
            "cards-review"));

        TierHint = Loc.F(
            $"{tierItems.Count} Kürzel im {tier}-Tier · {drillable} davon für den Drill geeignet.",
            $"{tierItems.Count} shortcuts in the {tier} tier · {drillable} of them suitable for the drill.");
    }
}
