using System;
using System.Collections.Generic;
using System.Linq;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Platform.Model;

namespace GalaxyBudsClient.Model.Specifications;

public static class DeviceSpecHelper
{
    private static readonly List<IDeviceSpec> Specs = [];
        
    static DeviceSpecHelper()
    {
        Specs.Add(new StubDeviceSpec());
        Specs.Add(new BudsDeviceSpec());
        Specs.Add(new BudsPlusDeviceSpec());
        Specs.Add(new BudsLiveDeviceSpec());
        Specs.Add(new BudsProDeviceSpec());
        Specs.Add(new Buds2ProDeviceSpec()); // important: B2Pro is added before B2 to avoid false positives
        Specs.Add(new Buds2DeviceSpec());
        Specs.Add(new BudsFeDeviceSpec());
        Specs.Add(new Buds3ProDeviceSpec()); // important: B3Pro is added before B3 to avoid false positives
        Specs.Add(new Buds3FeDeviceSpec());
        Specs.Add(new Buds3DeviceSpec());
        Specs.Add(new BudsCoreDeviceSpec());
        Specs.Add(new Buds4ProDeviceSpec());
        Specs.Add(new Buds4DeviceSpec());
        Specs.Add(new BudsOnDeviceSpec());
    }
    
    public static IDeviceSpec? FindByDevice(BluetoothDevice device)
    {
        const string deviceIdPrefix = "d908aab5-7a90-4cbe-8641-86a553db";
        var services = device.ServiceUuids ?? [];
        var hasDeviceId = false;
        foreach (var service in services)
        {
            // The last two bytes are a big-endian device ID, even on renamed buds.
            var uuid = service.ToString("D");
            if (!uuid.StartsWith(deviceIdPrefix, StringComparison.Ordinal))
                continue;

            hasDeviceId = true;
            var id = (DeviceIds)Convert.ToUInt16(uuid[deviceIdPrefix.Length..], 16);
            if (id.GetAssociatedModel() is Models model)
                return FindByModel(model);
        }

        if (device.Name.Contains("Galaxy Able", StringComparison.OrdinalIgnoreCase))
            return FindByModel(Models.BudsOn);

        var named = Specs.FirstOrDefault(spec => device.Name.Contains(spec.DeviceBaseName, StringComparison.OrdinalIgnoreCase));
        if (named != null || hasDeviceId || !services.Contains(Uuids.SppNew))
            return named;

        // Older renamed devices may advertise only the shared SPP service.
        return FindByModel(services.Contains(Uuids.Handsfree) && services.Contains(Uuids.LeAudio)
            ? Models.Buds2Pro : Models.Buds2);
    }
        
    public static IDeviceSpec? FindByModel(Models model)
    {
        return Specs.FirstOrDefault(spec => model == spec.Device);
    }
}
