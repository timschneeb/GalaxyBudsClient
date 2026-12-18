using GalaxyBudsClient.Generated.Model.Attributes;

namespace GalaxyBudsClient.Message.Encoder;

[MessageEncoder(MsgIds.NOISE_MONITOR_SET)]
public class NoiseMonitorEncoder : BaseMessageEncoder
{
    /// <summary>
    /// Echo the last level reported by the earbuds when toggling loud sound reduction.
    /// </summary>
    public byte AdaptiveResponseLevel { get; init; }
    public bool LoudSoundReduction { get; init; }

    public override SppMessage Encode()
    {
        // Same request as the official Galaxy Buds app: [0] adaptive response level,
        // [1] loud sound reduction, [2] unused. Reported back as extended status [61] and [60].
        return new SppMessage(MsgIds.NOISE_MONITOR_SET, MsgTypes.Request,
        [
            AdaptiveResponseLevel,
            (byte)(LoudSoundReduction ? 1 : 0),
            0
        ], TargetModel);
    }
}
