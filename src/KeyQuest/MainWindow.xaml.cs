using KeyQuest.Controls;
using KeyQuest.Core.Localization;
using KeyQuest.Core.Models;
using KeyQuest.Views;
using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.System;
using Windows.UI.Core;
using WinRT.Interop;

namespace KeyQuest;

public sealed partial class MainWindow : Window
{
    private bool _suppressSelection;
    private bool _started;
    private bool _helpOpen;

    public MainWindow()
    {
        InitializeComponent();
        Title = "KeyQuest";

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        TrySetBackdrop();
        ApplyTheme();

        App.Services.Settings.Changed += OnSettingsChanged;
        App.Services.Feedback.CelebrationRequested += OnCelebrationRequested;
        RootGrid.KeyDown += OnGlobalKeyDown;
        RootGrid.CharacterReceived += OnCharacterReceived;
        Closed += OnClosed;
    }

    private void OnCelebrationRequested(object? sender, EventArgs e) => Celebrate();

    private void OnClosed(object sender, WindowEventArgs args)
    {
        App.Services.Settings.Changed -= OnSettingsChanged;
        App.Services.Feedback.CelebrationRequested -= OnCelebrationRequested;
        RootGrid.KeyDown -= OnGlobalKeyDown;
        RootGrid.CharacterReceived -= OnCharacterReceived;
    }

    public void Start()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        ResizeWindow();
        ApplyTheme();

        if (!App.Services.Settings.Current.OnboardingCompleted)
        {
            ShowOnboarding();
        }
        else
        {
            NavigateRoute(Route.Dashboard);
        }
    }

    public void NavigateRoute(Route route, object? parameter = null)
    {
        var (page, navTag) = route switch
        {
            Route.Library => (typeof(LibraryPage), "library"),
            Route.Learn => (typeof(LearnPage), "learn"),
            Route.Cards => (typeof(CardsPage), "learn"),
            Route.Quiz => (typeof(QuizPage), "learn"),
            Route.Drill => (typeof(DrillPage), "learn"),
            Route.Stats => (typeof(StatsPage), "stats"),
            Route.Settings => (typeof(SettingsPage), "settings"),
            _ => (typeof(DashboardPage), "dashboard")
        };

        ShowPage(page, parameter, navTag);
    }

    public void CompleteOnboarding()
    {
        OnboardingHost.Visibility = Visibility.Collapsed;
        NavView.IsEnabled = true;
        NavigateRoute(Route.Dashboard);
    }

    public void ReloadCurrentPage()
    {
        if (OnboardingHost.Visibility == Visibility.Visible)
        {
            return;
        }

        var type = ContentFrame.Content?.GetType();
        if (type is not null)
        {
            ContentFrame.Navigate(type);
        }
    }

    public void Celebrate()
    {
        if (App.Services.Settings.Current.ConfettiEnabled)
        {
            Confetti.Burst();
        }
    }

    private void ShowOnboarding()
    {
        NavView.IsEnabled = false;
        OnboardingHost.Visibility = Visibility.Visible;
        OnboardingFrame.Navigate(typeof(OnboardingPage));
    }

    private void ShowPage(Type pageType, object? parameter, string navTag)
    {
        SelectNav(navTag);
        ContentFrame.Navigate(pageType, parameter);
    }

    private void SelectNav(string tag)
    {
        _suppressSelection = true;

        foreach (var item in NavView.MenuItems.Concat(NavView.FooterMenuItems).OfType<NavigationViewItem>())
        {
            if (string.Equals(item.Tag as string, tag, StringComparison.Ordinal))
            {
                NavView.SelectedItem = item;
                break;
            }
        }

        _suppressSelection = false;
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (_suppressSelection)
        {
            return;
        }

        if (args.IsSettingsSelected)
        {
            ShowPage(typeof(SettingsPage), null, "settings");
            return;
        }

        if (NavView.SelectedItem is NavigationViewItem item && item.Tag is string tag)
        {
            switch (tag)
            {
                case "dashboard":
                    ShowPage(typeof(DashboardPage), null, tag);
                    break;
                case "library":
                    ShowPage(typeof(LibraryPage), null, tag);
                    break;
                case "learn":
                    ShowPage(typeof(LearnPage), null, tag);
                    break;
                case "stats":
                    ShowPage(typeof(StatsPage), null, tag);
                    break;
                case "settings":
                    ShowPage(typeof(SettingsPage), null, tag);
                    break;
            }
        }
    }

    private void NavView_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (args.InvokedItemContainer is NavigationViewItem item &&
            string.Equals(item.Tag as string, "help", StringComparison.Ordinal))
        {
            ShowHelp();
        }
    }

    private void OnSettingsChanged(object? sender, EventArgs e) => ApplyTheme();

    private void ApplyTheme()
    {
        RootGrid.RequestedTheme = App.Services.Settings.Current.Theme switch
        {
            AppSettings.ThemeLight => ElementTheme.Light,
            AppSettings.ThemeDark => ElementTheme.Dark,
            _ => ElementTheme.Default
        };
    }

    private void TrySetBackdrop()
    {
        try
        {
            if (MicaController.IsSupported())
            {
                SystemBackdrop = new MicaBackdrop();
            }
            else if (DesktopAcrylicController.IsSupported())
            {
                SystemBackdrop = new DesktopAcrylicBackdrop();
            }
        }
        catch
        {
            // Ohne Backdrop bleibt die App mit einer normalen Fläche benutzbar.
        }
    }

    private void ResizeWindow()
    {
        try
        {
            var handle = WindowNative.GetWindowHandle(this);
            var windowId = Win32Interop.GetWindowIdFromWindow(handle);
            var appWindow = AppWindow.GetFromWindowId(windowId);
            appWindow.Resize(new SizeInt32(1320, 880));
        }
        catch
        {
            // Fenstergröße ist Komfort, kein Startkriterium.
        }
    }

    private void OnGlobalKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        var focused = FocusManager.GetFocusedElement(RootGrid.XamlRoot);
        var isTyping = focused is TextBox or RichEditBox or PasswordBox or NumberBox or AutoSuggestBox;

        var helpRequested = e.Key == VirtualKey.F1 ||
                            (!isTyping && (int)e.Key == 191 && IsShiftDown());

        if (helpRequested)
        {
            e.Handled = true;
            ShowHelp();
        }
    }

    private void OnCharacterReceived(UIElement sender, CharacterReceivedRoutedEventArgs args)
    {
        var focused = FocusManager.GetFocusedElement(RootGrid.XamlRoot);
        if (focused is TextBox or RichEditBox or PasswordBox or NumberBox or AutoSuggestBox)
        {
            return;
        }

        if (args.Character == '?')
        {
            args.Handled = true;
            ShowHelp();
        }
    }

    private static bool IsShiftDown() =>
        InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift).HasFlag(CoreVirtualKeyStates.Down);

    private async void ShowHelp()
    {
        if (_helpOpen)
        {
            return;
        }

        _helpOpen = true;

        try
        {
            var panel = new StackPanel { Spacing = 10, MaxWidth = 620 };

            panel.Children.Add(HelpParagraph(Loc.T(
                "KeyQuest ist vollständig offline. Alle Fortschritte liegen unter %LOCALAPPDATA%\\KeyQuest und überstehen einen Neustart.",
                "KeyQuest is fully offline. All progress is stored in %LOCALAPPDATA%\\KeyQuest and survives a restart.")));
            panel.Children.Add(HelpHeading(Loc.T("App bedienen", "Using the app")));
            panel.Children.Add(HelpRow("F1", Loc.T("Diese Hilfe öffnen (alternativ: ?).", "Open this help (or press ?).")));
            panel.Children.Add(HelpRow("Tab", Loc.T("Durch alle Schaltflächen und Filter wandern.", "Move through all buttons and filters.")));
            panel.Children.Add(HelpRow(Loc.T("Leertaste", "Space"), Loc.T("Fokussierte Schaltfläche auslösen, Karteikarte aufdecken.", "Activate the focused button, reveal the card.")));
            panel.Children.Add(HelpRow("Esc", Loc.T("Dialog schließen oder Auswahl abbrechen.", "Close a dialog or cancel the selection.")));

            panel.Children.Add(HelpHeading(Loc.T("Lernmodi", "Learning modes")));
            panel.Children.Add(HelpRow(Loc.T("Leertaste", "Space"), Loc.T("Karteikarte umdrehen.", "Flip the flashcard.")));
            panel.Children.Add(HelpRow("1", Loc.T("Karteikarte: nicht gewusst.", "Flashcard: did not know it.")));
            panel.Children.Add(HelpRow("2", Loc.T("Karteikarte: gewusst.", "Flashcard: knew it.")));
            panel.Children.Add(HelpParagraph(Loc.T(
                "Quiz: Mit den Tasten 1 bis 4 wählst du eine Antwortoption.",
                "Quiz: use the keys 1 to 4 to pick an answer.")));
            panel.Children.Add(HelpParagraph(Loc.T(
                "Drill: Drücke das angezeigte Kürzel wirklich auf der Tastatur – die Seite muss dafür den Fokus haben.",
                "Drill: actually press the shown shortcut on your keyboard – the page must have focus.")));

            panel.Children.Add(HelpHeading(Loc.T("Gut zu wissen", "Good to know")));
            panel.Children.Add(HelpParagraph(Loc.T(
                "Im Drill werden Systemkürzel wie Win+L, Alt+F4 oder Strg+Umschalt+Esc ausgelassen, damit Windows keine ungewollten Aktionen ausführt. Diese Kürzel lernst du in Quiz und Lernkarten.",
                "The drill skips system shortcuts such as Win+L, Alt+F4 or Ctrl+Shift+Esc so Windows does not trigger unintended actions. You learn those in quiz and flashcards.")));
            panel.Children.Add(HelpParagraph(Loc.T(
                "Die Reihenfolge der Modifier ist egal, Groß- und Kleinschreibung ebenfalls: Strg+Umschalt+Esc ist dasselbe wie umschalt+strg+esc.",
                "Modifier order and letter case do not matter: Ctrl+Shift+Esc is the same as shift+ctrl+esc.")));

            var dialog = new ContentDialog
            {
                Title = Loc.T("Hilfe & Tastatur", "Help & keyboard"),
                Content = new ScrollViewer
                {
                    Content = panel,
                    MaxHeight = 540,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                },
                CloseButtonText = Loc.T("Schließen", "Close"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = RootGrid.XamlRoot
            };

            await dialog.ShowAsync();
        }
        catch
        {
            // Ein bereits geöffneter Dialog darf die App nicht blockieren.
        }
        finally
        {
            _helpOpen = false;
        }
    }

    private static TextBlock HelpHeading(string text) => new()
    {
        Text = text,
        FontSize = 15,
        FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
        Margin = new Thickness(0, 10, 0, 0)
    };

    private static TextBlock HelpParagraph(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Opacity = 0.82
    };

    private static Grid HelpRow(string keys, string text)
    {
        var row = new Grid { ColumnSpacing = 12 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(210) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var strip = new KeycapStrip { Keys = keys, HorizontalAlignment = HorizontalAlignment.Left };
        var label = new TextBlock
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };

        Grid.SetColumn(strip, 0);
        Grid.SetColumn(label, 1);
        row.Children.Add(strip);
        row.Children.Add(label);
        return row;
    }
}
