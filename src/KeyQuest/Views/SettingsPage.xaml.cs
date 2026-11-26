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
            Title = "Import bestätigen",
            Content = "Der aktuelle Lernfortschritt wird vollständig durch den Inhalt der Datei ersetzt. Einstellungen werden ebenfalls übernommen.",
            PrimaryButtonText = "Importieren",
            CloseButtonText = "Abbrechen",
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
            Title = "Fortschritt zurücksetzen?",
            Content = "Lernstand, Sessions, Statistik und Badges werden gelöscht. Die Einstellungen bleiben erhalten. Das lässt sich nicht rückgängig machen.",
            PrimaryButtonText = "Zurücksetzen",
            CloseButtonText = "Abbrechen",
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
