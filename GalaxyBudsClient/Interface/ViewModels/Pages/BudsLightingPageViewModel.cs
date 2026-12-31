using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia.Controls;
using GalaxyBudsClient.Generated.I18N;
using GalaxyBudsClient.Interface.Pages;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;
using GalaxyBudsClient.Platform;
using GalaxyBudsClient.Utils.Interface;
using ReactiveUI;

namespace GalaxyBudsClient.Interface.ViewModels.Pages;

public partial class BudsLightingPageViewModel : SubPageViewModelBase
{
    public BudsLightingPageViewModel()
    {
        if (DeviceMessageCache.Instance.ExtendedStatusUpdate?.LightingStyle is { } style)
        {
            LightingStyle = style;
        }

        SppMessageReceiver.Instance.BudsLightingUpdated += OnBudsLightingUpdated;
        SppMessageReceiver.Instance.ExtendedStatusUpdate += OnExtendedStatusUpdate;
        DeviceMessageCache.Instance.Cleared += OnCacheCleared;
        Loc.LanguageUpdated += () => this.RaisePropertyChanged(nameof(LightingStateText));
        PropertyChanged += OnPropertyChanged;
    }

    private void OnCacheCleared()
    {
        IsLightingOn = false;
        LightingState = BudsLightingState.Unknown;
        this.RaisePropertyChanged(nameof(LightingStateText));
    }

    private void OnBudsLightingUpdated(object? sender, BudsLightingSyncDecoder e)
    {
        IsLightingOn = e.State == BudsLightingState.On;
        LightingState = e.State;
        this.RaisePropertyChanged(nameof(LightingStateText));
    }

    private void OnExtendedStatusUpdate(object? sender, ExtendedStatusUpdateDecoder e)
    {
        if (e.TargetModel != BluetoothImpl.Instance.CurrentModel ||
            !BluetoothImpl.Instance.DeviceSpec.Supports(Features.BudsLighting) ||
            e.LightingStyle is not { } style)
        {
            return;
        }

        using var _ = SuppressChangeNotifications();
        LightingStyle = style;
    }

    private async void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(LightingStyle) ||
            !BluetoothImpl.Instance.DeviceSpec.Supports(Features.BudsLighting) ||
            DeviceMessageCache.Instance.ExtendedStatusUpdate is not { } status)
        {
            return;
        }

        await BluetoothImpl.Instance.SendAsync(new LockTouchpadEncoder
        {
            LockAll = status.TouchpadLock,
            TapOn = status.SingleTapOn,
            DoubleTapOn = status.DoubleTapOn,
            TripleTapOn = status.TripleTapOn,
            HoldTapOn = status.TouchHoldOn,
            DoubleTapCallOn = status.DoubleTapForCallOn,
            HoldTapCallOn = status.TouchHoldOnForCallOn,
            SwipeOn = status.SwipeOn,
            LightingStyle = LightingStyle
        });
    }

    public async Task TurnOffLightingAsync()
    {
        if (!BluetoothImpl.Instance.DeviceSpec.Supports(Features.BudsLighting))
        {
            return;
        }

        await BluetoothImpl.Instance.SendAsync(new BudsLightingSyncEncoder
        {
            Enabled = false
        });
    }

    [Reactive] private bool _isLightingOn;
    [Reactive] private BudsLightingState _lightingState = BudsLightingState.Unknown;
    [Reactive] private BudsLightingStyle _lightingStyle = BudsLightingStyle.Steady;

    public string LightingStateText => LightingState switch
    {
        BudsLightingState.On => Strings.BudsLightingStateOn,
        BudsLightingState.Off => Strings.BudsLightingStateOff,
        BudsLightingState.LowBattery or BudsLightingState.LowBatteryCritical => Strings.BudsLightingStateLowBattery,
        _ => Strings.BudsLightingStateUnknown
    };

    public BudsLightingStyle[] LightingStyles => Enum.GetValues<BudsLightingStyle>();

    public override string TitleKey => Keys.BudsLightingHeader;
    public override Control CreateView() => new BudsLightingPage { DataContext = this };
}
