using System;
using System.Globalization;
using System.Linq;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Interface.Developer;

internal static class DeveloperMessageIds
{
    public static string Format(MsgIds id, Models model = Models.NULL)
    {
        var name = FirmwareSppMessageNames.GetName(model, id) ?? GetManagerName(model, id) ?? id.ToStringFast();
        return $"0x{(int)id:X2} {name}";
    }

    // Model-specific labels from Samsung's Android managers where no TWU table was found.
    private static string? GetManagerName(Models model, MsgIds id) => (model, (int)id) switch
    {
        (Models.Buds, 0x62) => "SPP_DEBUGMODE_BT_RSSI_STATUS",
        (Models.Buds, (int)LegacyMsgIds.SPP_ROLE_STATE) => nameof(LegacyMsgIds.SPP_ROLE_STATE),
        (Models.Buds, (int)LegacyMsgIds.AMBIENT_VOICE_FOCUS) => nameof(LegacyMsgIds.AMBIENT_VOICE_FOCUS),
        (Models.Buds, (int)LegacyMsgIds.AMBIENT_WEARING_STATUS_UPDATED) =>
            nameof(LegacyMsgIds.AMBIENT_WEARING_STATUS_UPDATED),
        (Models.Buds or Models.BudsPlus, 0xB0) => "FOTA_SESSION",
        (Models.Buds or Models.BudsPlus, 0xB1) => "FOTA_CONTROL",
        (Models.Buds or Models.BudsPlus, 0xB2) => "FOTA_DOWNLOAD_DATA",
        (Models.Buds or Models.BudsPlus, 0xB3) => "FOTA_UPDATED",
        (Models.BudsPlus or Models.BudsLive or Models.BudsPro, 0x93) => "TOUCHPAD_OTHER_OPTION",
        (Models.BudsLive or Models.BudsPro, 0x41) => "METERING",
        (Models.BudsLive, (int)LegacyMsgIds.TAP_TEST_MODE_EVENT) => nameof(LegacyMsgIds.TAP_TEST_MODE_EVENT),
        (Models.BudsCore, 0xB1) => "OTA_VERSION_PUSH",
        (Models.BudsCore, 0xB2) => "OTA_PARA_NEGOTIATION",
        (Models.BudsCore, 0xB3) => "OTA_DATA_START",
        (Models.BudsCore, 0xB6) => "OTA_DATA_FINISH",
        (Models.BudsCore, 0xB8) => "OTA_UPDATE_REQUEST",
        (Models.BudsCore, 0xC0) => "OTA_DATA_TRANS",
        (Models.BudsCore, 0xC1) => "OTA_DATA_PROGRESS",
        (Models.BudsCore, 0xC4) => "OTA_ERROR_REPORT",
        _ => null
    };

    public static string[] GetSuggestions(Models model, bool alternative) =>
        UsesNumberedIds(model, alternative)
            ? Enum.GetValues<MsgIds>().Select(id => Format(id, model)).ToArray()
            : Enum.GetNames<MsgIds>().Order().ToArray();

    public static MsgIds? Parse(string? text, Models model, bool alternative)
    {
        var input = text.AsSpan().Trim();
        if (input.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            var separator = input.IndexOf(' ');
            var digits = separator < 0 ? input[2..] : input[2..separator];
            if (!byte.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
                return null;

            var id = (MsgIds)value;
            return separator < 0 ||
                   (UsesNumberedIds(model, alternative) &&
                    input.Equals(Format(id, model), StringComparison.OrdinalIgnoreCase))
                ? id
                : null;
        }

        // Bare names refer to the client enum. Numbered suggestions carry model-specific names.
        return !input.Contains(',') && Enum.TryParse<MsgIds>(input, ignoreCase: true, out var legacyId) &&
               (int)legacyId is >= byte.MinValue and <= byte.MaxValue
            ? legacyId
            : null;
    }

    private static bool UsesNumberedIds(Models model, bool alternative) =>
        !alternative && model != Models.NULL;
}
