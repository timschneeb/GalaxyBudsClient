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

    public override SppMessage Encode()
    {
        if (TargetModel is Models.Buds4 or Models.Buds4Pro)
        {
            // R540 and R640 use the first eight bytes for gestures. The app sends
            // 1 for both quick launch and the unused final byte.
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
                (byte)1,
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
