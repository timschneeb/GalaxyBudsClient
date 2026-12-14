using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia.Controls;
using GalaxyBudsClient.Generated.I18N;
using GalaxyBudsClient.Interface.Pages;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Model;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;
using GalaxyBudsClient.Platform;

namespace GalaxyBudsClient.Interface.ViewModels.Pages;

public partial class AmbientCustomizePageViewModel : SubPageViewModelBase
{
    public override Control CreateView() => new AmbientCustomizePage { DataContext = this };
    
    public AmbientCustomizePageViewModel()
    {
        SppMessageReceiver.Instance.ExtendedStatusUpdate += OnExtendedStatusUpdate;
        SppMessageReceiver.Instance.BaseUpdate += (_, status) =>
            IsWearingEarbud = status.WearState != LegacyWearStates.None;
        DeviceMessageCache.Instance.Cleared += ResetSettings;
        
        PropertyChanged += OnPropertyChanged;
        UpdateVolumeSliders();
    }

    private void ResetSettings()
    {
        HasAmbientSettings = false;
        IsWearingEarbud = false;
        IsAmbientCustomizationEnabled = false;
        IsVoiceBoostEnabled = false;
        UpdateVolumeSliders();
    }

    private void UpdateVolumeSliders()
    {
        var spec = BluetoothImpl.Instance.DeviceSpec;
        var maxLevel = spec.MaximumAmbientVolume;
        
        var extraLoud = spec.Supports(Features.AmbientExtraLoud) && IsAmbientExtraLoudEnabled;
        if (extraLoud)
            maxLevel += 1;
        
        MaximumLeftRightAmbientSoundVolume =
            spec.Supports(Features.AmbientCustomizeLegacy) || spec.Supports(Features.AmbientVoiceBoost) || extraLoud ? 4 : 2;
        
        MaximumAmbientSoundVolume = maxLevel;
        
        // Workaround: Use the setter to retrigger the converter 
        AmbientSoundVolume = AmbientSoundVolume;
    }
    
    private async void OnPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (_syncing || !HasAmbientSettings || !BluetoothImpl.Instance.DeviceSpec.Supports(Features.AmbientSound))
            return;

        switch (args.PropertyName)
        {
            case nameof(AmbientSoundVolume):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.AMBIENT_VOLUME, (byte)AmbientSoundVolume);
                break;
            case nameof(IsAmbientVoiceFocusEnabled):
                await BluetoothImpl.Instance.SendRequestAsync((MsgIds)LegacyMsgIds.AMBIENT_VOICE_FOCUS, IsAmbientVoiceFocusEnabled);
                break;
            case nameof(IsAmbientExtraLoudEnabled):
                UpdateVolumeSliders();
                
                if (IsAmbientExtraLoudEnabled || AmbientSoundVolume >= 3)
                    AmbientSoundVolume = MaximumAmbientSoundVolume;
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.EXTRA_HIGH_AMBIENT, IsAmbientExtraLoudEnabled);
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.AMBIENT_VOLUME, (byte)AmbientSoundVolume);
                break;
            case nameof(IsVoiceBoostEnabled) when IsWearingEarbud && IsAmbientCustomizationEnabled &&
                BluetoothImpl.Instance.DeviceSpec.Supports(Features.AmbientVoiceBoost):
                _voiceBoost = (byte)(IsVoiceBoostEnabled ? 1 : 0);
                await SendCustomizationAsync();
                break;
            case nameof(AmbientNoiseReduction) when IsWearingEarbud && IsAmbientCustomizationEnabled &&
                IsVoiceBoostEnabled && AmbientNoiseReduction is >= 0 and <= 14 &&
                BluetoothImpl.Instance.DeviceSpec.Supports(Features.AmbientVoiceBoost):
                _noiseReduction = (byte)AmbientNoiseReduction;
                await SendCustomizationAsync();
                break;
            case nameof(IsAmbientCustomizationEnabled) or nameof(AmbientSoundTone) or
                nameof(AmbientSoundVolumeLeft) or nameof(AmbientSoundVolumeRight):
                await SendCustomizationAsync();
                break;
        }
    }

    private Task SendCustomizationAsync()
    {
        if (!HasAmbientSettings || !BluetoothImpl.Instance.DeviceSpec.Supports(Features.AmbientCustomize))
            return Task.CompletedTask;

        return BluetoothImpl.Instance.SendAsync(new CustomizeAmbientEncoder
        {
            IsEnabled = IsAmbientCustomizationEnabled,
            AmbientVolumeLeft = (byte)AmbientSoundVolumeLeft,
            AmbientVolumeRight = (byte)AmbientSoundVolumeRight,
            AmbientTone = (byte)AmbientSoundTone,
            Beamforming = _beamforming,
            VoiceBoost = _voiceBoost,
            NoiseReductionLevel = _noiseReduction
        });
    }
    
    private void OnExtendedStatusUpdate(object? sender, ExtendedStatusUpdateDecoder e)
    {
        if (e.TargetModel != BluetoothImpl.Instance.CurrentModel)
            return;

        _syncing = true;
        try
        {
            IsAmbientVoiceFocusEnabled = e.AmbientSoundMode == AmbientTypes.VoiceFocus;
            IsAmbientExtraLoudEnabled = e.ExtraHighAmbientEnabled;
            UpdateVolumeSliders();
            AmbientSoundVolume = e.AmbientSoundVolume;
            AmbientSoundTone = e.AmbientCustomSoundTone;
            AmbientSoundVolumeLeft = e.AmbientCustomVolumeLeft;
            AmbientSoundVolumeRight = e.AmbientCustomVolumeRight;
            IsAmbientCustomizationEnabled = e.AmbientCustomVolumeOn && BluetoothImpl.Instance.DeviceSpec.Supports(Features.AmbientCustomize);

            // Preserve the original bytes when only a different field is edited.
            _beamforming = e.AmbientBeamforming;
            _voiceBoost = e.HearingTestValue;
            _noiseReduction = e.CustomizeNoiseReductionLevel;
            IsVoiceBoostEnabled = e.CustomizeConversationBoost;
            AmbientNoiseReduction = Math.Min((int)_noiseReduction, 14);
            HasAmbientSettings = BluetoothImpl.Instance.DeviceSpec.Supports(Features.AmbientSound);
        }
        finally
        {
            _syncing = false;
        }
    }

    protected override void OnEventReceived(Event type, object? parameter)
    {
        if (!BluetoothImpl.Instance.DeviceSpec.Supports(Features.AmbientSound))
            return;

        switch (type)
        {
            case Event.AmbientVolumeUp:
                EventDispatcher.Instance.Dispatch(Event.SetNoiseControlState, NoiseControlModes.AmbientSound);
     
                if (IsAmbientCustomizationEnabled)
                {
                    if (AmbientSoundVolumeLeft < MaximumLeftRightAmbientSoundVolume)
                        AmbientSoundVolumeLeft += 1;
                    if (AmbientSoundVolumeRight < MaximumLeftRightAmbientSoundVolume)
                        AmbientSoundVolumeRight += 1;
                }
                else
                {
                    if (AmbientSoundVolume < MaximumAmbientSoundVolume)
                        AmbientSoundVolume += 1;
                }
                EventDispatcher.Instance.Dispatch(Event.UpdateTrayIcon);
                break;
            case Event.AmbientVolumeDown:
                if (IsAmbientCustomizationEnabled)
                {
                    if (AmbientSoundVolumeLeft <= 0 && AmbientSoundVolumeRight <= 0)
                    {
                        EventDispatcher.Instance.Dispatch(Event.SetNoiseControlState, NoiseControlModes.Off);
                    }
                    else
                    {
                        EventDispatcher.Instance.Dispatch(Event.SetNoiseControlState, NoiseControlModes.AmbientSound);
                        if (AmbientSoundVolumeLeft > 0)
                            AmbientSoundVolumeLeft -= 1;
                        if (AmbientSoundVolumeRight > 0)
                            AmbientSoundVolumeRight -= 1;
                    }
                }
                else
                {
                    if (AmbientSoundVolume <= 0)
                    {
                        EventDispatcher.Instance.Dispatch(Event.SetNoiseControlState, NoiseControlModes.Off);
                    }
                    else
                    {
                        EventDispatcher.Instance.Dispatch(Event.SetNoiseControlState, NoiseControlModes.AmbientSound);
                        AmbientSoundVolume -= 1;
                    }
                }
                EventDispatcher.Instance.Dispatch(Event.UpdateTrayIcon);
                break;
            case Event.SetAmbientSoundVolume:
                if (parameter is int level)
                {
                    var clamped = Math.Clamp(level, 0, MaximumAmbientSoundVolume);
                    var alreadySet = AmbientSoundVolume == clamped;
                    AmbientSoundVolume = clamped;

                    // D-Bus callers wait for an acknowledgement. If the value did not
                    // change, no command would be sent, so force a refresh here.
                    if (alreadySet)
                        _ = BluetoothImpl.Instance.SendRequestAsync(MsgIds.AMBIENT_VOLUME, (byte)clamped);
                }
                break;
        }
    }

    [Reactive] private int _ambientSoundVolume;
    [Reactive] private bool _isAmbientExtraLoudEnabled;
    [Reactive] private bool _isAmbientVoiceFocusEnabled;
    [Reactive] private bool _isAmbientCustomizationEnabled;
    [Reactive] private int _ambientSoundVolumeLeft;
    [Reactive] private int _ambientSoundVolumeRight;
    [Reactive] private int _ambientSoundTone;
    [Reactive] private int _maximumAmbientSoundVolume;
    [Reactive] private int _maximumLeftRightAmbientSoundVolume;
    [Reactive] private bool _isWearingEarbud;
    [Reactive] private bool _hasAmbientSettings;
    [Reactive] private bool _isVoiceBoostEnabled;
    [Reactive] private int _ambientNoiseReduction;
    private bool _syncing;
    private byte _beamforming;
    private byte _voiceBoost;
    private byte _noiseReduction;
    
    public override string TitleKey => Keys.NcAsHeader;
}
