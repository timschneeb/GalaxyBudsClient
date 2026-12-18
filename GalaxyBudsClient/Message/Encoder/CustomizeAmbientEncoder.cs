using GalaxyBudsClient.Generated.Model.Attributes;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Message.Encoder;

[MessageEncoder(MsgIds.CUSTOMIZE_AMBIENT_SOUND)]
public class CustomizeAmbientEncoder : BaseMessageEncoder
{
    public bool IsEnabled { get; init; }
    public byte AmbientVolumeLeft { get; init; }
    public byte AmbientVolumeRight { get; init; }
    public byte AmbientTone { get; init; }
    public byte Beamforming { get; init; }
    public byte VoiceBoost { get; init; }
    public byte NoiseReductionLevel { get; init; }
    
    public override SppMessage Encode()
    {
        // R640 fixes the tone at 2. The last three bytes correspond to extended
        // status [36], [40] and [37], in that order.
        var enabled = (byte)(IsEnabled ? 1 : 0);
        byte[] payload = TargetModel == Models.Buds4Pro
            ? [enabled, AmbientVolumeLeft, AmbientVolumeRight, Beamforming, VoiceBoost, NoiseReductionLevel]
            : [enabled, AmbientVolumeLeft, AmbientVolumeRight, AmbientTone];
        return new SppMessage(MsgIds.CUSTOMIZE_AMBIENT_SOUND, MsgTypes.Request, payload, TargetModel);
    }
}
