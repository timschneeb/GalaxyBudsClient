using System;
using GalaxyBudsClient.Generated.Model.Attributes;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;

namespace GalaxyBudsClient.Message.Encoder;

/// <summary>
/// Self diagnosis request of Buds2 Pro and later
/// </summary>
[MessageEncoder(MsgIds.SELF_DIAGNOSTICS)]
public class SelfDiagnosticsEncoder : BaseMessageEncoder
{
    public SelfDiagnosticsCommands Command { get; init; }
    public Devices? Side { get; init; }

    public override SppMessage Encode()
    {
        // The official app fills up requests without a side with 0xFF
        byte side = Side switch
        {
            Devices.L => 1,
            Devices.R => 0,
            _ => 0xFF
        };

        if (DeviceSpec.Supports(Features.SelfDiagnosisLegacy))
            return new SppMessage(LegacyId, MsgTypes.Request, [side], TargetModel);

        // Command (LE), data length, data
        return new SppMessage(MsgIds.SELF_DIAGNOSTICS, MsgTypes.Request,
        [
            (byte)Command,
            (byte)((ushort)Command >> 8),
            (byte)(Side == null ? 0 : 1),
            side
        ], TargetModel);
    }

    private MsgIds LegacyId => Command switch
    {
        SelfDiagnosticsCommands.BatteryStatus => MsgIds.SD_BATTERY_STATUS,
        SelfDiagnosticsCommands.WiredCharging => MsgIds.SD_CABLE_CHARGING,
        SelfDiagnosticsCommands.WirelessCharging => MsgIds.SD_WIRELESS_CHARGING,
        SelfDiagnosticsCommands.TouchStart => MsgIds.SD_TOUCH_START,
        SelfDiagnosticsCommands.TouchStop => MsgIds.SD_TOUCH_STOP,
        SelfDiagnosticsCommands.SpeakerStart => MsgIds.SD_SPEAKER_START,
        SelfDiagnosticsCommands.SpeakerStop => MsgIds.SD_SPEAKER_STOP,
        _ => throw new InvalidOperationException($"{Command} has no message id on {TargetModel}")
    };
}
