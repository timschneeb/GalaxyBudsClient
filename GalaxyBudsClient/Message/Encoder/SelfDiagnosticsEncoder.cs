using GalaxyBudsClient.Generated.Model.Attributes;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Message.Encoder;

/// <summary>
/// Self diagnosis request of Buds3 and later. Older models use one message id per test instead.
/// </summary>
[MessageEncoder(MsgIds.SELF_DIAGNOSTICS)]
public class SelfDiagnosticsEncoder : BaseMessageEncoder
{
    public SelfDiagnosticsCommands Command { get; init; }
    public Devices? Side { get; init; }

    public override SppMessage Encode()
    {
        // Command (LE), data length, data. The official app fills up empty requests with 0xFF.
        return new SppMessage(MsgIds.SELF_DIAGNOSTICS, MsgTypes.Request,
        [
            (byte)Command,
            (byte)((ushort)Command >> 8),
            (byte)(Side == null ? 0 : 1),
            Side switch
            {
                Devices.L => 1,
                Devices.R => 0,
                _ => 0xFF
            }
        ], TargetModel);
    }
}
