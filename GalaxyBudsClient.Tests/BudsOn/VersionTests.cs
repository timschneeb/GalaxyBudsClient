using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests.BudsOn;

public class VersionTests
{
    [TestCase(Models.BudsOn, "U600XXU0AZK4", "U600XXE0AYG2")]
    [TestCase(Models.Buds4Pro, "R640XXU0AZK4", "R640XXE0AYG2")]
    [TestCase(Models.BudsFe, "R400NXXU0AZK4", "R400NXXE0AYG2")]
    public void VersionInfoUsesTheModelBuildPrefix(Models model, string left, string right)
    {
        var decoder = new DebugModeVersionDecoder(new SppMessage(
            MsgIds.VERSION_INFO, MsgTypes.Response, [0x12, 0x34, 1, 0xBA, 4, 0, 0xA6, 2, 1, 2], model));

        using var scope = Assert.EnterMultipleScope();
        Assert.That(decoder.LeftSoftwareVersion, Is.EqualTo(left));
        Assert.That(decoder.RightSoftwareVersion, Is.EqualTo(right));
        Assert.That(decoder.HasSoftwareVersion, Is.True);
    }

    [Test]
    public void MissingModelDoesNotPreventTheVersionFallback()
    {
        var decoder = new DebugModeVersionDecoder(new SppMessage(
            MsgIds.VERSION_INFO, MsgTypes.Response, new byte[10], Models.NULL));

        Assert.That(decoder.HasSoftwareVersion, Is.False);
    }

    [Test]
    public void DebugGetAllDataPreservesTheBudsOnBuild()
    {
        var payload = new byte[125];
        payload[1] = 0x12;
        "U600XXU0AZK4"u8.CopyTo(payload.AsSpan(2));

        var decoder = new DebugGetAllDataDecoder(new SppMessage(
            MsgIds.DEBUG_GET_ALL_DATA, MsgTypes.Response, payload, Models.BudsOn));

        using var scope = Assert.EnterMultipleScope();
        Assert.That(decoder.SoftwareVersion, Is.EqualTo("U600XXU0AZK4"));
        Assert.That(decoder.HardwareVersion, Is.EqualTo("rev1.2"));
    }
}
