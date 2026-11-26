using KeyQuest.Core.Logic;
using KeyQuest.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace KeyQuest.Views;

public sealed partial class DrillPage : Page
{
    public DrillViewModel ViewModel { get; }

    public DrillPage()
    {
        ViewModel = new DrillViewModel(
            App.Services.Shortcuts,
            App.Services.Progress,
            App.Services.Gamification,
            App.Services.Settings,
            App.Services.Feedback);

        InitializeComponent();
        Loaded += (_, _) => Focus(FocusState.Programmatic);
        Unloaded += (_, _) => ViewModel.Dispose();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ViewModel.Start();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        ViewModel.Stop();
    }

    private void Page_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        // Nach dem Ende normale Tastaturnavigation (Tab, Enter) zulassen.
        if (!ViewModel.IsRunning)
        {
            return;
        }

        var modifiers = VirtualKeyMapper.GetModifiers();

        if (VirtualKeyMapper.IsModifier(e.Key))
        {
            ViewModel.UpdatePressed(modifiers);
            e.Handled = true;
            return;
        }

        var key = VirtualKeyMapper.ToDrillKey(e.Key);
        if (key == DrillKey.None)
        {
            e.Handled = true;
            return;
        }

        ViewModel.HandleKey(key, modifiers);
        e.Handled = true;
    }

    private void Page_KeyUp(object sender, KeyRoutedEventArgs e)
    {
        if (VirtualKeyMapper.IsModifier(e.Key))
        {
            ViewModel.UpdatePressed(VirtualKeyMapper.GetModifiers());
            e.Handled = true;
        }
    }

    private void Skip_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SkipCommand.Execute(null);
        Focus(FocusState.Programmatic);
    }

    private void Restart_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.RestartCommand.Execute(null);
        Focus(FocusState.Programmatic);
    }
}
