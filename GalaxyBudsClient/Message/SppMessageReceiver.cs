using System;
using Avalonia.Threading;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Model;
using GalaxyBudsClient.Model.Config;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Platform;
using Serilog;

namespace GalaxyBudsClient.Message;

public class SppMessageReceiver
{
    private static SppMessageReceiver? _instance;
    private static readonly object SingletonPadlock = new();

    public static SppMessageReceiver Instance
    {
        get
        {
            lock (SingletonPadlock)
            {
                return _instance ??= new SppMessageReceiver();
            }
        }
    }

    public event EventHandler<BaseMessageDecoder>? AnyMessageDecoded;
    public event EventHandler<AcknowledgementDecoder>? AcknowledgementResponse;
    public event EventHandler<MeteringReportDecoder>? MeteringReportResponse;
    public event EventHandler<UsageReportDecoder>? UsageReportResponse;
    public event EventHandler<Usage2ReportDecoder>? Usage2ReportResponse;
    public event EventHandler<GetFmmConfigDecoder>? GetFmmConfigResponse;
    public event EventHandler<byte>? SetFmmConfigResponse;
    public event EventHandler<int>? ResetResponse;
    public event EventHandler<BatteryTypeDecoder>? BatteryTypeResponse;
    public event EventHandler<bool>? AmbientEnabledUpdateResponse;
    public event EventHandler<bool>? AncEnabledUpdateResponse;
    public event EventHandler<NoiseControlModes>? NoiseControlUpdateResponse;
    public event EventHandler<byte>? AncLevelUpdated;
    public event EventHandler<bool>? VoiceCommandsUpdated;
    public event EventHandler<bool>? AutomaticEarDetectionUpdated;
    public event EventHandler<(byte ResponseLevel, bool LoudSoundReduction)>? NoiseMonitorUpdated;
    public event EventHandler<string>? BuildStringResponse;
    public event EventHandler<DebugModeVersionDecoder>? VersionInfoResponse;
    public event EventHandler<DebugGetAllDataDecoder>? GetAllDataResponse;
    public event EventHandler<DebugSerialNumberDecoder>? SerialNumberResponse;
    public event EventHandler<CradleSerialNumberDecoder>? CradleSerialNumberResponse;
    public event EventHandler<SelfTestDecoder>? SelfTestResponse;
    public event EventHandler<TouchOptions>? OtherOption;
    public event EventHandler<ExtendedStatusUpdateDecoder>? ExtendedStatusUpdate;
    public event EventHandler<IBasicStatusUpdate>? BaseUpdate;
    public event EventHandler<StatusUpdateDecoder>? StatusUpdate;
    public event EventHandler<MuteUpdateDecoder>? FindMyGearMuteUpdate;
    public event EventHandler? FindMyGearStopped;
    public event EventHandler<BudsLightingSyncDecoder>? BudsLightingUpdated;
    public event EventHandler<FitTestDecoder>? FitTestResult;
    public event EventHandler<DebugSkuDecoder>? DebugSkuUpdate;
    public event EventHandler<HiddenCmdDataDecoder>? HiddenCmdData;

    public void MessageReceiver(object? sender, SppMessage e)
    {
        var device = (sender as BluetoothImpl)?.Device.Current;
        var decoder = e.CreateDecoder();
        Dispatcher.UIThread.InvokeAsync(() =>
        {
            // A device switch can happen while the old packet is in the UI queue.
            if (sender is BluetoothImpl && device != BluetoothImpl.Instance.Device.Current)
                return;

            DispatchEventByMessage(e, decoder);
            if(decoder != null)
                DispatchEventByDecoder(decoder);
        });
    }

    internal void DispatchEventByMessage(SppMessage msg, BaseMessageDecoder? decoder)
    {
        if (msg.Id == MsgIds.FIND_MY_EARBUDS_STOP)
            FindMyGearStopped?.Invoke(this, EventArgs.Empty);

        // Incoming acknowledgements can decode as MsgTypes.Request.
        if (msg.TargetModel is not (Models.Buds4Pro or Models.BudsOn) || msg.IsFragment)
            return;

        // Settings may arrive directly or as the echoed payload inside a 0x42 acknowledgement.
        var (id, payload) = decoder is AcknowledgementDecoder ack
            ? (ack.Id, ack.RawParameters)
            : (msg.Id, msg.Payload);
        switch (id)
        {
            case MsgIds.NOISE_REDUCTION_LEVEL when msg.TargetModel == Models.Buds4Pro && payload is [<= 4]:
                AncLevelUpdated?.Invoke(this, payload[0]);
                break;
            case MsgIds.SET_HOT_COMMAND when payload is [VoiceCommandsEncoder.SetStatus, <= 1]:
                VoiceCommandsUpdated?.Invoke(this, payload[1] == 1);
                break;
            case MsgIds.NOISE_MONITOR_SET when msg.TargetModel == Models.Buds4Pro && payload is [_, <= 1, _]:
                NoiseMonitorUpdated?.Invoke(this, (payload[0], payload[1] == 1));
                break;
            case MsgIds.LRDETECT when msg.TargetModel == Models.BudsOn && payload is [5, <= 1, _, _]:
                AutomaticEarDetectionUpdated?.Invoke(this, payload[1] == 1);
                break;
            case MsgIds.LRDETECT_SETTING_STATUS when msg.TargetModel == Models.BudsOn && payload is [<= 1]:
                AutomaticEarDetectionUpdated?.Invoke(this, payload[0] == 1);
                break;
        }
    }
    
    private void DispatchEventByDecoder(BaseMessageDecoder decoder)
    {
        AnyMessageDecoded?.Invoke(this, decoder);
        
        switch (decoder)
        {
            case AcknowledgementDecoder p:
                AcknowledgementResponse?.Invoke(this, p);
                break;
            case GetFmmConfigDecoder p:
                GetFmmConfigResponse?.Invoke(this, p);
                break;
            case SetFmmConfigDecoder p:
                SetFmmConfigResponse?.Invoke(this, p.Response);
                break;
            case UsageReportDecoder p:
                UsageReportResponse?.Invoke(this, p);
                break;
            case Usage2ReportDecoder p:
                Usage2ReportResponse?.Invoke(this, p);
                break;
            case MeteringReportDecoder p:
                MeteringReportResponse?.Invoke(this, p);
                break;
            case ResetResponseDecoder p:
                ResetResponse?.Invoke(this, p.ResultCode);
                break;
            case BatteryTypeDecoder p:
                BatteryTypeResponse?.Invoke(this, p);
                break;
            case AmbientModeUpdateDecoder p:
                AmbientEnabledUpdateResponse?.Invoke(this, p.Enabled);
                break;
            case DebugModeVersionDecoder p:
                VersionInfoResponse?.Invoke(this, p);
                break;
            case DebugBuildInfoDecoder p:
                BuildStringResponse?.Invoke(this, p.BuildString ?? "null");
                break;
            case DebugGetAllDataDecoder p:
                GetAllDataResponse?.Invoke(this, p);
                break;
            case DebugSerialNumberDecoder p:
                SerialNumberResponse?.Invoke(this, p);
                break;
            case CradleSerialNumberDecoder p:
                CradleSerialNumberResponse?.Invoke(this, p);
                break;
            case ExtendedStatusUpdateDecoder p:
                var device = BluetoothImpl.Instance.Device.Current;
                if (device != null) 
                    device.DeviceColor = p.DeviceColor;

                BaseUpdate?.Invoke(this, p);
                ExtendedStatusUpdate?.Invoke(this, p);
                break;
            case FitTestDecoder p:
                FitTestResult?.Invoke(this, p);
                break;
            case SelfTestDecoder p:
                SelfTestResponse?.Invoke(this, p);
                break;
            case SetOtherOptionDecoder p:
                OtherOption?.Invoke(this, p.OptionType);
                break;
            case StatusUpdateDecoder p:
                StatusUpdate?.Invoke(this, p);
                BaseUpdate?.Invoke(this, p);
                break;
            case MuteUpdateDecoder p:
                FindMyGearMuteUpdate?.Invoke(this, p);
                break;
            case BudsLightingSyncDecoder p:
                BudsLightingUpdated?.Invoke(this, p);
                break;
            case NoiseReductionModeUpdateDecoder p:
                AncEnabledUpdateResponse?.Invoke(this, p.Enabled);
                break;
            case NoiseControlUpdateDecoder p:
                NoiseControlUpdateResponse?.Invoke(this, p.Mode);
                break;
            case DebugSkuDecoder p:
                DebugSkuUpdate?.Invoke(this, p);
                break; 
            case HiddenCmdDataDecoder p:
                HiddenCmdData?.Invoke(this, p);
                break;
            case VoiceWakeupEventDecoder p:
                if (p.ResultCode == 1)
                {
                    Log.Debug("SppMessageHandler: Voice wakeup event received");
                    EventDispatcher.Instance.Dispatch(Settings.Data.BixbyRemapEvent);
                }
                break;
        }
    }

}
