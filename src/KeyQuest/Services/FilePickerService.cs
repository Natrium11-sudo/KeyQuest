using Windows.Storage.Pickers;
using WinRT.Interop;

namespace KeyQuest;

public sealed class FilePickerService
{
    public async Task<string?> PickSaveFileAsync(string suggestedName)
    {
        var picker = new FileSavePicker
        {
            SuggestedFileName = suggestedName,
            DefaultFileExtension = ".json"
        };
        picker.FileTypeChoices.Add("JSON-Datei", new List<string> { ".json" });

        Initialize(picker);
        var file = await picker.PickSaveFileAsync();
        return file?.Path;
    }

    public async Task<string?> PickOpenFileAsync()
    {
        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".json");

        Initialize(picker);
        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }

    private static void Initialize(object picker)
    {
        if (App.MainWindow is null)
        {
            throw new InvalidOperationException("Das Hauptfenster ist noch nicht bereit.");
        }

        var handle = WindowNative.GetWindowHandle(App.MainWindow);
        InitializeWithWindow.Initialize(picker, handle);
    }
}
