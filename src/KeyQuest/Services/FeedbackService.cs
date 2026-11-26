using KeyQuest.Core.Services;

namespace KeyQuest;

public sealed class FeedbackService
{
    private readonly SettingsService _settings;
    private readonly TonePlayer _tones = new();

    public FeedbackService(SettingsService settings) => _settings = settings;

    /// <summary>Wird bei Level-Up oder neuen Badges ausgelöst; das Fenster zeigt Konfetti.</summary>
    public event EventHandler? CelebrationRequested;

    public void Correct()
    {
        if (_settings.Current.SoundsEnabled) _tones.Play(Tone.Correct);
    }

    public void Wrong()
    {
        if (_settings.Current.SoundsEnabled) _tones.Play(Tone.Wrong);
    }

    public void LevelUp()
    {
        if (_settings.Current.SoundsEnabled) _tones.Play(Tone.LevelUp);
        CelebrationRequested?.Invoke(this, EventArgs.Empty);
    }

    public void Celebrate() => CelebrationRequested?.Invoke(this, EventArgs.Empty);
}
