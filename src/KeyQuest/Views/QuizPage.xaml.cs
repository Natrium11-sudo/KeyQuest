using KeyQuest.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace KeyQuest.Views;

public sealed partial class QuizPage : Page
{
    public QuizViewModel ViewModel { get; }

    public QuizPage()
    {
        ViewModel = new QuizViewModel(
            App.Services.Shortcuts,
            App.Services.Progress,
            App.Services.Gamification,
            App.Services.Settings,
            App.Services.Feedback);

        InitializeComponent();
        Loaded += (_, _) => Focus(FocusState.Programmatic);
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ViewModel.Start(e.Parameter as string);
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        ViewModel.Stop();
    }

    private void Option_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is QuizOption option)
        {
            ViewModel.Select(option);
        }
    }

    private void Select1_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        ViewModel.SelectIndex(0);
        args.Handled = true;
    }

    private void Select2_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        ViewModel.SelectIndex(1);
        args.Handled = true;
    }

    private void Select3_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        ViewModel.SelectIndex(2);
        args.Handled = true;
    }

    private void Select4_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        ViewModel.SelectIndex(3);
        args.Handled = true;
    }
}
