using KeyQuest.Core.Data;
using KeyQuest.Core.Services;

namespace KeyQuest;

/// <summary>Erzeugt alle Dienste einmalig beim Start und hält sie für die Seiten bereit.</summary>
public sealed class AppServices
{
    public AppServices()
    {
        Database = new Database();
        Database.Initialize();

        Settings = new SettingsService(Database);
        Shortcuts = new ShortcutRepository(Database);
        Progress = new ProgressRepository(Database);
        Gamification = new GamificationService(Progress, Settings);
        Export = new ExportService(Database);
        Feedback = new FeedbackService(Settings);
        Files = new FilePickerService();
    }

    public Database Database { get; }
    public SettingsService Settings { get; }
    public ShortcutRepository Shortcuts { get; }
    public ProgressRepository Progress { get; }
    public GamificationService Gamification { get; }
    public ExportService Export { get; }
    public FeedbackService Feedback { get; }
    public FilePickerService Files { get; }
}
