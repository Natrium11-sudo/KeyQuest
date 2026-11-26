using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using KeyQuest.Core.Data;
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
        "S – Sofort lernen",
        "A – Sehr nützlich",
        "B – Kenne ich später",
        "C – Nischenwissen"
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
            "Lernkarten",
            "Kürzel ansehen, Lösung aufdecken und ehrlich bewerten.",
            "\uE8F1",
            $"{tierItems.Count} Kürzel im {tier}-Tier",
            "cards-flash"));

        Modes.Add(new ModeCard(
            "Quiz",
            "Vier Optionen, zehn Fragen und sofortiges Feedback.",
            "\uE9D9",
            $"{Math.Min(10, Math.Max(1, all.Count))} Fragen",
            "quiz"));

        Modes.Add(new ModeCard(
            "Drill",
            "Echte Tastatureingabe gegen die 60-Sekunden-Uhr.",
            "\uE765",
            $"{drillable} drillbare Kürzel",
            "drill"));

        Modes.Add(new ModeCard(
            "Wiederholung",
            "Spaced Repetition: fällige Kürzel zuerst, Fehler kommen zurück.",
            "\uE895",
            $"{due} insgesamt fällig",
            "cards-review"));

        TierHint = $"{tierItems.Count} Kürzel im {tier}-Tier · {drillable} davon für den Drill geeignet.";
    }
}
