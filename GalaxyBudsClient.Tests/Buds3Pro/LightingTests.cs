using FluentAssertions;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;

namespace GalaxyBudsClient.Tests.Buds3Pro;

[TestFixture, TestOf(typeof(BudsLightingSyncEncoder))]
public class LightingTests
{
    [TestCase(true, 1)]
    [TestCase(false, 0)]
    public void PowerEncoder_UsesLightingSyncPayload(bool enabled, byte expected)
    {
        var message = new BudsLightingSyncEncoder
        {
            TargetModel = Models.Buds3Pro,
            Enabled = enabled
        }.Encode();

        ((byte)message.Id).Should().Be(0x8E);
        message.Type.Should().Be(MsgTypes.Request);
        message.Payload.Should().Equal(expected);
    }

    [TestCase(Models.Buds3)]
    [TestCase(Models.Buds4Pro)]
    [TestCase(Models.Buds2Pro)]
    public void PowerEncoder_RejectsModelsWithoutBladeLights(Models model)
    {
        var encode = () => new BudsLightingSyncEncoder
        {
            TargetModel = model,
            Enabled = true
        }.Encode();

        encode.Should().Throw<NotSupportedException>();
    }

    [Test]
    public void OnlyBuds3ProAdvertisesBladeLightFeature()
    {
        IDeviceSpec pro = new Buds3ProDeviceSpec();
        IDeviceSpec buds3 = new Buds3DeviceSpec();
        IDeviceSpec buds4Pro = new Buds4ProDeviceSpec();
        pro.Supports(Features.BudsLighting).Should().BeTrue();
        buds3.Supports(Features.BudsLighting).Should().BeFalse();
        buds4Pro.Supports(Features.BudsLighting).Should().BeFalse();
    }

    [TestCase(BudsLightingStyle.Steady, 1)]
    [TestCase(BudsLightingStyle.Blinking, 2)]
    [TestCase(BudsLightingStyle.Fade, 3)]
    public void TouchConfigEncoder_Buds3ProStoresLightingStyleInTenBytePayload(
        BudsLightingStyle style, byte expectedWireValue)
    {
        var message = new LockTouchpadEncoder
        {
            TargetModel = Models.Buds3Pro,
            LockAll = false,
            TapOn = true,
            DoubleTapOn = true,
            TripleTapOn = false,
            HoldTapOn = true,
            DoubleTapCallOn = true,
            HoldTapCallOn = false,
            SwipeOn = true,
            LightingStyle = style
        }.Encode();

        message.Id.Should().Be(MsgIds.LOCK_TOUCHPAD);
        message.Payload.Should().Equal(1, 1, 1, 0, 1, 1, 0, 1, expectedWireValue, 0);
    }

    [Test]
    public void TouchConfigEncoder_Buds3ProLockDisablesMasterField()
    {
        var message = new LockTouchpadEncoder
        {
            TargetModel = Models.Buds3Pro,
            LockAll = true
        }.Encode();

        message.Payload[0].Should().Be(0);
        message.Payload.Should().HaveCount(10);
    }

    [TestCase(0, BudsLightingState.Off)]
    [TestCase(1, BudsLightingState.On)]
    [TestCase(2, BudsLightingState.LowBattery)]
    [TestCase(3, BudsLightingState.LowBatteryCritical)]
    [TestCase(4, BudsLightingState.Unknown)]
    [TestCase(255, BudsLightingState.Unknown)]
    public void Decoder_Buds3ProDecodesLightingState(byte raw, BudsLightingState expected)
    {
        var message = new SppMessage(MsgIds.BUDS_LIGHTING_SYNC, MsgTypes.Request, [raw], Models.Buds3Pro);

        message.CreateDecoder().Should().BeOfType<BudsLightingSyncDecoder>()
            .Which.State.Should().Be(expected);
    }

    [Test]
    public void Decoder_EmptyLightingPayloadIsUnknown()
    {
        var message = new SppMessage(MsgIds.BUDS_LIGHTING_SYNC, MsgTypes.Request, [], Models.Buds3Pro);

        message.CreateDecoder().Should().BeOfType<BudsLightingSyncDecoder>()
            .Which.State.Should().Be(BudsLightingState.Unknown);
    }

    [TestCase(Models.Buds3)]
    [TestCase(Models.BudsLive)]
    public void Decoder_LegacyModelsStillUseTapTestDecoder(Models model)
    {
        var message = new SppMessage(MsgIds.BUDS_LIGHTING_SYNC, MsgTypes.Request, [0, 1], model);

        message.CreateDecoder().Should().BeOfType<TapTestModeEventDecoder>();
    }
}
