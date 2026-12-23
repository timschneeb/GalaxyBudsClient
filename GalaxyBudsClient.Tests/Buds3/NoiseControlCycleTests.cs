using FluentAssertions;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests.Buds3;

[TestFixture]
public class NoiseControlCycleTests
{
    [Test]
    public void Encoder_SendsOneBitmaskPerSide(
        [Values(Models.Buds3, Models.Buds3Pro, Models.Buds3Fe)] Models model)
    {
        var message = new TouchAndHoldNoiseControls
        {
            TargetModel = model,
            CycleMode = NoiseControlCycleModes.AmbOff,
            CycleModeRight = NoiseControlCycleModes.AncAmb
        }.Encode();

        message.Payload.Should().Equal(5, 9);
    }

    [Test]
    public void Decoder_ReadsOneBitmaskPerSide(
        [Values(Models.Buds3, Models.Buds3Pro, Models.Buds3Fe)] Models model)
    {
        var payload = new byte[58];
        payload[21] = 0x59; // left ambient + off, right ANC + ambient

        var decoder = new ExtendedStatusUpdateDecoder(
            new SppMessage(MsgIds.EXTENDED_STATUS_UPDATED, MsgTypes.Request, payload, model));

        decoder.NoiseControlTouchLeftAmbient.Should().BeTrue();
        decoder.NoiseControlTouchLeftOff.Should().BeTrue();
        decoder.NoiseControlTouchLeftAnc.Should().BeFalse();
        decoder.NoiseControlTouchAmbient.Should().BeTrue();
        decoder.NoiseControlTouchOff.Should().BeFalse();
        decoder.NoiseControlTouchAnc.Should().BeTrue();
    }
}
