using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Message.Parameter;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests.BudsOn;

public class MessageTests
{
    private static SppMessage Receive(MsgIds id, byte[] payload)
    {
        var frame = new SppMessage(id, MsgTypes.Response, payload, Models.BudsOn).Encode(false);
        Assert.That(frame[0], Is.EqualTo(0xFD));
        Assert.That(frame[^1], Is.EqualTo(0xDD));
        return SppMessage.Decode(frame, Models.BudsOn, false);
    }

    [Test]
    public void ExtendedStatusUsesTheAbleTail()
    {
        // Synthetic U600XXU0AZK4 revision 1 payload.
        var data = new byte[63];
        new byte[] { 1, 15, 89, 74, 1, 0, 0x13, 42, 1, 6, 0xAD, 0x66, 0, 0, 0x6B, 1, 0x6B, 1 }.CopyTo(data, 0);
        data[25] = 32;
        data[43] = 0x05;
        data[46] = 1;
        data[47] = 1;
        data[48] = 1;
        data[54] = 2;
        data[55] = 3;
        data[56] = 4;
        data[60] = 3;
        data[61] = 6;
        data[62] = 1;
        var status = (ExtendedStatusUpdateDecoder)Receive(MsgIds.EXTENDED_STATUS_UPDATED, data).CreateDecoder()!;

        using var scope = Assert.EnterMultipleScope();
        Assert.That(status.Revision, Is.EqualTo(1));
        Assert.That(status.EarType, Is.EqualTo(15));
        Assert.That((status.BatteryL, status.BatteryR, status.BatteryCase), Is.EqualTo((89, 74, 42)));
        Assert.That(status.PlacementL, Is.EqualTo(PlacementStates.Wearing));
        Assert.That(status.PlacementR, Is.EqualTo(PlacementStates.Charging));
        Assert.That(status.IsCaseCharging, Is.True);
        Assert.That(status.DeviceColor, Is.EqualTo(DeviceIds.BudsOnBlack));
        Assert.That(status.EqualizerMode, Is.EqualTo(6));
        Assert.That(status.HearingEnhancements, Is.EqualTo(32));
        Assert.That(status.SingleTapOn && status.DoubleTapOn && status.TouchHoldOnForCallOn, Is.True);
        Assert.That(status.TripleTapOn || status.DoubleTapForCallOn || status.SwipeOn, Is.False);
        Assert.That(status.TouchpadOptionL, Is.EqualTo(TouchOptions.Volume));
        Assert.That(status.TouchpadOptionR, Is.EqualTo(TouchOptions.Volume));
        Assert.That(status.CallPathControl && status.SeamlessConnectionEnabled && status.AutoPauseResume, Is.True);
        Assert.That(status.HotCommandEnabled, Is.True);
        Assert.That(status.HotCommandLanguage, Is.EqualTo(1));
        Assert.That(status.HotCommandVersion, Is.EqualTo("2.3.4"));
        Assert.That(status.GestureEnable, Is.EqualTo(3));
        Assert.That(status.GestureMode, Is.EqualTo(6));
        Assert.That(status.AutomaticEarDetection, Is.True);
        Assert.That(status.AdaptiveResponseLevel, Is.Null);
        Assert.That(status.LoudSoundReductionEnabled, Is.False);
    }

    [Test]
    public void IncompleteStatusCannotReplaceSettingsOrTurnOffLeftRightDetection()
    {
        Assert.That(Receive(MsgIds.STATUS_UPDATED, new byte[7]).CreateDecoder(), Is.Null);
        Assert.That(Receive(MsgIds.EXTENDED_STATUS_UPDATED, new byte[56]).CreateDecoder(), Is.Null);
        var payload = new byte[63];
        payload[62] = 0xFF;
        foreach (var bytes in new[] { payload[..62], payload })
        {
            var status = (ExtendedStatusUpdateDecoder)Receive(MsgIds.EXTENDED_STATUS_UPDATED, bytes).CreateDecoder()!;
            Assert.That(status.AutomaticEarDetection, Is.Null);
        }
    }

    [Test]
    public void ShortStatusUsesTheEighthByteForCharging()
    {
        var status = (StatusUpdateDecoder)Receive(MsgIds.STATUS_UPDATED, [1, 94, 82, 1, 0, 0x31, 65, 0x10]).CreateDecoder()!;
        Assert.That((status.BatteryL, status.BatteryR, status.BatteryCase), Is.EqualTo((94, 82, 65)));
        Assert.That(status.PlacementL, Is.EqualTo(PlacementStates.Charging));
        Assert.That(status.PlacementR, Is.EqualTo(PlacementStates.Wearing));
        Assert.That(status.IsCaseCharging, Is.False);
    }

    [Test]
    public void DesktopTouchControlsPreserveTheLongPressAction()
    {
        var touch = new LockTouchpadEncoder
        {
            TargetModel = Models.BudsOn, TapOn = true, TripleTapOn = true, DoubleTapCallOn = true
        }.Encode();
        Assert.That(touch.Payload, Is.EqualTo(new byte[] { 1, 1, 0, 1, 1, 1, 0 }));
        var ack = (AcknowledgementDecoder)Receive(MsgIds.UNIVERSAL_MSG_ID_ACKNOWLEDGEMENT, [0x90, .. touch.Payload]).CreateDecoder()!;
        var settings = (LockTouchpadAckParameter)ack.Parameters!;
        Assert.That(settings.SupportsAdvancedTouchLock && settings.ForCallDoubleTap, Is.True);
        Assert.That(settings.TouchpadLock || settings.ForCallTouchAndHold, Is.False);
        Assert.That(settings.SwipeOn, Is.False);
    }

    [TestCase(TouchOptions.Off, 0)]
    [TestCase(TouchOptions.Volume, 6)]
    public void TouchAndHoldSetsBothEarbuds(TouchOptions option, byte value)
    {
        var message = new SetTouchOptionsEncoder { TargetModel = Models.BudsOn, LeftAction = option, RightAction = option }.Encode();
        Assert.That((byte)message.Id, Is.EqualTo(0x92));
        Assert.That(message.Payload, Is.EqualTo(new[] { value, value }));
    }

    [TestCase(Models.BudsOn, 6)]
    [TestCase(Models.Buds4Pro, 7)]
    public void CustomEqualizerModeDependsOnTheDevice(Models model, byte mode)
    {
        var message = new SetEqualizerEncoder
        {
            TargetModel = model, IsEnabled = true, Preset = SetEqualizerEncoder.CustomPresetFor(model)
        }.Encode();
        Assert.That(message.Payload, Is.EqualTo(new[] { mode }));
    }

    [Test]
    public void OnlyMatchingSettingsUpdateTheControls()
    {
        var receiver = new SppMessageReceiver();
        var detection = new List<bool>();
        var voice = new List<bool>();
        receiver.AutomaticEarDetectionUpdated += (_, enabled) => detection.Add(enabled);
        receiver.VoiceCommandsUpdated += (_, enabled) => voice.Add(enabled);
        receiver.AncLevelUpdated += (_, _) => Assert.Fail("Unexpected ANC update");
        receiver.NoiseMonitorUpdated += (_, _) => Assert.Fail("Unexpected noise monitor update");

        void Dispatch(byte id, params byte[] payload)
        {
            var message = Receive((MsgIds)id, payload);
            receiver.DispatchEventByMessage(message, message.CreateDecoder());
        }
        Dispatch(0x64, 1, 1);
        Dispatch(0x42, 0x64, 1, 0);
        Dispatch(0x1A, 5, 1, 0, 1);
        Dispatch(0x42, 0x1B, 0);
        Dispatch(0x1A, 0, 1, 0, 1);
        Dispatch(0x1A, 5, 1);
        Dispatch(0x1B, 2);
        Dispatch(0x49, 1, 1, 0);
        Dispatch(0x83, 2);
        Assert.That(detection, Is.EqualTo(new[] { true, false }));
        Assert.That(voice, Is.EqualTo(new[] { true, false }));
    }
}
