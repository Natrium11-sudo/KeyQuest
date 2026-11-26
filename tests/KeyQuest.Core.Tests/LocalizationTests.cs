using KeyQuest.Core.Data;
using KeyQuest.Core.Localization;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using Xunit;

namespace KeyQuest.Core.Tests;

public sealed class LocalizationTests
{
    [Fact]
    public void EverySeedShortcutHasEnglishText()
    {
        Assert.Equal(129, SeedData.Shortcuts.Count);

        foreach (var seed in SeedData.Shortcuts)
        {
            Assert.False(string.IsNullOrWhiteSpace(seed.DescriptionEn), $"descriptionEn fehlt: {seed.Keys}");
            Assert.False(string.IsNullOrWhiteSpace(seed.CategoryEn), $"categoryEn fehlt: {seed.Keys}");
        }
    }

    [Fact]
    public void EnglishSwitchChangesHeadlineAndShortcutText()
    {
        var seed = SeedData.Shortcuts[0];
        var item = new ShortcutItem
        {
            Keys = seed.Keys,
            Category = seed.Category,
            Description = seed.Description,
            DescriptionEn = seed.DescriptionEn,
            CategoryEn = seed.CategoryEn
        };

        Loc.SetLanguage("en");

        try
        {
            Assert.True(Loc.IsEnglish);
            Assert.Equal(seed.DescriptionEn, item.DisplayDescription);
            Assert.Equal(seed.CategoryEn, item.DisplayCategory);
            Assert.Equal("S · Learn now", Scoring.TierHeadline(Tier.S));
            Assert.Contains(seed.CategoryEn, item.CategoryAndWindows);
        }
        finally
        {
            Loc.SetLanguage("de");
        }
    }

    [Fact]
    public void UnknownLanguageFallsBackToGerman()
    {
        Loc.SetLanguage("fr");

        try
        {
            Assert.False(Loc.IsEnglish);
            Assert.Equal("Jetzt fällig", Loc.T("Jetzt fällig", "Due now"));
        }
        finally
        {
            Loc.SetLanguage("de");
        }
    }
}
