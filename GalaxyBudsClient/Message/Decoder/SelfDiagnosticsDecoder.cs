using System;
using GalaxyBudsClient.Generated.Model.Attributes;
using GalaxyBudsClient.Model.Constants;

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
        if (msg.Payload.Length < 4 || msg.Payload[2] == 0)
            return;

        Command = (SelfDiagnosticsCommands)BitConverter.ToUInt16(msg.Payload, 0);
        Value = msg.Payload[3];
    }
}
