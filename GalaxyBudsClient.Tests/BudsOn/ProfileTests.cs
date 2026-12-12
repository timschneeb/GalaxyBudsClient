using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Firmware;
using GalaxyBudsClient.Model.Specifications;
using GalaxyBudsClient.Platform.Model;

namespace GalaxyBudsClient.Tests.BudsOn;

public class ProfileTests
{
    private static Models? Identify(string name, params Guid[] services) =>
        DeviceSpecHelper.FindByDevice(new BluetoothDevice(name, "", true, true, new BluetoothCoD(0), services))?.Device;

    [TestCase("Galaxy Buds On (9A2F)")]
    [TestCase("Buds On")]
    [TestCase("Galaxy Able (9A2F)")]
    public void NameTakesPriorityOverSharedServiceHeuristics(string name)
    {
        Assert.That(Identify(name), Is.EqualTo(Models.BudsOn));
        Assert.That(Identify(name, Uuids.SppNew, Uuids.LeAudio, Uuids.Handsfree), Is.EqualTo(Models.BudsOn));
    }

    [TestCase("016b", Models.BudsOn)]
    [TestCase("016c", Models.BudsOn)]
    [TestCase("016d", Models.BudsOn)]
    [TestCase("0167", Models.Buds4Pro)]
    public void ModelIdTakesPriorityOverBluetoothName(string suffix, Models model)
    {
        var service = Guid.Parse("d908aab5-7a90-4cbe-8641-86a553db" + suffix);
        Assert.That(Identify("My Buds", service), Is.EqualTo(model));
        Assert.That(Identify("Galaxy Buds2", Uuids.SppNew, service), Is.EqualTo(model));
    }

    [Test]
    public void UnknownServicesAndOlderModelsKeepTheirFallbacks()
    {
        Assert.That(Identify("Headphones"), Is.Null);
        Assert.That(Identify("Headphones", Uuids.SppNew, Guid.Parse("d908aab5-7a90-4cbe-8641-86a553dbffff")), Is.Null);
        Assert.That(Identify("Headphones", Uuids.SppNew), Is.EqualTo(Models.Buds2));
        Assert.That(Identify("Headphones", Uuids.SppNew, Uuids.Handsfree, Uuids.LeAudio), Is.EqualTo(Models.Buds2Pro));
        Assert.That(Identify("Galaxy Buds4 Pro", Uuids.SppNew), Is.EqualTo(Models.Buds4Pro));
    }

    [Test]
    public void FirmwareAndSkuIdentifyTheSameDevice()
    {
        var data = "SM-U600NZKAKOO"u8.ToArray();
        var sku = new DebugSkuDecoder(new SppMessage(MsgIds.DEBUG_SKU, MsgTypes.Response, data, Models.BudsOn));
        Assert.That(sku.ModelFromSku(), Is.EqualTo(Models.BudsOn));
        Assert.That(FirmwareBinary.DetectModel(in data), Is.EqualTo(Models.BudsOn));
        Assert.That(Models.BudsOn.GetModelMetadataAttribute()?.BuildPrefix, Is.EqualTo("U600"));
    }

    [Test]
    public void OnlySupportedControlsAreExposed()
    {
        var spec = DeviceSpecHelper.FindByModel(Models.BudsOn)!;
        Assert.That(spec.ServiceUuid, Is.EqualTo(Uuids.SppNew));
        Assert.That(spec.TrayShortcuts, Is.EqualTo(new[] { TrayItemTypes.ToggleEqualizer }));
        foreach (var feature in new[] { Features.AutomaticEarDetection, Features.AutoPauseResume, Features.VoiceCommands,
                     Features.CustomEqualizer, Features.TouchHoldVolume, Features.AdvancedTouchLockForCalls })
            Assert.That(spec.Supports(feature, 1), Is.True, feature.ToString());
        foreach (var feature in new[] { Features.NoiseControl, Features.Anc, Features.AmbientSound, Features.LoudSoundReduction,
                     Features.AdvancedTouchLockSwipe, Features.GearFitTest, Features.FirmwareUpdates })
            Assert.That(spec.Supports(feature, 1), Is.False, feature.ToString());
    }
}
