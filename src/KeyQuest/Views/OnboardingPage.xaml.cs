using KeyQuest.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace KeyQuest.Views;

public sealed partial class OnboardingPage : Page
{
    public OnboardingViewModel ViewModel { get; }

    public OnboardingPage()
    {
        ViewModel = new OnboardingViewModel(App.Services.Shortcuts, App.Services.Settings);
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ViewModel.Load();
    }

    private void Persona_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string persona })
        {
            ViewModel.SelectPersona(persona);
        }
    }
}
