using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KeyQuest.Core.Data;
using KeyQuest.Core.Localization;
using KeyQuest.Core.Models;
using KeyQuest.Core.Services;

namespace KeyQuest.ViewModels;

public partial class LibraryViewModel : ObservableObject
{
    private readonly ShortcutRepository _shortcuts;
    private readonly SettingsService _settings;
    private List<ShortcutItem> _all = new();

    public LibraryViewModel(ShortcutRepository shortcuts, SettingsService settings)
    {
        _shortcuts = shortcuts;
        _settings = settings;
    }

    public ObservableCollection<ShortcutItem> Items { get; } = new();

    public IReadOnlyList<string> TierOptions { get; } = new[]
    {
        Loc.T("Alle", "All"), "S", "A", "B", "C"
    };

    public IReadOnlyList<string> CategoryOptions { get; } = new[]
    {
        Loc.T("Alle Kategorien", "All categories"),
        Loc.T("Navigation", "Navigation"),
        Loc.T("Fenster & Snap", "Windows & Snap"),
        Loc.T("Explorer/Dateien", "Explorer & Files"),
        Loc.T("Text & Bearbeitung", "Text & Editing"),
        Loc.T("System & Power-User", "System & Power User"),
        Loc.T("Browser", "Browser"),
        Loc.T("Virtuelle Desktops", "Virtual Desktops")
    };

    [ObservableProperty] private int selectedTierIndex = 1;
    [ObservableProperty] private int selectedCategoryIndex;
    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private string countText = string.Empty;
    [ObservableProperty] private bool hasItems = true;

    public void Load()
    {
        _all = _shortcuts.GetAll().ToList();

        SelectedTierIndex = _settings.Current.DefaultTier switch
        {
            "A" => 2,
            "B" => 3,
            "C" => 4,
            _ => 1
        };

        ApplyFilter();
    }

    public void SetSearch(string text)
    {
        SearchText = text;
        ApplyFilter();
    }

    partial void OnSelectedTierIndexChanged(int value) => ApplyFilter();

    partial void OnSelectedCategoryIndexChanged(int value) => ApplyFilter();

    [RelayCommand]
    private void ResetFilters()
    {
        SelectedTierIndex = 0;
        SelectedCategoryIndex = 0;
        SearchText = string.Empty;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        if (_all.Count == 0)
        {
            return;
        }

        IEnumerable<ShortcutItem> query = _all;

        if (SelectedTierIndex > 0)
        {
            var tier = (Tier)(SelectedTierIndex - 1);
            query = query.Where(item => item.Tier == tier);
        }

        if (SelectedCategoryIndex > 0 && SelectedCategoryIndex < CategoryOptions.Count)
        {
            var category = CategoryOptions[SelectedCategoryIndex];
            query = query.Where(item => string.Equals(item.DisplayCategory, category, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var term = SearchText.Trim();
            query = query.Where(item =>
                item.DisplayDescription.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.Description.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.Keys.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.DisplayKeys.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.DisplayCategory.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.Category.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.Tags.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var result = query.ToList();
        Items.Clear();
        foreach (var item in result)
        {
            Items.Add(item);
        }

        CountText = Loc.F($"{result.Count} von {_all.Count} Shortcuts",
            $"{result.Count} of {_all.Count} shortcuts");
        HasItems = result.Count > 0;
    }
}
