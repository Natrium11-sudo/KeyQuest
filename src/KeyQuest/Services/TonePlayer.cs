using System.Text;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace KeyQuest;

public enum Tone
{
    Correct,
    Wrong,
    LevelUp
}

/// <summary>
/// Kleine, synthetisierte Töne: keine Assets, keine externen Dienste.
/// Die WAV-Daten werden einmalig erzeugt und über einen MediaPlayer abgespielt.
/// </summary>
internal sealed class TonePlayer
{
    private readonly MediaPlayer _player = new() { Volume = 0.35 };
    private readonly Dictionary<Tone, byte[]> _cache = new();

    public void Play(Tone tone)
    {
        if (!_cache.TryGetValue(tone, out var wav))
        {
            wav = tone switch
            {
                Tone.Correct => BuildWav((880, 70)),
                Tone.Wrong => BuildWav((220, 110)),
                _ => BuildWav((660, 70), (990, 110))
            };
            _cache[tone] = wav;
        }

        _ = PlayAsync(wav);
    }

    private async Task PlayAsync(byte[] wav)
    {
        try
        {
            var stream = new InMemoryRandomAccessStream();
            var writer = new DataWriter(stream.GetOutputStreamAt(0));
            writer.WriteBytes(wav);
            await writer.StoreAsync();
            await writer.FlushAsync();
            writer.DetachStream();
            writer.Dispose();

            stream.Seek(0);
            _player.Source = MediaSource.CreateFromStream(stream, "audio/wav");
            _player.Play();
        }
        catch
        {
            // Sound ist Komfort, nie eine Fehlerquelle.
        }
    }

    private static byte[] BuildWav(params (int Frequency, int Milliseconds)[] tones)
    {
        const int sampleRate = 44100;
        var samples = new List<short>();

        foreach (var (frequency, milliseconds) in tones)
        {
            var count = sampleRate * milliseconds / 1000;
            var fadeIn = Math.Max(1, sampleRate / 200);
            var fadeOut = Math.Max(1, sampleRate / 100);

            for (var i = 0; i < count; i++)
            {
                var envelope = Math.Min(1.0, Math.Min((double)i / fadeIn, (double)(count - i) / fadeOut));
                var value = Math.Sin(2 * Math.PI * frequency * i / sampleRate) * 0.18 * envelope;
                samples.Add((short)(value * short.MaxValue));
            }
        }

        using var memory = new MemoryStream();
        using var writer = new BinaryWriter(memory);

        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + samples.Count * 2);
        writer.Write(Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(sampleRate);
        writer.Write(sampleRate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(samples.Count * 2);

        foreach (var sample in samples)
        {
            writer.Write(sample);
        }

        writer.Flush();
        return memory.ToArray();
    }
}
