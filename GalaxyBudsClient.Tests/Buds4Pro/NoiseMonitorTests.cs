using FluentAssertions;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;

namespace GalaxyBudsClient.Tests.Buds4Pro;

[TestFixture]
public class NoiseMonitorTests
{
    [Test]
    public void Encoder_EchoesResponseLevelBeforeLoudSoundReduction()
    {
        var message = new NoiseMonitorEncoder
        {
            TargetModel = Models.Buds4Pro,
            AdaptiveResponseLevel = 3,
            LoudSoundReduction = true
        }.Encode();

        message.Id.Should().Be(MsgIds.NOISE_MONITOR_SET);
        message.Payload.Should().Equal(3, 1, 0);
    }

    [Test]
    public void LoudSoundReduction_IsBuds4ProOnly()
    {
        // R640 has TwfNoiseControl_SetLoudNoiseReduction, R540 does not
        IDeviceSpec buds4 = new Buds4DeviceSpec();
        IDeviceSpec buds4Pro = new Buds4ProDeviceSpec();

        buds4.Supports(Features.LoudSoundReduction).Should().BeFalse();
        buds4Pro.Supports(Features.LoudSoundReduction).Should().BeTrue();
    }
}
