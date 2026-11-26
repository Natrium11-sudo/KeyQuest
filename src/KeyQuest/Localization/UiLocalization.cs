using KeyQuest.Core.Localization;
using Microsoft.UI.Xaml;

namespace KeyQuest.Localization;

/// <summary>
/// Tauscht das Sprachwörterbuch der Oberfläche. Die Seiten laden ihre Texte per
/// <c>{StaticResource}</c>; nach einem Sprachwechsel baut die App das Fenster neu auf,
/// damit auch die bereits geladenen Elemente die neue Sprache erhalten.
/// </summary>
public static class UiLocalization
{
    private static readonly Uri GermanUri = new("ms-appx:///Localization/Strings.de.xaml");
    private static readonly Uri EnglishUri = new("ms-appx:///Localization/Strings.en.xaml");

    public static void Apply(string? language)
    {
        Loc.SetLanguage(language);

        var resources = Application.Current.Resources.MergedDictionaries;
        for (var i = resources.Count - 1; i >= 0; i--)
        {
            var source = resources[i].Source?.OriginalString;
            if (source is not null && source.Contains("/Strings.", StringComparison.Ordinal))
            {
                resources.RemoveAt(i);
            }
        }

        resources.Add(new ResourceDictionary
        {
            Source = Loc.IsEnglish ? EnglishUri : GermanUri
        });
    }
}
