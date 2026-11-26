using KeyQuest.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace KeyQuest.Views;

public sealed partial class LearnPage : Page
{
    public LearnViewModel ViewModel { get; }

    public LearnPage()
    {
        ViewModel = new LearnViewModel(App.Services.Shortcuts, App.Services.Progress, App.Services.Settings);
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ViewModel.Load();
    }

    private void ModeCard_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not string route)
        {
            return;
        }

        switch (route)
        {
            case "cards-flash":
                NavigationService.Go(Route.Cards, "flash");
                break;
            case "cards-review":
                NavigationService.Go(Route.Cards, "review");
                break;
            case "quiz":
                NavigationService.Go(Route.Quiz, "tier");
                break;
            case "drill":
                NavigationService.Go(Route.Drill);
                break;
        }
    }
}
