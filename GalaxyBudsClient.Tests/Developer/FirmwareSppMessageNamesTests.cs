using GalaxyBudsClient.Interface.Developer;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests.Developer;

public class FirmwareSppMessageNamesTests
{
    [TestCase(Models.Buds4, 220)]
    [TestCase(Models.Buds4Pro, 222)]
    [TestCase(Models.BudsOn, 224)]
    public void TableHasTheSameNumberOfNamesAsTheFirmware(Models model, int expected)
    {
        var count = Enum.GetValues<MsgIds>().Count(id => FirmwareSppMessageNames.GetName(model, id) != null);

        Assert.That(count, Is.EqualTo(expected));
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
