using KeyQuest.Core.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;

namespace KeyQuest.Controls;

/// <summary>Zeigt Aktivitätstage als grünes Raster (Montag oben).</summary>
public sealed class HeatmapControl : UserControl
{
    private readonly Grid _grid = new() { RowSpacing = 3, ColumnSpacing = 3 };

    public HeatmapControl()
    {
        Content = _grid;
    }

    public void SetDays(IReadOnlyList<HeatmapDay> days)
    {
        _grid.Children.Clear();
        _grid.ColumnDefinitions.Clear();
        _grid.RowDefinitions.Clear();

        for (var row = 0; row < 7; row++)
        {
            _grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        if (days.Count == 0)
        {
            return;
        }

        var leading = ((int)days[0].Day.DayOfWeek + 6) % 7;
        var columns = (leading + days.Count + 6) / 7;

        for (var column = 0; column < columns; column++)
        {
            _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        }

        for (var i = 0; i < days.Count; i++)
        {
            var position = leading + i;
            var cell = new Rectangle
            {
                Width = 14,
                Height = 14,
                RadiusX = 3,
                RadiusY = 3,
                Fill = new SolidColorBrush(ColorFor(days[i].Level))
            };

            Grid.SetColumn(cell, position / 7);
            Grid.SetRow(cell, position % 7);
            ToolTipService.SetToolTip(cell, $"{days[i].Day:dd.MM.yyyy} · {days[i].Xp} XP · {days[i].Reviews} Antworten");
            _grid.Children.Add(cell);
        }
    }

    private static Color ColorFor(int level) => level switch
    {
        <= 0 => Color.FromArgb(28, 128, 128, 128),
        1 => Color.FromArgb(70, 53, 196, 138),
        2 => Color.FromArgb(120, 53, 196, 138),
        3 => Color.FromArgb(180, 53, 196, 138),
        _ => Color.FromArgb(240, 53, 196, 138)
    };
}
