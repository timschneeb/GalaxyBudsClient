using System;
using System.Globalization;
using System.Linq;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Interface.Developer;

internal static class DeveloperMessageIds
{
    public static string Format(MsgIds id, Models model = Models.NULL) =>
        $"0x{(int)id:X2} {FirmwareSppMessageNames.GetName(model, id) ?? id.ToStringFast()}";

    public static string[] GetSuggestions(Models model, bool alternative) =>
        UsesFirmwareNames(model, alternative)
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
                   (UsesFirmwareNames(model, alternative) &&
                    input.Equals(Format(id, model), StringComparison.OrdinalIgnoreCase))
                ? id
                : null;
        }

        // A bare name always refers to the app's enum. Numbered suggestions carry firmware names.
        return !input.Contains(',') && Enum.TryParse<MsgIds>(input, ignoreCase: true, out var legacyId) &&
               (int)legacyId is >= byte.MinValue and <= byte.MaxValue
            ? legacyId
            : null;
    }

    private static bool UsesFirmwareNames(Models model, bool alternative) =>
        !alternative && FirmwareSppMessageNames.HasTable(model);
}
