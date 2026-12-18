using GalaxyBudsClient.Interface.Developer;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests.Developer;

public class DeveloperMessageIdsTests
{
    private static IEnumerable<Models> DeviceModels => Enum.GetValues<Models>().Where(m => m != Models.NULL);

    [TestCaseSource(nameof(DeviceModels))]
    public void EverySuggestionResolvesToItsOriginalId(Models model)
    {
        var suggestions = DeveloperMessageIds.GetSuggestions(model, alternative: false);
        var parsed = suggestions.Select(text => DeveloperMessageIds.Parse(text, model, alternative: false));

        Assert.That(parsed, Is.EqualTo(Enum.GetValues<MsgIds>()));
    }

    [TestCase(Models.Buds4, false, "0xFA DEBUG_ADAPTIVE_ANC")]
    [TestCase(Models.Buds4Pro, false, "0xFA DEBUG_AUDIO_FEATURE")]
    [TestCase(Models.BudsOn, false, "0xFA DEBUG_ADAPTIVE_ANC")]
    [TestCase(Models.Buds2Pro, false, "0xFA SELF_DIAGNOSIS_BATTERY")]
    [TestCase(Models.Buds3Pro, false, "0xFA SD_BATTERY_STATUS")]
    [TestCase(Models.Buds3Fe, false, "0xFA DEBUG_ADAPTIVE_ANC")]
    [TestCase(Models.NULL, false, "SD_BATTERY_STATUS")]
    [TestCase(Models.Buds, true, "SD_BATTERY_STATUS")]
    [TestCase(Models.Buds4Pro, true, "SD_BATTERY_STATUS")]
    [TestCase(Models.BudsOn, true, "SD_BATTERY_STATUS")]
    public void SuggestionsUseTheCurrentModelAndProtocol(Models model, bool alternative, string expected)
    {
        var suggestions = DeveloperMessageIds.GetSuggestions(model, alternative);

        Assert.That(suggestions, Does.Contain(expected));
        Assert.That(DeveloperMessageIds.Parse(expected, model, alternative), Is.EqualTo(MsgIds.SD_BATTERY_STATUS));
    }

    [TestCase("DEBUG_ERROR_CODE", MsgIds.DEBUG_ERROR_CODE)]
    [TestCase("0xF1 DEBUG_STRING", MsgIds.DEBUG_ERROR_CODE)]
    [TestCase("0xF2 DEBUG_ERROR_CODE", MsgIds.DEBUG_EVENT)]
    [TestCase(" 0xf2 ", MsgIds.DEBUG_EVENT)]
    [TestCase("242", MsgIds.DEBUG_EVENT)]
    public void FirmwareSuggestionAndClientNameResolveToTheirOwnIds(string input, MsgIds expected)
    {
        Assert.That(DeveloperMessageIds.Parse(input, Models.Buds4Pro, alternative: false), Is.EqualTo(expected));
    }

    [TestCase("0xB1 FOTA_CONTROL", MsgIds.FOTA_V1_CONTROL)]
    [TestCase("FOTA_CONTROL", MsgIds.FOTA_CONTROL)]
    public void ManagerSuggestionAndClientNameResolveToTheirOwnIds(string input, MsgIds expected)
    {
        Assert.That(DeveloperMessageIds.Parse(input, Models.Buds, alternative: false), Is.EqualTo(expected));
    }

    [TestCase("0xB1 FOTA_CONTROL", Models.BudsCore, false)]
    [TestCase("0xB1 OTA_VERSION_PUSH", Models.BudsPlus, false)]
    [TestCase("0x73 SETTING_INFO", Models.Buds2, false)]
    [TestCase("0x8E TAP_TEST_MODE_EVENT", Models.Buds3, false)]
    [TestCase("0xE7 SET_ADAPTIVE_ANC", Models.Buds3Pro, false)]
    [TestCase("0xF1 DEBUG_ERROR_CODE", Models.Buds4Pro, false)]
    [TestCase("0xF2 DEBUG_ERR", Models.Buds4Pro, false)]
    [TestCase("0xFA DEBUG_AUDIO_FEATURE", Models.Buds4, false)]
    [TestCase("0x8A SET_INBAND_RINGTONE", Models.BudsOn, false)]
    [TestCase("0x8A SLEEP_DETECTED", Models.Buds4, false)]
    [TestCase("0x8A SLEEP_DETECTED", Models.BudsOn, true)]
    [TestCase("0xF2 DEBUG_ERROR_CODE", Models.Buds4Pro, true)]
    [TestCase("SET_LINEAR_VOLUME", Models.Buds4Pro, false)]
    [TestCase("DEBUG_ERROR_CODE, DEBUG_EVENT", Models.Buds4Pro, false)]
    [TestCase("256", Models.Buds4Pro, false)]
    [TestCase("-1", Models.Buds4Pro, false)]
    [TestCase("0x100", Models.Buds4Pro, false)]
    public void InvalidOrStaleTextDoesNotResolveToAnId(string input, Models model, bool alternative)
    {
        Assert.That(DeveloperMessageIds.Parse(input, model, alternative), Is.Null);
    }
}
