using GalaxyBudsClient.Platform;

namespace GalaxyBudsClient.Tests;

[TestFixture]
internal class MultipointPatcherTests
{
    [TestCase(true, 2, MultipointPatcher.ApplyResult.Verified)]
    [TestCase(true, 3, MultipointPatcher.ApplyResult.Verified)]
    [TestCase(true, null, MultipointPatcher.ApplyResult.Unconfirmed)]
    [TestCase(true, 0, MultipointPatcher.ApplyResult.Failed)]
    [TestCase(true, 1, MultipointPatcher.ApplyResult.Failed)]
    [TestCase(true, 4, MultipointPatcher.ApplyResult.Failed)]
    [TestCase(false, null, MultipointPatcher.ApplyResult.Failed)]
    [TestCase(false, 2, MultipointPatcher.ApplyResult.Failed)]
    public void ReadbackRequiresConnectedChannelAndSupportedVersion(bool connected, int? version, MultipointPatcher.ApplyResult expected)
    {
        var result = MultipointPatcher.ClassifyReadback(connected, (byte?)version);
        Assert.That(result, Is.EqualTo(expected));
    }
}
