using System;
using GalaxyBudsClient.Generated.Model.Attributes;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;

namespace GalaxyBudsClient.Message.Decoder;

[MessageDecoder(MsgIds.SELF_DIAGNOSTICS)]
public class SelfDiagnosticsDecoder : BaseMessageDecoder
{
    public SelfDiagnosticsCommands? Command { get; }
    /// <summary>
    /// Test result, or the earbud that answered (1 = left, 0 = right), depending on the command
    /// </summary>
    public byte? Value { get; }

    public Devices? Side => Value switch
    {
        1 => Devices.L,
        0 => Devices.R,
        _ => null
    };

    public SelfDiagnosticsDecoder(SppMessage msg) : base(msg)
    {
        // Older models use this id for the microphone test only
        if (DeviceSpec.Supports(Features.SelfDiagnosisLegacy) || msg.Payload.Length < 4 || msg.Payload[2] == 0)
            return;

        Command = (SelfDiagnosticsCommands)BitConverter.ToUInt16(msg.Payload, 0);
        Value = msg.Payload[3];
    }

    /// <summary>
    /// Response of older models, which use one message id per command
    /// </summary>
    protected SelfDiagnosticsDecoder(SppMessage msg, SelfDiagnosticsCommands command, bool isValid = true) : base(msg)
    {
        // Other models use the same ids for something else
        if (!DeviceSpec.Supports(Features.SelfDiagnosisLegacy) || msg.Payload.Length < 1 || !isValid)
            return;

        Command = command;
        Value = msg.Payload[0];
    }
}

[MessageDecoder(MsgIds.SD_CABLE_CHARGING)]
public class SelfDiagnosticsWiredChargingDecoder(SppMessage msg)
    : SelfDiagnosticsDecoder(msg, SelfDiagnosticsCommands.WiredCharging);

[MessageDecoder(MsgIds.SD_WIRELESS_CHARGING)]
public class SelfDiagnosticsWirelessChargingDecoder(SppMessage msg)
    : SelfDiagnosticsDecoder(msg, SelfDiagnosticsCommands.WirelessCharging);

[MessageDecoder(MsgIds.SD_SPEAKER_RES)]
public class SelfDiagnosticsSpeakerDecoder(SppMessage msg)
    : SelfDiagnosticsDecoder(msg, SelfDiagnosticsCommands.SpeakerFinished);

/// <summary>
/// Touches are also reported outside the diagnosis, but without the 0xFE
/// </summary>
[MessageDecoder(MsgIds.TOUCH_ON_BUDS)]
public class SelfDiagnosticsTouchDecoder(SppMessage msg)
    : SelfDiagnosticsDecoder(msg, SelfDiagnosticsCommands.TouchDetected, msg.Payload is [_, 0xFE, ..]);
