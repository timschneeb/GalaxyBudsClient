using FluentAssertions;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Message.Parameter;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;

namespace GalaxyBudsClient.Tests.Buds4Pro;

[TestFixture]
public class ControlTests
{
    [TestCase(true, 1)]
    [TestCase(false, 0)]
    public void VoiceCommandSwitchOnlyChangesStatus(bool enabled, byte value)
    {
        var message = new VoiceCommandsEncoder { TargetModel = Models.Buds4Pro, Enabled = enabled }.Encode();

        message.Type.Should().Be(MsgTypes.Request);
        ((byte)message.Id).Should().Be(0x64);
        message.Payload.Should().Equal(1, value);
    }

    [Test]
    public void AmbientCustomizationPreservesTheThirdSettingAndOmitsTone()
    {
        var message = new CustomizeAmbientEncoder
        {
            TargetModel = Models.Buds4Pro,
            IsEnabled = true,
            AmbientVolumeLeft = 4,
            AmbientVolumeRight = 0,
            AmbientTone = 2,
            Beamforming = 3,
            VoiceBoost = 1,
            NoiseReductionLevel = 14
        }.Encode();

        message.Payload.Should().Equal(1, 4, 0, 3, 1, 14);
        var response = new SppMessage(MsgIds.UNIVERSAL_MSG_ID_ACKNOWLEDGEMENT, MsgTypes.Response,
            [0x82, .. message.Payload], Models.Buds4Pro);
        var ack = (AcknowledgementDecoder)response.CreateDecoder()!;
        var settings = (CustomizeSoundAckParameter)ack.Parameters!;
        settings.Beamforming.Should().Be(3);
        settings.ConversationBoost.Should().BeTrue();
        settings.NoiseReductionLevel.Should().Be(14);
    }

    [Test]
    public void PreviousModelsKeepTheFourByteToneRequest()
    {
        var message = new CustomizeAmbientEncoder
        {
            TargetModel = Models.Buds3Pro,
            IsEnabled = true,
            AmbientVolumeLeft = 1,
            AmbientVolumeRight = 2,
            AmbientTone = 3
        }.Encode();

        message.Payload.Should().Equal(1, 1, 2, 3);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SettingsAreReadFromDirectAndAcknowledgedPackets(bool ack)
    {
        var receiver = new SppMessageReceiver();
        byte? anc = null;
        bool? commands = null;
        (byte, bool)? noiseMonitor = null;
        receiver.AncLevelUpdated += (_, value) => anc = value;
        receiver.VoiceCommandsUpdated += (_, value) => commands = value;
        receiver.NoiseMonitorUpdated += (_, value) => noiseMonitor = value;

        void Receive(byte id, params byte[] data)
        {
            var packet = new SppMessage(ack ? MsgIds.UNIVERSAL_MSG_ID_ACKNOWLEDGEMENT : (MsgIds)id,
                MsgTypes.Response, ack ? [id, .. data] : data, Models.Buds4Pro);
            var received = SppMessage.Decode(packet.Encode(false), Models.Buds4Pro, false);
            receiver.DispatchEventByMessage(received, received.CreateDecoder());
        }

        Receive(0x83, 4);
        Receive(0x64, 1, 0);
        Receive(0x49, 3, 1, 0);
        anc.Should().Be(4);
        commands.Should().BeFalse();
        noiseMonitor.Should().Be(((byte)3, true));

        // Invalid levels, truncated replies and language queries must not change the controls.
        Receive(0x83, 5);
        Receive(0x64, 5, 1);
        Receive(0x64, 1);
        Receive(0x49, 0, 0);
        anc.Should().Be(4);
        commands.Should().BeFalse();
        noiseMonitor.Should().Be(((byte)3, true));
    }

    [TestCase(Models.Buds4, false)]
    [TestCase(Models.Buds3Pro, false)]
    [TestCase(Models.Buds4Pro, true)]
    public void OtherModelsAndFragmentsDoNotUpdateProSettings(Models model, bool fragment)
    {
        var receiver = new SppMessageReceiver();
        var updates = 0;
        receiver.AncLevelUpdated += (_, _) => updates++;
        receiver.NoiseMonitorUpdated += (_, _) => updates++;
        receiver.VoiceCommandsUpdated += (_, _) => updates++;

        foreach (byte[] payload in new byte[][] { [0x83, 4], [0x49, 3, 1, 0], [0x64, 1, 1] })
        {
            var message = new SppMessage(MsgIds.UNIVERSAL_MSG_ID_ACKNOWLEDGEMENT, MsgTypes.Response, payload, model)
            {
                IsFragment = fragment
            };
            receiver.DispatchEventByMessage(message, message.CreateDecoder());
        }

        updates.Should().Be(0);
    }

    [TestCase(Features.AncLevelSlider)]
    [TestCase(Features.VoiceCommands)]
    [TestCase(Features.AmbientVoiceBoost)]
    [TestCase(Features.AmbientCustomize)]
    public void ControlsAreAvailableOnTheProAndHiddenOnTheBaseBuds4(Features feature)
    {
        IDeviceSpec pro = new Buds4ProDeviceSpec();
        IDeviceSpec standard = new Buds4DeviceSpec();
        pro.Supports(feature).Should().BeTrue();
        standard.Supports(feature).Should().BeFalse();
    }
}
