using System.IO;
using GalaxyBudsClient.Generated.Model.Attributes;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;

namespace GalaxyBudsClient.Message.Encoder;

[MessageEncoder(MsgIds.LOCK_TOUCHPAD)]
public class LockTouchpadEncoder : BaseMessageEncoder
{
    public bool LockAll { get; init; }
    public bool TapOn { get; init; }
    public bool DoubleTapOn { get; init; }
    public bool TripleTapOn { get; init; }
    public bool HoldTapOn { get; init; }
    public bool DoubleTapCallOn { get; init; }
    public bool HoldTapCallOn { get; init; }

    /// <summary>Buds4 only: volume swipe gesture.</summary>
    public bool SwipeOn { get; init; }

    /// <summary>Buds4 only: echo the last value reported by the earbuds.</summary>
    public byte QuickLaunch { get; init; }

    public BudsLightingStyle LightingStyle { get; init; } = BudsLightingStyle.Steady;

    public override SppMessage Encode()
    {
        if (TargetModel == Models.Buds3Pro)
        {
            // R630 uses a ten-byte touch configuration; byte 8 is the lighting style.
            return new SppMessage(MsgIds.LOCK_TOUCHPAD, MsgTypes.Request,
            [
                (byte)(LockAll ? 0 : 1),
                (byte)(TapOn ? 1 : 0),
                (byte)(DoubleTapOn ? 1 : 0),
                (byte)(TripleTapOn ? 1 : 0),
                (byte)(HoldTapOn ? 1 : 0),
                (byte)(DoubleTapCallOn ? 1 : 0),
                (byte)(HoldTapCallOn ? 1 : 0),
                (byte)(SwipeOn ? 1 : 0),
                (byte)LightingStyle,
                (byte)0
            ], TargetModel);
        }

        if (TargetModel is Models.Buds4 or Models.Buds4Pro)
        {
            // R540 and R640 use the first eight bytes for gestures and store the
            // ninth as the quick launch setting. The final byte is unused.
            return new SppMessage(MsgIds.LOCK_TOUCHPAD, MsgTypes.Request,
            [
                (byte)1,
                (byte)(TapOn ? 1 : 0),
                (byte)(DoubleTapOn ? 1 : 0),
                (byte)(TripleTapOn ? 1 : 0),
                (byte)(HoldTapOn ? 1 : 0),
                (byte)(DoubleTapCallOn ? 1 : 0),
                (byte)(HoldTapCallOn ? 1 : 0),
                (byte)(SwipeOn ? 1 : 0),
                QuickLaunch,
                (byte)1
            ], TargetModel);
        }

        using var stream = new MemoryStream();
        var writer = new BinaryWriter(stream);

        // U600 accepts the seven-byte desktop layout and forces master and hold on.
        // The volume hold action is enabled or disabled separately with 0x92.
        writer.Write(TargetModel == Models.BudsOn || !LockAll);
        writer.Write(TapOn);
        writer.Write(DoubleTapOn);
        writer.Write(TripleTapOn);
        writer.Write(TargetModel == Models.BudsOn || HoldTapOn);

        if (DeviceSpec.Supports(Features.AdvancedTouchLockForCalls))
        {
            writer.Write(DoubleTapCallOn);
            writer.Write(HoldTapCallOn);
        }
            
        return new SppMessage(MsgIds.LOCK_TOUCHPAD, MsgTypes.Request, stream.ToArray(), TargetModel);
    }
}
