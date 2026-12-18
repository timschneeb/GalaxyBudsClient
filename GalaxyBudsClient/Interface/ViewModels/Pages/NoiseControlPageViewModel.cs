using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Threading;
using FluentIcons.Common;
using GalaxyBudsClient.Generated.I18N;
using GalaxyBudsClient.Interface.Pages;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Message.Parameter;
using GalaxyBudsClient.Model;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;
using GalaxyBudsClient.Platform;

namespace GalaxyBudsClient.Interface.ViewModels.Pages;

public partial class NoiseControlPageViewModel : MainPageViewModelBase
{
    public override Control CreateView() => new NoiseControlPage { DataContext = this };
    private int _suppressorCounter;
    
    public NoiseControlPageViewModel()
    {
        SppMessageReceiver.Instance.ExtendedStatusUpdate += OnExtendedStatusUpdate;
        DeviceMessageCache.Instance.Cleared += () => SetNoiseMonitor(null, false);
        SppMessageReceiver.Instance.AncLevelUpdated += (_, level) =>
        {
            _suppressorCounter++;
            AncLevel = level + 1;
            _suppressorCounter--;
        };
        SppMessageReceiver.Instance.NoiseMonitorUpdated += (_, settings) =>
        {
            _suppressorCounter++;
            SetNoiseMonitor(settings.ResponseLevel, settings.LoudSoundReduction);
            _suppressorCounter--;
        };
        SppMessageReceiver.Instance.AncEnabledUpdateResponse += (_, enabled) =>
        {
            _suppressorCounter++;
            IsAncEnabled = enabled;
            _suppressorCounter--;
        };
        SppMessageReceiver.Instance.AmbientEnabledUpdateResponse += (_, enabled) =>
        {
            _suppressorCounter++;
            IsAmbientSoundEnabled = enabled;
            _suppressorCounter--;
        };
        SppMessageReceiver.Instance.NoiseControlUpdateResponse += (_, mode) =>
        {
            _suppressorCounter++;
            SetNoiseControlMode(mode);
            _suppressorCounter--;
        };
        SppMessageReceiver.Instance.AcknowledgementResponse += (_, ack) =>
        {
            _suppressorCounter++;
            switch (ack.Id)
            {
                case MsgIds.NOISE_CONTROLS:
                    if(ack.Parameters is SimpleAckParameter param)
                        SetNoiseControlMode((NoiseControlModes)param.Value);
                    break;
            }

            _suppressorCounter--;
        };

        PropertyChanged += OnPropertyChanged;
    }

    private void OnExtendedStatusUpdate(object? sender, ExtendedStatusUpdateDecoder e)
    {
        _suppressorCounter++;
        if (BluetoothImpl.Instance.DeviceSpec.Supports(Features.NoiseControl))
        {
            IsAmbientSoundEnabled = e.NoiseControlMode == NoiseControlModes.AmbientSound;
            IsAncEnabled = e.NoiseControlMode == NoiseControlModes.NoiseReduction;
            IsAdaptiveEnabled = e.NoiseControlMode == NoiseControlModes.Adaptive;
        }
        else
        {
            IsAmbientSoundEnabled = e.AmbientSoundEnabled;
            IsAncEnabled = e.NoiseCancelling;
            IsAdaptiveEnabled = false;
        }

        IsAncLevelHigh = e.NoiseReductionLevel == 1;
        if (e.NoiseReductionLevel <= 4)
            AncLevel = e.NoiseReductionLevel + 1;
        IsNcWithOneEarbudAllowed = e.NoiseControlsWithOneEarbud;
        IsVoiceDetectEnabled = e.DetectConversations;
        IsAdaptiveVolumeEnabled = e.AdaptiveVolumeEnabled;
        IsSirenDetectEnabled = e.SirenDetect;
        SetNoiseMonitor(e.AdaptiveResponseLevel, e.LoudSoundReductionEnabled);
        IsAutoPauseEnabled = e.AutoPauseResume;
        VoiceDetectTimeout = e.DetectConversationsDuration switch
        {
            1 => VoiceDetectTimeouts.Sec10,
            2 => VoiceDetectTimeouts.Sec15,
            _ => VoiceDetectTimeouts.Sec5
        };
        _suppressorCounter--;
    }

    private void SetNoiseMonitor(byte? level, bool enabled)
    {
        _adaptiveResponseLevel = level;
        HasNoiseMonitorSettings = level.HasValue;
        IsLoudSoundReductionEnabled = enabled;
    }

    private async void SendNoiseControlState()
    {
        if (BluetoothImpl.Instance.DeviceSpec.Supports(Features.NoiseControl))
        {
            await BluetoothImpl.Instance.SendRequestAsync(MsgIds.NOISE_CONTROLS, (byte)NoiseControlMode);
        }
        else
        {
            if (BluetoothImpl.Instance.DeviceSpec.Supports(Features.AmbientSound))
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.SET_AMBIENT_MODE, IsAmbientSoundEnabled);
            if (BluetoothImpl.Instance.DeviceSpec.Supports(Features.Anc))
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.SET_NOISE_REDUCTION, IsAncEnabled);
        }
        EventDispatcher.Instance.Dispatch(Event.UpdateTrayIcon);
    }

    private async void OnPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (_suppressorCounter > 0)
            return;

        switch (args.PropertyName)
        {
            case nameof(IsAmbientSoundEnabled) or nameof(IsAncEnabled) or nameof(IsAdaptiveEnabled):
                // Off / Ambient / ANC / Adaptive are mutually exclusive:
                // enabling one disables the others, then the new mode is sent.
                if (!EnsureExclusiveMode(args.PropertyName))
                {
                    SendNoiseControlState();
                }

                break;
            case nameof(IsAncLevelHigh):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.NOISE_REDUCTION_LEVEL, IsAncLevelHigh);
                break;
            case nameof(AncLevel) when AncLevel is >= 1 and <= 5 &&
                                       BluetoothImpl.Instance.DeviceSpec.Supports(Features.AncLevelSlider):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.NOISE_REDUCTION_LEVEL, (byte)(AncLevel - 1));
                break;
            case nameof(IsNcWithOneEarbudAllowed):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.SET_ANC_WITH_ONE_EARBUD, IsNcWithOneEarbudAllowed);
                break;
            case nameof(IsVoiceDetectEnabled):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.SET_DETECT_CONVERSATIONS, IsVoiceDetectEnabled);
                break;
            case nameof(IsAdaptiveVolumeEnabled):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.ADAPTIVE_EQ_VOLUME_CONTROL, IsAdaptiveVolumeEnabled);
                break;
            case nameof(IsSirenDetectEnabled):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.UASC_SIREN_DETECT, IsSirenDetectEnabled);
                break;
            case nameof(IsLoudSoundReductionEnabled) when _adaptiveResponseLevel is { } level &&
                BluetoothImpl.Instance.DeviceSpec.Supports(Features.LoudSoundReduction):
                await BluetoothImpl.Instance.SendAsync(new NoiseMonitorEncoder
                {
                    AdaptiveResponseLevel = level,
                    LoudSoundReduction = IsLoudSoundReductionEnabled
                });
                break;
            case nameof(IsAutoPauseEnabled):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.PAUSE_MEDIA_WHEN_ONE_BUD_REMOVED, IsAutoPauseEnabled);
                break;
            case nameof(VoiceDetectTimeout):
                var timeout = VoiceDetectTimeout switch
                {
                    VoiceDetectTimeouts.Sec5 => 0,
                    VoiceDetectTimeouts.Sec10 => 1,
                    _ => 2
                };
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.SET_DETECT_CONVERSATIONS_DURATION, (byte)timeout);
                break;
        }
    }

    public NoiseControlModes NoiseControlMode => IsAdaptiveEnabled
        ? NoiseControlModes.Adaptive
        : IsAmbientSoundEnabled
            ? NoiseControlModes.AmbientSound
            : IsAncEnabled
                ? NoiseControlModes.NoiseReduction
                : NoiseControlModes.Off;

    private void SetNoiseControlMode(NoiseControlModes mode)
    {
        IsAmbientSoundEnabled = mode == NoiseControlModes.AmbientSound;
        IsAncEnabled = mode == NoiseControlModes.NoiseReduction;
        IsAdaptiveEnabled = mode == NoiseControlModes.Adaptive;
    }

    /// <summary>
    /// Enforces that at most one of the three noise control modes is enabled.
    /// Returns true when another mode's property was reset as a consequence
    /// (its own PropertyChanged handler will send the final state); false when
    /// the caller should send the state itself.
    /// </summary>
    private bool EnsureExclusiveMode(string changedPropertyName)
    {
        if (IsAdaptiveEnabled && (IsAmbientSoundEnabled || IsAncEnabled))
        {
            if (changedPropertyName == nameof(IsAdaptiveEnabled))
            {
                IsAmbientSoundEnabled = false;
                IsAncEnabled = false;
            }
            else
            {
                IsAdaptiveEnabled = false;
            }

            return true;
        }

        if (IsAmbientSoundEnabled && IsAncEnabled)
        {
            if (changedPropertyName == nameof(IsAmbientSoundEnabled))
            {
                IsAncEnabled = false;
            }
            else
            {
                IsAmbientSoundEnabled = false;
            }

            return true;
        }

        return false;
    }

    protected override void OnEventReceived(Event e, object? arg)
    {
        Dispatcher.UIThread.Post(() =>
        {
            switch (e)
            {
                case Event.ToggleConversationDetect when EventDispatcher.CheckDeviceSupport(e):
                    IsVoiceDetectEnabled = !IsVoiceDetectEnabled;
                    break;
                case Event.AncToggle:
                    IsAncEnabled = !IsAncEnabled;
                    break;
                case Event.SwitchAncSensitivity:
                    if (BluetoothImpl.Instance.DeviceSpec.Supports(Features.AncLevelSlider))
                        AncLevel = AncLevel % 5 + 1;
                    else if (BluetoothImpl.Instance.DeviceSpec.Supports(Features.AncNoiseReductionLevels))
                        IsAncLevelHigh = !IsAncLevelHigh;
                    break;
                case Event.SwitchAncOne when EventDispatcher.CheckDeviceSupport(e):
                    IsNcWithOneEarbudAllowed = !IsNcWithOneEarbudAllowed;
                    break;
                case Event.AmbientToggle:
                    IsAmbientSoundEnabled = !IsAmbientSoundEnabled;
                    break;
                case Event.SetNoiseControlState:
                    if(arg is NoiseControlModes mode)
                    {
                        // Assignments inside SetNoiseControlMode each fire
                        // PropertyChanged, which would emit an intermediate
                        // mode (e.g. Off before Adaptive). Suppress them and
                        // send the final state exactly once. This also refreshes
                        // the state for D-Bus callers when nothing changed.
                        _suppressorCounter++;
                        SetNoiseControlMode(mode);
                        _suppressorCounter--;
                        SendNoiseControlState();
                    }
                    break;
            }
        });
    }

    [Reactive] private bool _isAmbientSoundEnabled;
    [Reactive] private bool _isAncEnabled;
    [Reactive] private bool _isAdaptiveEnabled;
    [Reactive] private bool _isAncLevelHigh;
    [Reactive] private int _ancLevel = 1;
    [Reactive] private bool _isNcWithOneEarbudAllowed;
    [Reactive] private bool _isVoiceDetectEnabled;
    [Reactive] private bool _isAdaptiveVolumeEnabled;
    [Reactive] private bool _isSirenDetectEnabled;
    [Reactive] private bool _isLoudSoundReductionEnabled;
    [Reactive] private bool _hasNoiseMonitorSettings;
    private byte? _adaptiveResponseLevel;
    [Reactive] private bool _isAutoPauseEnabled;
    [Reactive] private VoiceDetectTimeouts _voiceDetectTimeout;

    public override string TitleKey => Keys.MainpageNoise;
    public override Symbol IconKey => Symbol.HeadphonesSoundWave;
    public override bool ShowsInFooter => false;
}
