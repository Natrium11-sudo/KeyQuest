using KeyQuest.Core.Localization;
using KeyQuest.Core.Models;

namespace KeyQuest.Core.Logic;

/// <summary>
/// Priorisierung nach der Vorgabe:
/// 0,4·Wichtigkeit + 0,3·Häufigkeit + 0,2·Zeitersparnis + 0,1·(6−Schwierigkeit).
/// </summary>
public static class Scoring
{
    public const double WeightImportance = 0.4;
    public const double WeightFrequency = 0.3;
    public const double WeightTimeSaving = 0.2;
    public const double WeightDifficulty = 0.1;

    public const double TierSThreshold = 4.5;
    public const double TierAThreshold = 3.8;
    public const double TierBThreshold = 3.0;

    public static double WeightedScore(int importance, int frequency, int timeSaving, int difficulty)
    {
        var raw = WeightImportance * importance
                  + WeightFrequency * frequency
                  + WeightTimeSaving * timeSaving
                  + WeightDifficulty * (6 - difficulty);

        // Auf zwei Nachkommastellen runden, damit die Tier-Grenzen exakt greifen
        // (z. B. 3,8 nicht durch Fließkomma-Rauschen zu C wird).
        return Math.Round(raw, 2, MidpointRounding.AwayFromZero);
    }

    public static Tier TierFor(double score) => score switch
    {
        >= TierSThreshold => Tier.S,
        >= TierAThreshold => Tier.A,
        >= TierBThreshold => Tier.B,
        _ => Tier.C
    };

    public static int XpFor(Tier tier) => tier switch
    {
        Tier.S => 20,
        Tier.A => 15,
        Tier.B => 10,
        _ => 5
    };

    public static string TierHeadline(Tier tier) => tier switch
    {
        Tier.S => Loc.T("S · Sofort lernen", "S · Learn now"),
        Tier.A => Loc.T("A · Sehr nützlich", "A · Very useful"),
        Tier.B => Loc.T("B · Kenne ich später", "B · Learn later"),
        _ => Loc.T("C · Nischenwissen", "C · Niche knowledge")
    };
}
