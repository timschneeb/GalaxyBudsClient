using FluentAssertions;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests.Buds3Pro;

[TestFixture, Description("Test ExtendedStatusUpdate parser for the Buds3 Pro"), TestOf(typeof(ExtendedStatusUpdateDecoder))]
public class ExtendedStatusUpdateTests
{
    [Test, Description("Tail layout of R630XXU0AZL1")]
    public void Decode_ReadsTail()
    {
        var payload = new byte[65];
        payload[0] = 2; // Revision, enables HotCommandLanguageUpdate
        payload[2] = 100; // BatteryL
        payload[3] = 100; // BatteryR
        payload[4] = 1; // IsCoupled
        payload[41] = 1; // AutoAdjustSound
        payload[43] = 0x14; // Left and right charging
        payload[44] = 1; // ExtraClearCallSound
        payload[45] = 1; // ExtraHighAmbientEnabled
        payload[46] = 1; // AutoPauseResume
        payload[47] = 1; // HotCommandEnabled
        payload[48] = 7; // HotCommandLanguage
        payload[49] = 3; // PeqMod
        payload[50] = 1; // AdaptiveVolumeEnabled
        payload[51] = 5; // LightingControl
        payload[52] = 6; // DoublePinchAndHoldAdvanced
        payload[53] = 1; // SirenDetect
        payload[54] = 1; // AdaptSoundEnabled
        payload[55] = 1; // HotCommandVersion major
        payload[56] = 2; // HotCommandVersion minor
        payload[57] = 3; // HotCommandVersion patch

        var message = new SppMessage(MsgIds.EXTENDED_STATUS_UPDATED, MsgTypes.Request, payload, Models.Buds3Pro);
        var decoder = new ExtendedStatusUpdateDecoder(message);

        decoder.AutoAdjustSound.Should().BeTrue();
        decoder.SpatialAudioHeadTracking.Should().BeFalse();
        decoder.IsLeftCharging.Should().BeTrue();
        decoder.IsRightCharging.Should().BeTrue();
        decoder.IsCaseCharging.Should().BeFalse();
        decoder.ExtraClearCallSound.Should().BeTrue();
        decoder.ExtraHighAmbientEnabled.Should().BeTrue();
        decoder.AutoPauseResume.Should().BeTrue();
        decoder.HotCommandEnabled.Should().BeTrue();
        decoder.HotCommandLanguage.Should().Be(7);
        decoder.PeqMod.Should().Be(3);
        decoder.AdaptiveVolumeEnabled.Should().BeTrue();
        decoder.LightingControl.Should().Be(5);
        decoder.LightingStyle.Should().BeNull();
        decoder.DoublePinchAndHoldAdvanced.Should().Be(6);
        decoder.SirenDetect.Should().BeTrue();
        decoder.AdaptSoundEnabled.Should().BeTrue();
        decoder.HotCommandVersion.Should().Be("1.2.3");
    }

    [Test, Description("Configured blade light style is reported in the extended status tail")]
    public void Decode_ReadsLightingStyle()
    {
        var payload = new byte[65];
        payload[0] = 2;
        payload[10] = 1 << 6; // SwipeOn
        payload[51] = (byte)BudsLightingStyle.Blinking;

        var message = new SppMessage(MsgIds.EXTENDED_STATUS_UPDATED, MsgTypes.Request, payload, Models.Buds3Pro);
        var decoder = new ExtendedStatusUpdateDecoder(message);

        decoder.LightingStyle.Should().Be(BudsLightingStyle.Blinking);
        decoder.SwipeOn.Should().BeTrue();
    }
}
