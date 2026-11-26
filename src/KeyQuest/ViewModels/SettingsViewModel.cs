using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using KeyQuest.Core.Data;
using KeyQuest.Core.Localization;
using KeyQuest.Core.Models;
using KeyQuest.Core.Services;

namespace KeyQuest.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly Database _database;
    private readonly SettingsService _settings;
    private readonly ExportService _export;
    private readonly FilePickerService _files;
    private bool _loading;

    public SettingsViewModel(
        Database database,
        SettingsService settings,
        ExportService export,
        FilePickerService files)
    {
        _database = database;
        _settings = settings;
        _export = export;
        _files = files;

        DataPath = database.DataDirectory;
        ReadFromSettings();
    }

    [ObservableProperty] private int themeIndex;
    [ObservableProperty] private bool soundsEnabled;
    [ObservableProperty] private bool confettiEnabled;
    [ObservableProperty] private bool englishKeyNames;
    [ObservableProperty] private int languageIndex;
    [ObservableProperty] private int defaultTierIndex;
    [ObservableProperty] private double dailyGoalXp = AppSettings.DefaultDailyGoalXp;
    [ObservableProperty] private string dataPath = string.Empty;
    [ObservableProperty] private string statusMessage = string.Empty;
    [ObservableProperty] private bool hasStatus;
    [ObservableProperty] private bool statusIsError;

    public string VersionText => Loc.T(
        "KeyQuest 1.0 · 100 % offline · keine Konten, keine Telemetrie",
        "KeyQuest 1.0 · 100% offline · no accounts, no telemetry");

    private void ReadFromSettings()
    {
        _loading = true;
        var current = _settings.Current;

        ThemeIndex = current.Theme switch
        {
            AppSettings.ThemeLight => 1,
            AppSettings.ThemeDark => 2,
            _ => 0
        };

        SoundsEnabled = current.SoundsEnabled;
        ConfettiEnabled = current.ConfettiEnabled;
        EnglishKeyNames = current.EnglishKeyNames;
        LanguageIndex = string.Equals(current.Language, AppSettings.LanguageEnglish, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        DefaultTierIndex = (int)current.DefaultTierValue;
        DailyGoalXp = current.DailyGoalXp;

        _loading = false;
    }

    partial void OnThemeIndexChanged(int value)
    {
        if (_loading) return;
        _settings.Update(settings => settings.Theme = value switch
        {
            1 => AppSettings.ThemeLight,
            2 => AppSettings.ThemeDark,
            _ => AppSettings.ThemeSystem
        });
    }

    partial void OnSoundsEnabledChanged(bool value)
    {
        if (_loading) return;
        _settings.Update(settings => settings.SoundsEnabled = value);
    }

    partial void OnConfettiEnabledChanged(bool value)
    {
        if (_loading) return;
        _settings.Update(settings => settings.ConfettiEnabled = value);
    }

    partial void OnEnglishKeyNamesChanged(bool value)
    {
        if (_loading) return;
        _settings.Update(settings => settings.EnglishKeyNames = value);
    }

    partial void OnLanguageIndexChanged(int value)
    {
        if (_loading) return;

        var language = value == 1 ? AppSettings.LanguageEnglish : AppSettings.LanguageGerman;
        if (string.Equals(_settings.Current.Language, language, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _settings.Update(settings => settings.Language = language);

        // Nicht mitten in der ComboBox-Ereignisbehandlung das Fenster schließen.
        var dispatcher = App.MainWindow?.DispatcherQueue;
        if (dispatcher is not null)
        {
            dispatcher.TryEnqueue(App.RebuildForLanguage);
        }
        else
        {
            App.RebuildForLanguage();
        }
    }

    partial void OnDefaultTierIndexChanged(int value)
    {
        if (_loading) return;
        var tier = (Tier)Math.Clamp(value, 0, 3);
        _settings.Update(settings => settings.DefaultTier = tier.ToString());
    }

    partial void OnDailyGoalXpChanged(double value)
    {
        if (_loading) return;

        // NumberBox kann leere/ungültige Eingaben als NaN liefern – dann den letzten gültigen Wert behalten.
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            _loading = true;
            DailyGoalXp = _settings.Current.DailyGoalXp;
            _loading = false;
            return;
        }

        var clamped = Math.Clamp((int)Math.Round(value), AppSettings.MinDailyGoalXp, AppSettings.MaxDailyGoalXp);
        if (Math.Abs(clamped - value) > 0.01)
        {
            _loading = true;
            DailyGoalXp = clamped;
            _loading = false;
        }

        _settings.Update(settings => settings.DailyGoalXp = clamped);
    }

    public async Task ExportAsync()
    {
        try
        {
            var path = await _files.PickSaveFileAsync($"KeyQuest-Export-{DateTime.Now:yyyyMMdd}");
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            _export.ExportToFile(path);
            SetStatus(Loc.F($"Export gespeichert: {path}", $"Export saved: {path}"), isError: false);
        }
        catch (Exception exception)
        {
            SetStatus(Loc.F($"Export fehlgeschlagen: {exception.Message}",
                $"Export failed: {exception.Message}"), isError: true);
        }
    }

    public async Task ImportAsync()
    {
        try
        {
            var path = await _files.PickOpenFileAsync();
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            var result = _export.ImportFromFile(path);
            _settings.Reload();
            _settings.Save();
            ReadFromSettings();
            SetStatus(
                Loc.F(
                    $"Import erfolgreich: {result.Progress} Fortschritte, {result.Sessions} Sessions, {result.Days} Tage, {result.Badges} Badges.",
                    $"Import successful: {result.Progress} progress entries, {result.Sessions} sessions, {result.Days} days, {result.Badges} badges."),
                isError: false);
        }
        catch (Exception exception)
        {
            SetStatus(Loc.F($"Import fehlgeschlagen: {exception.Message}",
                $"Import failed: {exception.Message}"), isError: true);
        }
    }

    public void ResetProgress()
    {
        try
        {
            _database.ResetProgress();
            SetStatus(Loc.T("Fortschritt zurückgesetzt. Die Einstellungen bleiben erhalten.",
                "Progress reset. Your settings are kept."), isError: false);
        }
        catch (Exception exception)
        {
            SetStatus(Loc.F($"Zurücksetzen fehlgeschlagen: {exception.Message}",
                $"Reset failed: {exception.Message}"), isError: true);
        }
    }

    public void OpenDataFolder()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = DataPath,
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            SetStatus(Loc.F($"Ordner konnte nicht geöffnet werden: {exception.Message}",
                $"Could not open the folder: {exception.Message}"), isError: true);
        }
    }

    private void SetStatus(string message, bool isError)
    {
        StatusMessage = message;
        StatusIsError = isError;
        HasStatus = true;
    }
}
