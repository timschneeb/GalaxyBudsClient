using GalaxyBudsClient.Interface.ViewModels.Developer;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests.Developer;

public class MessageViewHolderTests
{
    [TestCase(Models.Buds4, MsgIds.UNKNOWN_220, "0xDC SET_LINEAR_VOLUME")]
    [TestCase(Models.Buds4Pro, MsgIds.UNKNOWN_220, "0xDC SET_LINEAR_VOLUME")]
    [TestCase(Models.Buds4, MsgIds.SD_BATTERY_STATUS, "0xFA DEBUG_ADAPTIVE_ANC")]
    [TestCase(Models.Buds4Pro, MsgIds.SD_BATTERY_STATUS, "0xFA DEBUG_AUDIO_FEATURE")]
    [TestCase(Models.BudsOn, MsgIds.SD_BATTERY_STATUS, "0xFA DEBUG_ADAPTIVE_ANC")]
    [TestCase(Models.BudsOn, MsgIds.SET_IN_BAND_RINGTONE, "0x8A SLEEP_DETECTED")]
    [TestCase(Models.BudsOn, MsgIds.UNKNOWN_77, "0x4D UNKNOWN_77")]
    [TestCase(Models.BudsOn, MsgIds.VERSION_INFO, "0x63 VERSION_INFO")]
    [TestCase(Models.Buds4, MsgIds.CHECK_THE_FIT_OF_EARBUDS, "0x9D CHECK_THE_FIT_OF_EARBUDS")]
    [TestCase(Models.Buds4Pro, MsgIds.CHECK_THE_FIT_OF_EARBUDS, "0x9D EARBUDS_FIT_TEST")]
    [TestCase(Models.Buds, MsgIds.AUTO_SWITCH_AUDIO_OUTPUT, "0x73 SPP_ROLE_STATE")]
    [TestCase(Models.Buds, MsgIds.ADJUST_SOUND_SYNC, "0x85 AMBIENT_VOICE_FOCUS")]
    [TestCase(Models.Buds, MsgIds.CUSTOM_EQUALIZE_SEND, "0x89 AMBIENT_WEARING_STATUS_UPDATED")]
    [TestCase(Models.BudsPlus, MsgIds.SET_TOUCHPAD_OTHER_OPTION, "0x93 TOUCHPAD_OTHER_OPTION")]
    [TestCase(Models.BudsLive, MsgIds.BUDS_LIGHTING_SYNC, "0x8E TAP_TEST_MODE_EVENT")]
    [TestCase(Models.BudsPro, MsgIds.METERING_REPORT, "0x41 METERING")]
    [TestCase(Models.BudsCore, MsgIds.FOTA_V1_CONTROL, "0xB1 OTA_VERSION_PUSH")]
    [TestCase(Models.BudsCore, MsgIds.UPDATE_VOICE_CMD, "0xC0 OTA_DATA_TRANS")]
    [TestCase(Models.Buds2, MsgIds.BUDS_LIGHTING_SYNC, "0x8E TAP_TEST_MODE_EVENT")]
    [TestCase(Models.BudsFe, MsgIds.SD_BATTERY_STATUS, "0xFA SELF_DIAGNOSIS_BATTERY")]
    [TestCase(Models.Buds3Pro, MsgIds.UNKNOWN_220, "0xDC SET_LINEAR_VOLUME")]
    [TestCase(Models.Buds3Pro, MsgIds.BUDS_LIGHTING_SYNC, "0x8E BUDS_LIGHTING_SYNC")]
    [TestCase(Models.BudsPro, MsgIds.UNKNOWN_220, "0xDC UNKNOWN_220")]
    [TestCase(Models.Buds4Pro, MsgIds.UNKNOWN_6, "0x06 UNKNOWN_6")]
    public void SppIdUsesTheNameForThePacketModel(Models model, MsgIds id, string expected)
    {
        var message = new SppMessage(id, model: model);

        var row = new MessageViewHolder(message);

        Assert.That(row.Id, Is.EqualTo(expected));
        Assert.That(message.Id, Is.EqualTo(id));
    }

    [Test]
    public void SmepIdDoesNotUseTheSppName()
    {
        var message = new SppMessage(MsgIds.UNK_SPP_ALT, payload: [(byte)MsgIds.UNKNOWN_220], model: Models.Buds4Pro);

        var row = new MessageViewHolder(new SppAlternativeMessage(message));

        Assert.That(row.Id, Is.EqualTo("0xDC UNKNOWN_220"));
    }
}
