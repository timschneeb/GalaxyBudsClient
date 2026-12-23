using FluentAssertions;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Message.Parameter;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests.Buds4Pro;

[TestFixture]
public class LockTouchpadTests
{
    [TestCase(Models.Buds4)]
    [TestCase(Models.Buds4Pro)]
    public void Encoder_UsesOfficialAppBuds4Layout(Models model)
    {
        var message = new LockTouchpadEncoder
        {
            TargetModel = model,
            TapOn = true,
            DoubleTapOn = false,
            TripleTapOn = true,
            HoldTapOn = false,
            DoubleTapCallOn = true,
            HoldTapCallOn = false,
            SwipeOn = true,
            QuickLaunch = 2
        }.Encode();

        message.TargetModel.Should().Be(model);
        message.Payload.Should().Equal(1, 1, 0, 1, 0, 1, 0, 1, 2, 1);
    }

    [TestCase(Models.Buds4)]
    [TestCase(Models.Buds4Pro)]
    public void Acknowledgement_ReadsEchoedRequestLayout(Models model)
    {
        // The firmware echoes the request payload and forces the hold byte to 1
        var message = new SppMessage(MsgIds.UNIVERSAL_MSG_ID_ACKNOWLEDGEMENT, MsgTypes.Response,
        [
            (byte)MsgIds.LOCK_TOUCHPAD,
            1, // master
            1, // single
            0, // double
            0, // triple
            1, // hold
            1, // call double
            0, // call hold
            1, // swipe
            1, // quick launch
            1  // unused
        ], model);

        var decoder = (AcknowledgementDecoder)message.CreateDecoder()!;
        var ack = decoder.Parameters.Should().BeOfType<LockTouchpadAckParameter>().Subject;

        ack.TapOn.Should().BeTrue();
        ack.DoubleTapOn.Should().BeFalse();
        ack.TripleTapOn.Should().BeFalse();
        ack.TouchAndHoldOn.Should().BeTrue();
        ack.ForCallDoubleTap.Should().BeTrue();
        ack.ForCallTouchAndHold.Should().BeFalse();
        ack.SwipeOn.Should().BeTrue();
        ack.SupportsAdvancedTouchLock.Should().BeTrue();
    }
}
