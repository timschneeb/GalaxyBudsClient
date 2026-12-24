using Avalonia.Interactivity;
using GalaxyBudsClient.Interface.ViewModels.Pages;

namespace GalaxyBudsClient.Interface.Pages;

public partial class BudsLightingPage : BasePage<BudsLightingPageViewModel>
{
    public BudsLightingPage()
    {
        InitializeComponent();
    }

    private void OnTurnOffBladeLightsClicked(object? sender, RoutedEventArgs e)
    {
        _ = ViewModel?.TurnOffLightingAsync();
    }
}
