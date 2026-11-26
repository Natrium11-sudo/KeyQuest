using KeyQuest.Core.Localization;
using KeyQuest.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace KeyQuest.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsViewModel ViewModel { get; }

    public SettingsPage()
    {
        ViewModel = new SettingsViewModel(
            App.Services.Database,
            App.Services.Settings,
            App.Services.Export,
            App.Services.Files);

        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
    }

    private async void Export_Click(object sender, RoutedEventArgs e) => await ViewModel.ExportAsync();

    private async void Import_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = Loc.T("Import bestätigen", "Confirm import"),
            Content = Loc.T(
                "Der aktuelle Lernfortschritt wird vollständig durch den Inhalt der Datei ersetzt. Einstellungen werden ebenfalls übernommen.",
                "All current progress will be replaced by the contents of the file. Settings are imported as well."),
            PrimaryButtonText = Loc.T("Importieren", "Import"),
            CloseButtonText = Loc.T("Abbrechen", "Cancel"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = this.XamlRoot
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            await ViewModel.ImportAsync();
        }
    }

    private async void Reset_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = Loc.T("Fortschritt zurücksetzen?", "Reset progress?"),
            Content = Loc.T(
                "Lernstand, Sessions, Statistik und Badges werden gelöscht. Die Einstellungen bleiben erhalten. Das lässt sich nicht rückgängig machen.",
                "Progress, sessions, statistics and badges will be deleted. Your settings are kept. This cannot be undone."),
            PrimaryButtonText = Loc.T("Zurücksetzen", "Reset"),
            CloseButtonText = Loc.T("Abbrechen", "Cancel"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = this.XamlRoot
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            ViewModel.ResetProgress();
        }
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e) => ViewModel.OpenDataFolder();
}
