using KeyQuest.Core.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace KeyQuest.Converters;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var flag = value is bool boolean && boolean;
        if (Invert) flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

public sealed class StringToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        string.IsNullOrWhiteSpace(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

public sealed class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is int count && count > 0 ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

public sealed class BoolToOpacityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is bool flag && flag ? 1.0 : 0.45;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

/// <summary>Liefert die feste Tier-Farbe; bewusst unabhängig vom Theme, damit S/A/B/C immer gleich wirken.</summary>
public sealed class TierToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush S = new(Color.FromArgb(255, 176, 122, 20));
    private static readonly SolidColorBrush A = new(Color.FromArgb(255, 30, 138, 91));
    private static readonly SolidColorBrush B = new(Color.FromArgb(255, 47, 111, 191));
    private static readonly SolidColorBrush C = new(Color.FromArgb(255, 107, 114, 128));

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var tier = value switch
        {
            Tier t => t,
            string text when Enum.TryParse<Tier>(text, out var parsed) => parsed,
            _ => Tier.C
        };

        return tier switch
        {
            Tier.S => S,
            Tier.A => A,
            Tier.B => B,
            _ => C
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
