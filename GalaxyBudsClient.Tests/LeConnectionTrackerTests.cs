#if WINDOWS
using FluentAssertions;
using GalaxyBudsClient.Platform.WindowsRT;

namespace GalaxyBudsClient.Tests;

[TestFixture]
public class LeConnectionTrackerTests
{
    private static readonly Guid Buds = Guid.NewGuid();
    private static readonly Guid Phone = Guid.NewGuid();

    private static LeConnectionTracker Create(bool left, bool right)
    {
        var tracker = new LeConnectionTracker();
        tracker.Add("left", Buds, left);
        tracker.Add("right", Buds, right);
        tracker.Add("phone", Phone, false);
        return tracker;
    }

    [TestCase(false, false, false)]
    [TestCase(true, false, true)]
    [TestCase(false, true, true)]
    [TestCase(true, true, true)]
    public void IsConnected_IfAnyEarbudIsConnected(bool left, bool right, bool expected)
    {
        var tracker = Create(left, right);

        tracker.IsConnected(Buds).Should().Be(expected);
        tracker.IsConnected(Phone).Should().BeFalse();
    }

    [Test]
    public void Update_ReportsOnlyFirstEarbud()
    {
        var tracker = Create(false, false);

        tracker.Update("left", true).Should().Be(Buds);
        tracker.Update("left", true).Should().BeNull();
        tracker.Update("right", true).Should().BeNull();
        tracker.Update("left", false).Should().BeNull();
        tracker.Update("left", true).Should().BeNull();
    }

    [Test]
    public void Update_ReportsAgainAfterBothWereDisconnected()
    {
        var tracker = Create(true, true);

        tracker.Update("left", false).Should().BeNull();
        tracker.IsConnected(Buds).Should().BeTrue();
        tracker.Update("right", false).Should().BeNull();
        tracker.IsConnected(Buds).Should().BeFalse();
        tracker.Update("right", true).Should().Be(Buds);
    }

    [Test]
    public void UnknownDevices_AreNotConnected()
    {
        var tracker = Create(true, true);
        tracker.Add("no container", Guid.Empty, true);

        tracker.IsConnected(Guid.Empty).Should().BeFalse();
        tracker.Update("unknown", true).Should().BeNull();

        tracker.Remove("left");
        tracker.Remove("right");
        tracker.IsConnected(Buds).Should().BeFalse();
    }
}
#endif
