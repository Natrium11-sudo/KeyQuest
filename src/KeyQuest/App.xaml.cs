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
        MainWindow = new MainWindow();
        MainWindow.Activate();
        MainWindow.Start();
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
