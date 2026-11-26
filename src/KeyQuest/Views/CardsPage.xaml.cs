using KeyQuest.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace KeyQuest.Views;

public sealed partial class CardsPage : Page
{
    public CardsViewModel ViewModel { get; }

    public CardsPage()
    {
        ViewModel = new CardsViewModel(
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
        ViewModel.Start(e.Parameter as string ?? "flash");
    }

    private void Reveal_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        ViewModel.RevealCommand.Execute(null);
        args.Handled = true;
    }

    private void Unknown_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        ViewModel.UnknownCommand.Execute(null);
        args.Handled = true;
    }

    private void Known_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        ViewModel.KnownCommand.Execute(null);
        args.Handled = true;
    }
}
