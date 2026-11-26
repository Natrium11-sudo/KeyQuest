using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace KeyQuest.ViewModels;

public partial class QuizOption : ObservableObject
{
    private static readonly SolidColorBrush NeutralBackground = new(Color.FromArgb(16, 128, 128, 128));
    private static readonly SolidColorBrush NeutralBorder = new(Color.FromArgb(55, 128, 128, 128));
    private static readonly SolidColorBrush CorrectBackground = new(Color.FromArgb(45, 53, 196, 138));
    private static readonly SolidColorBrush CorrectBorder = new(Color.FromArgb(210, 53, 196, 138));
    private static readonly SolidColorBrush WrongBackground = new(Color.FromArgb(45, 214, 69, 69));
    private static readonly SolidColorBrush WrongBorder = new(Color.FromArgb(210, 214, 69, 69));

    public QuizOption(string keys, string text, bool isCorrect)
    {
        Keys = keys;
        Text = text;
        IsCorrect = isCorrect;
    }

    public string Keys { get; }
    public string Text { get; }
    public bool IsCorrect { get; }

    [ObservableProperty] private bool isEnabled = true;
    [ObservableProperty] private Brush background = NeutralBackground;
    [ObservableProperty] private Brush borderBrush = NeutralBorder;
    [ObservableProperty] private string icon = string.Empty;
    [ObservableProperty] private bool showIcon;

    public void Mark(bool correctAnswer, bool selected)
    {
        IsEnabled = false;

        if (correctAnswer)
        {
            Background = CorrectBackground;
            BorderBrush = CorrectBorder;
            Icon = "\uE73E";
            ShowIcon = true;
        }
        else if (selected)
        {
            Background = WrongBackground;
            BorderBrush = WrongBorder;
            Icon = "\uE711";
            ShowIcon = true;
        }
    }
}
