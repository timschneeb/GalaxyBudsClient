using GalaxyBudsClient.Interface.Developer;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests.Developer;

public class FirmwareSppMessageNamesTests
{
    [TestCase(Models.NULL, 0)]
    [TestCase(Models.Buds, 0)]
    [TestCase(Models.BudsPlus, 0)]
    [TestCase(Models.BudsLive, 0)]
    [TestCase(Models.BudsPro, 0)]
    [TestCase(Models.BudsCore, 0)]
    [TestCase(Models.Buds2, 169)]
    [TestCase(Models.Buds2Pro, 199)]
    [TestCase(Models.BudsFe, 180)]
    [TestCase(Models.Buds3, 208)]
    [TestCase(Models.Buds3Pro, 210)]
    [TestCase(Models.Buds3Fe, 217)]
    [TestCase(Models.Buds4, 220)]
    [TestCase(Models.Buds4Pro, 222)]
    [TestCase(Models.BudsOn, 224)]
    public void TableHasTheSameNumberOfNamesAsTheFirmware(Models model, int expected)
    {
        var count = Enum.GetValues<MsgIds>().Count(id => FirmwareSppMessageNames.GetName(model, id) != null);

        Assert.That(count, Is.EqualTo(expected));
    }

    [TestCase(Models.Buds2, 0xA6, "FIND_MY_EARBUDS_START_IGNORE_WEARING")]
    [TestCase(Models.Buds2, 0x73, "AUTO_SWITCH_AUDIO_OUTPUT")]
    [TestCase(Models.BudsFe, 0x76, "A2DP_SOUND_PATH")]
    [TestCase(Models.Buds2Pro, 0x73, "SETTING_INFO")]
    [TestCase(Models.Buds2Pro, 0x76, "MULTIPOINT_INFO")]
    [TestCase(Models.Buds3, 0x65, "SET_ADAPTIVE_ANC")]
    [TestCase(Models.Buds3Pro, 0xE7, null)]
    [TestCase(Models.Buds3, 0xB2, "SET_HA_NS")]
    [TestCase(Models.Buds3Fe, 0xB2, "SET_HA_GAIN")]
    [TestCase(Models.Buds4Pro, 0xB2, "HA_GAIN")]
    [TestCase(Models.Buds3Fe, 0xD8, "BLUETERM_TxTRAFFIC")]
    [TestCase(Models.Buds4, 0xD8, "BLUETERM_TRAFFIC")]
    public void NamesMatchTheReferenceBuild(Models model, int value, string? expected)
    {
        Assert.That(FirmwareSppMessageNames.GetName(model, (MsgIds)value), Is.EqualTo(expected));
    }

    [TestCase(0x1A, null, "LRDETECT")]
    [TestCase(0x1B, null, "LRDETECT_SETTING_STATUS")]
    [TestCase(0x20, null, "MULTIPOINT_CONFIG")]
    [TestCase(0x4D, "NOISE_MONITOR_REPORT", null)]
    [TestCase(0x63, "VERSION_INFO", null)]
    [TestCase(0x8A, "SET_INBAND_RINGTONE", "SLEEP_DETECTED")]
    [TestCase(0x91, "SET_BOTH_LONG_PRESS", "TOUCH_UPDATED")]
    [TestCase(0xB0, null, "FOTA_QC_TEST_COMMAND")]
    [TestCase(0xB8, null, "SET_HA_VERSION_INFO")]
    [TestCase(0xDB, "PERSONAL_EQ_STATUS", "EXTRA_VOLUME_EQ")]
    [TestCase(0xE9, null, "KEY_UX_TUTORIAL")]
    public void BudsOnOverridesTheSharedNames(int value, string? buds4, string? budsOn)
    {
        var id = (MsgIds)value;

        using var scope = Assert.EnterMultipleScope();
        Assert.That(FirmwareSppMessageNames.GetName(Models.Buds4, id), Is.EqualTo(buds4));
        Assert.That(FirmwareSppMessageNames.GetName(Models.BudsOn, id), Is.EqualTo(budsOn));
    }
}
