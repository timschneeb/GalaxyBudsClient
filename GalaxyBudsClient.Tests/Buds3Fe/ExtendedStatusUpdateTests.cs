using FluentAssertions;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests.Buds3Fe;

[TestFixture, Description("Test ExtendedStatusUpdate parser for the Buds3 FE"), TestOf(typeof(ExtendedStatusUpdateDecoder))]
public class ExtendedStatusUpdateTests
{
    [Test, Description("Tail layout of R420XXU0AZC1")]
    public void Decode_ReadsTail()
    {
        var payload = new byte[60];
        payload[2] = 100; // BatteryL
        payload[3] = 100; // BatteryR
        payload[4] = 1; // IsCoupled
        payload[41] = 1; // AutoAdjustSound
        payload[43] = 0x14; // Left and right charging
        payload[46] = 1; // AutoPauseResume
        payload[47] = 1; // HotCommandEnabled
        payload[48] = 7; // HotCommandLanguage
        payload[50] = 1; // AdaptiveVolumeEnabled
        payload[51] = 2; // QuickLaunchAdvanced
        payload[52] = 1; // SirenDetect
        payload[53] = 1; // AdaptSoundEnabled

        var message = new SppMessage(MsgIds.EXTENDED_STATUS_UPDATED, MsgTypes.Request, payload, Models.Buds3Fe);
        var decoder = new ExtendedStatusUpdateDecoder(message);

        decoder.AutoAdjustSound.Should().BeTrue();
        decoder.SpatialAudioHeadTracking.Should().BeFalse();
        decoder.IsLeftCharging.Should().BeTrue();
        decoder.IsRightCharging.Should().BeTrue();
        decoder.IsCaseCharging.Should().BeFalse();
        decoder.AutoPauseResume.Should().BeTrue();
        decoder.HotCommandEnabled.Should().BeTrue();
        decoder.HotCommandLanguage.Should().Be(7);
        decoder.AdaptiveVolumeEnabled.Should().BeTrue();
        decoder.QuickLaunchAdvanced.Should().Be(2);
        decoder.SirenDetect.Should().BeTrue();
        decoder.AdaptSoundEnabled.Should().BeTrue();
    }
}
