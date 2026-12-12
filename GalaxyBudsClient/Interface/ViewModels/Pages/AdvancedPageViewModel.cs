using System.ComponentModel;
using System.Globalization;
using Avalonia.Controls;
using FluentIcons.Common;
using GalaxyBudsClient.Generated.I18N;
using GalaxyBudsClient.Interface.Pages;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;
using GalaxyBudsClient.Platform;
using GalaxyBudsClient.Utils.Interface;

namespace GalaxyBudsClient.Interface.ViewModels.Pages;

public partial class AdvancedPageViewModel : MainPageViewModelBase
{
    public override Control CreateView() => new AdvancedPage { DataContext = this };

    public AdvancedPageViewModel()
    {
        SppMessageReceiver.Instance.ExtendedStatusUpdate += OnExtendedStatusUpdate;
        SppMessageReceiver.Instance.VoiceCommandsUpdated += (_, enabled) => SyncSettings(() => IsVoiceCommandsEnabled = enabled);
        Loc.LanguageUpdated += UpdateVoiceCommandsDescription;
        PropertyChanged += OnPropertyChanged;
    }

    private void OnExtendedStatusUpdate(object? sender, ExtendedStatusUpdateDecoder e)
    {
        SyncSettings(() =>
        {
            if (e.TargetModel == Models.Buds4Pro)
            {
                _voiceLanguage = e.HotCommandLanguage;
                UpdateVoiceCommandsDescription();
                IsVoiceCommandsEnabled = e.HotCommandEnabled;
            }
            IsSidetoneEnabled = e.SideToneEnabled;
            IsPassthroughEnabled = e.RelieveAmbient;
            IsSeamlessConnectionEnabled = e.SeamlessConnectionEnabled;
            IsCallpathControlEnabled = e.CallPathControl;
            IsExtraClearCallEnabled = e.ExtraClearCallSound;
            IsAdjustSoundSyncEnabled = e.AdjustSoundSync;
        });
    }

    private void SyncSettings(System.Action update)
    {
        _syncingSettings = true;
        try { update(); }
        finally { _syncingSettings = false; }
    }

    private void UpdateVoiceCommandsDescription()
    {
        // VoiceCommandLanguageList IDs differ from Bixby wake-up language IDs.
        var language = _voiceLanguage < VoiceLocales.Length
            ? CultureInfo.GetCultureInfo(VoiceLocales[_voiceLanguage]).NativeName
            : Strings.Unknown;
        VoiceCommandsDescription = string.Format(Strings.AdvVoiceCommandsDesc, language);
    }

    private async void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_syncingSettings)
            return;

        switch (e.PropertyName)
        {
            case nameof(IsVoiceCommandsEnabled) when BluetoothImpl.Instance.DeviceSpec.Supports(Features.VoiceCommands):
                await BluetoothImpl.Instance.SendAsync(new VoiceCommandsEncoder { Enabled = IsVoiceCommandsEnabled });
                break;
            case nameof(IsSeamlessConnectionEnabled):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.SET_SEAMLESS_CONNECTION, !IsSeamlessConnectionEnabled);
                break;
            case nameof(IsPassthroughEnabled):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.PASS_THROUGH, IsPassthroughEnabled);
                break;
            case nameof(IsSidetoneEnabled):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.SET_SIDETONE, IsSidetoneEnabled);
                break; 
            case nameof(IsCallpathControlEnabled):
                // Boolean value has to be inverted
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.SET_CALL_PATH_CONTROL, !IsCallpathControlEnabled);
                break;
            case nameof(IsExtraClearCallEnabled):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.EXTRA_CLEAR_SOUND_CALL, IsExtraClearCallEnabled);
                break;
            case nameof(IsAdjustSoundSyncEnabled):
                await BluetoothImpl.Instance.SendRequestAsync(MsgIds.ADJUST_SOUND_SYNC, IsAdjustSoundSyncEnabled);
                break;
        }
    }

    private static readonly string[] VoiceLocales =
    [
        "en-US", "ko-KR", "en-GB", "en-IN", "pt-BR", "zh-CN", "ar", "de-DE", "fr-FR",
        "tr-TR", "es-MX", "nl-NL", "fr-CA", "it-IT", "en-AU", "pl-PL", "es-ES"
    ];
    private byte _voiceLanguage = byte.MaxValue;
    private bool _syncingSettings;
    [Reactive] private bool _isVoiceCommandsEnabled;
    [Reactive] private string _voiceCommandsDescription = string.Empty;
    [Reactive] private bool _isSeamlessConnectionEnabled;
    [Reactive] private bool _isPassthroughEnabled;
    [Reactive] private bool _isSidetoneEnabled;
    [Reactive] private bool _isCallpathControlEnabled;
    [Reactive] private bool _isExtraClearCallEnabled;
    [Reactive] private bool _isAdjustSoundSyncEnabled;

    public override string TitleKey => Keys.MainpageAdvanced;
    public override Symbol IconKey => Symbol.WrenchScrewdriver;
    public override bool ShowsInFooter => false;
}

