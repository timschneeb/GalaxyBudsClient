using GalaxyBudsClient.Generated.Model.Attributes;

namespace GalaxyBudsClient.Message.Encoder;

[MessageEncoder(MsgIds.SET_HOT_COMMAND)]
public class VoiceCommandsEncoder : BaseMessageEncoder
{
    // Subcommand 1 toggles recognition using the language already installed on the earbuds.
    internal const byte SetStatus = 0x01;
    public bool Enabled { get; init; }

    public override SppMessage Encode() =>
        new(MsgIds.SET_HOT_COMMAND, MsgTypes.Request, [SetStatus, (byte)(Enabled ? 1 : 0)], TargetModel);
}
