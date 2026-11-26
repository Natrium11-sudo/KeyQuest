using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KeyQuest.Core.Data;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using KeyQuest.Core.Services;

namespace KeyQuest.ViewModels;

public partial class OnboardingViewModel : ObservableObject
{
    private readonly ShortcutRepository _shortcuts;
    private readonly SettingsService _settings;

    public OnboardingViewModel(ShortcutRepository shortcuts, SettingsService settings)
    {
        _shortcuts = shortcuts;
        _settings = settings;
    }

    public ObservableCollection<ShortcutItem> Preview { get; } = new();

    [ObservableProperty] private string selectedPersona = AppSettings.PersonaOffice;
    [ObservableProperty] private double dailyGoal = AppSettings.DefaultDailyGoalXp;
    [ObservableProperty] private string goalText = $"{AppSettings.DefaultDailyGoalXp} XP pro Tag";
    [ObservableProperty] private string personaHint = "Für Office personalisiert.";

    public void Load()
    {
        DailyGoal = _settings.Current.DailyGoalXp;
        UpdateGoalText();
        SelectPersona(_settings.Current.Persona);
    }

    public void SelectPersona(string persona)
    {
        if (persona is not (AppSettings.PersonaDeveloper or AppSettings.PersonaOffice or AppSettings.PersonaPower))
        {
            persona = AppSettings.PersonaOffice;
        }

        SelectedPersona = persona;
        PersonaHint = persona switch
        {
            AppSettings.PersonaDeveloper => "Für Developer personalisiert: Terminal, Browser, Power-Tools.",
            AppSettings.PersonaPower => "Für Power-User personalisiert: System, Fenster, virtuelle Desktops.",
            _ => "Für Office personalisiert: Texte, Dateien, schnelle Navigation."
        };
        LoadPreview();
    }

    partial void OnDailyGoalChanged(double value)
    {
        DailyGoal = Math.Clamp(value, AppSettings.MinDailyGoalXp, 200);
        UpdateGoalText();
    }

    private void UpdateGoalText() => GoalText = $"{(int)DailyGoal} XP pro Tag";

    private void LoadPreview()
    {
        var all = _shortcuts.GetAll();
        Preview.Clear();
        foreach (var item in SessionPlanner.Recommended(all, SelectedPersona, 6))
        {
            Preview.Add(item);
        }
    }

    [RelayCommand]
    private void Finish()
    {
        _settings.Update(settings =>
        {
            settings.Persona = SelectedPersona;
            settings.DailyGoalXp = (int)Math.Clamp(DailyGoal, AppSettings.MinDailyGoalXp, AppSettings.MaxDailyGoalXp);
            settings.OnboardingCompleted = true;
        });

        App.MainWindow.CompleteOnboarding();
    }
}
