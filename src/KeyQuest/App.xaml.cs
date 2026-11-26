using KeyQuest.Localization;
using Microsoft.UI.Xaml;

namespace KeyQuest;

public partial class App : Application
{
    public static AppServices Services { get; private set; } = null!;
    public static MainWindow MainWindow { get; private set; } = null!;

    public App()
    {
        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Services = new AppServices();
        UiLocalization.Apply(Services.Settings.Current.Language);
        MainWindow = new MainWindow();
        MainWindow.Activate();
        MainWindow.Start();
    }

    /// <summary>
    /// Baut das Fenster nach einem Sprachwechsel neu auf. Die Texte der bereits
    /// geladenen Seiten stehen in XAML-Ressourcen und würden sonst in der alten
    /// Sprache bleiben.
    /// </summary>
    public static void RebuildForLanguage()
    {
        var old = MainWindow;
        if (old is null)
        {
            return;
        }

        UiLocalization.Apply(Services.Settings.Current.Language);

        var window = new MainWindow();
        MainWindow = window;
        window.Activate();
        window.Start();

        if (Services.Settings.Current.OnboardingCompleted)
        {
            window.NavigateRoute(Route.Settings);
        }

        old.Close();
    }

    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        try
        {
            var directory = Services?.Database.DataDirectory
                            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KeyQuest");
            Directory.CreateDirectory(directory);
            var log = Path.Combine(directory, "error.log");
            File.AppendAllText(log, $"[{DateTime.Now:O}] {e.Exception}\n\n");
        }
        catch
        {
            // Ein Fehler im Fehlerprotokoll darf den Absturz nicht verschlimmern.
        }
    }
}
