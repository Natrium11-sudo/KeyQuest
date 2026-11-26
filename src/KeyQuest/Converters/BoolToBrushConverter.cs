using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace KeyQuest.Converters;

public sealed class BoolToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush Success = new(Color.FromArgb(255, 53, 196, 138));
    private static readonly SolidColorBrush Critical = new(Color.FromArgb(255, 236, 96, 96));

    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is bool flag && flag ? Success : Critical;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
