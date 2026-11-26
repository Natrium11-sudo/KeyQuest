using KeyQuest.Core.Models;

namespace KeyQuest.Core.Logic;

/// <summary>
/// Vereinfachter SM-2-Algorithmus ("SM-2-light"):
/// richtige Antworten erhöhen Intervall und Ease-Faktor, falsche setzen die
/// Wiederholungsfolge zurück und verkürzen das Intervall auf einen Tag.
/// </summary>
public static class SpacedRepetition
{
    public const double StartEase = 2.5;
    public const double MinEase = 1.3;
    public const double MaxEase = 2.8;

    public static ShortcutProgress Apply(ShortcutProgress state, bool correct, DateTime nowUtc, int reactionMs = 0)
    {
        var ease = state.EaseFactor < MinEase ? StartEase : state.EaseFactor;
        var repetitions = state.Repetitions;
        int interval;

        if (correct)
        {
            ease = Math.Min(MaxEase, ease + 0.1);
            repetitions++;

            interval = repetitions switch
            {
                1 => 1,
                2 => 3,
                _ => Math.Max(4, (int)Math.Round(Math.Max(1, state.IntervalDays) * ease))
            };
        }
        else
        {
            ease = Math.Max(MinEase, ease - 0.2);
            repetitions = 0;
            interval = 1;
        }

        var samples = state.ReactionSamples;
        var average = state.AvgReactionMs;
        if (reactionMs > 0)
        {
            average = (int)Math.Round((average * (double)samples + reactionMs) / (samples + 1));
            samples++;
        }

        return state with
        {
            Repetitions = repetitions,
            EaseFactor = Math.Round(ease, 2),
            IntervalDays = interval,
            DueUtc = nowUtc.AddDays(interval),
            CorrectCount = state.CorrectCount + (correct ? 1 : 0),
            WrongCount = state.WrongCount + (correct ? 0 : 1),
            StreakCorrect = correct ? state.StreakCorrect + 1 : 0,
            LastSeenUtc = nowUtc,
            AvgReactionMs = average,
            ReactionSamples = samples,
            Mastered = correct ? repetitions >= 4 : false
        };
    }
}
