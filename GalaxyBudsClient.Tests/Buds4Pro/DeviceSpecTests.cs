using FluentAssertions;
using GalaxyBudsClient.Model.Specifications;

namespace GalaxyBudsClient.Tests.Buds4Pro;

[TestFixture]
public class DeviceSpecTests
{
    [Test]
    public void Buds4_DoesNotListFeaturesTheFirmwareIgnores()
    {
        // R540XXU0AZK2 only acknowledges SET_CUSTOM_AMBIENT and has no
        // SET_SIDE_DOUBLE_TAP handler
        IDeviceSpec spec = new Buds4DeviceSpec();

        spec.Supports(Features.AmbientSoundVolume).Should().BeTrue();
        spec.Supports(Features.AmbientCustomize).Should().BeFalse();
        spec.Supports(Features.DoubleTapVolume).Should().BeFalse();
    }

    [Test]
    public void Buds4Pro_KeepsAmbientCustomize()
    {
        IDeviceSpec spec = new Buds4ProDeviceSpec();

        spec.Supports(Features.AmbientCustomize).Should().BeTrue();
        spec.Supports(Features.DoubleTapVolume).Should().BeFalse();
    }
}
