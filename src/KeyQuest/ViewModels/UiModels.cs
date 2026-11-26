namespace KeyQuest.ViewModels;

public sealed record DayBar(string Label, int Xp, double Height, double BarOpacity)
{
    public string XpText => Xp.ToString();
}

public sealed record ModeCard(string Title, string Description, string Glyph, string CountText, string Route);
