using FluentAssertions;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests.Buds3;

[TestFixture, Description("Test ExtendedStatusUpdate parser for the Buds3"), TestOf(typeof(ExtendedStatusUpdateDecoder))]
public class ExtendedStatusUpdateTests
{
    [Test, Description("Tail layout of R530XXU0AZK1")]
    public void Decode_ReadsTail()
    {
        var payload = new byte[58];
        payload[0] = 4; // Revision
        payload[2] = 100; // BatteryL
        payload[3] = 100; // BatteryR
        payload[4] = 1; // IsCoupled
        payload[42] = 1; // SpatialAudioHeadTracking
        payload[43] = 0x11; // Left and case charging
        payload[46] = 1; // AutoPauseResume
        payload[47] = 1; // HotCommandEnabled
        payload[48] = 7; // HotCommandLanguage
        payload[50] = 1; // AdaptiveVolumeEnabled
        payload[51] = 2; // QuickLaunchAdvanced
        payload[52] = 1; // HotCommandVersion major
        payload[53] = 2; // HotCommandVersion minor
        payload[54] = 3; // HotCommandVersion patch

        var message = new SppMessage(MsgIds.EXTENDED_STATUS_UPDATED, MsgTypes.Request, payload, Models.Buds3);
        var decoder = new ExtendedStatusUpdateDecoder(message);

        decoder.AutoAdjustSound.Should().BeFalse();
        decoder.SpatialAudioHeadTracking.Should().BeTrue();
        decoder.IsLeftCharging.Should().BeTrue();
        decoder.IsRightCharging.Should().BeFalse();
        decoder.IsCaseCharging.Should().BeTrue();
        decoder.AutoPauseResume.Should().BeTrue();
        decoder.HotCommandEnabled.Should().BeTrue();
        decoder.HotCommandLanguage.Should().Be(7);
        decoder.AdaptiveVolumeEnabled.Should().BeTrue();
        decoder.QuickLaunchAdvanced.Should().Be(2);
        decoder.AdaptSoundEnabled.Should().BeFalse();
        decoder.HotCommandVersion.Should().Be("1.2.3");
    }
}
