using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;

namespace KeyQuest.Controls;

/// <summary>Zeigt einen kurzen Konfetti-Regen über der gesamten Oberfläche.</summary>
public sealed class ConfettiOverlay : Canvas
{
    private static readonly Color[] Palette =
    {
        Color.FromArgb(255, 232, 178, 58),
        Color.FromArgb(255, 53, 196, 138),
        Color.FromArgb(255, 76, 141, 255),
        Color.FromArgb(255, 236, 108, 143),
        Color.FromArgb(255, 168, 120, 255)
    };

    private readonly Random _random = new();

    public void Burst()
    {
        if (ActualWidth <= 4 || ActualHeight <= 4)
        {
            return;
        }

        for (var i = 0; i < 64; i++)
        {
            var size = 5 + _random.NextDouble() * 5;
            var piece = new Rectangle
            {
                Width = size,
                Height = size * (1.2 + _random.NextDouble()),
                Fill = new SolidColorBrush(Palette[_random.Next(Palette.Length)]),
                Opacity = 0.95,
                RadiusX = 1.5,
                RadiusY = 1.5
            };

            SetLeft(piece, _random.NextDouble() * Math.Max(0, ActualWidth - 10));
            SetTop(piece, -20);

            var transform = new TranslateTransform();
            piece.RenderTransform = transform;
            Children.Add(piece);

            var duration = TimeSpan.FromMilliseconds(1300 + _random.NextDouble() * 1400);
            var fall = new DoubleAnimation
            {
                To = ActualHeight + 40,
                Duration = duration,
                EnableDependentAnimation = true,
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };
            Storyboard.SetTarget(fall, transform);
            Storyboard.SetTargetProperty(fall, "Y");

            var fade = new DoubleAnimation
            {
                To = 0,
                BeginTime = TimeSpan.FromMilliseconds(800),
                Duration = TimeSpan.FromMilliseconds(700)
            };
            Storyboard.SetTarget(fade, piece);
            Storyboard.SetTargetProperty(fade, "Opacity");

            var storyboard = new Storyboard();
            storyboard.Children.Add(fall);
            storyboard.Children.Add(fade);
            storyboard.Completed += (_, _) => Children.Remove(piece);
            storyboard.Begin();
        }
    }
}
