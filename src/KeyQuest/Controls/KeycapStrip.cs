using KeyQuest.Core.Logic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace KeyQuest.Controls;

/// <summary>
/// Zeigt "Strg + Umschalt + Esc" als einzelne Tastenkacheln. Die Reihenfolge
/// wird beim Parsen normalisiert, die Anzeige folgt Strg, Umschalt, Alt, Win.
/// </summary>
public sealed class KeycapStrip : UserControl
{
    public static readonly DependencyProperty KeysProperty = DependencyProperty.Register(
        nameof(Keys),
        typeof(string),
        typeof(KeycapStrip),
        new PropertyMetadata(string.Empty, OnKeysChanged));

    private readonly StackPanel _panel = new()
    {
        Orientation = Orientation.Horizontal,
        Spacing = 6,
        VerticalAlignment = VerticalAlignment.Center
    };

    public KeycapStrip()
    {
        Content = _panel;
    }

    public string Keys
    {
        get => (string)GetValue(KeysProperty);
        set => SetValue(KeysProperty, value);
    }

    private static void OnKeysChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((KeycapStrip)sender).Rebuild();

    private void Rebuild()
    {
        _panel.Children.Clear();
        var parts = KeyFormatter.Parts(Keys);

        if (parts.Count == 0)
        {
            return;
        }

        for (var i = 0; i < parts.Count; i++)
        {
            if (i > 0)
            {
                _panel.Children.Add(new TextBlock
                {
                    Text = "+",
                    Opacity = 0.55,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(1, 0, 1, 0)
                });
            }

            _panel.Children.Add(CreateKeycap(parts[i]));
        }
    }

    private Border CreateKeycap(string text)
    {
        return new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(32, 128, 128, 128)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(60, 128, 128, 128)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(9, 5, 9, 6),
            Child = new TextBlock
            {
                Text = text,
                FontSize = FontSize,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                TextWrapping = TextWrapping.NoWrap
            }
        };
    }
}
