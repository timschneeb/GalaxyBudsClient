using System;
using System.Collections.Generic;
using System.Linq;

namespace GalaxyBudsClient.Platform.WindowsRT
{
    /// <summary>
    /// Remembers which devices are connected over Bluetooth LE.
    /// With LE Audio, Windows lists each earbud as a separate LE device. They share the container id with the
    /// classic entry, which is reported as disconnected as long as nothing uses it.
    /// </summary>
    internal class LeConnectionTracker
    {
        private readonly Dictionary<string, (Guid ContainerId, bool IsConnected)> _devices = new();

        public bool IsConnected(Guid containerId)
        {
            lock (_devices)
            {
                return containerId != Guid.Empty &&
                       _devices.Values.Any(x => x.ContainerId == containerId && x.IsConnected);
            }
        }

        public void Add(string id, Guid containerId, bool isConnected)
        {
            lock (_devices)
            {
                _devices[id] = (containerId, isConnected);
            }
        }

        public void Remove(string id)
        {
            lock (_devices)
            {
                _devices.Remove(id);
            }
        }

        /// <returns>Container id if the first earbud has connected, otherwise null</returns>
        public Guid? Update(string id, bool isConnected)
        {
            lock (_devices)
            {
                if (!_devices.TryGetValue(id, out var device))
                    return null;

                var wasConnected = IsConnected(device.ContainerId);
                _devices[id] = device with { IsConnected = isConnected };
                return !wasConnected && IsConnected(device.ContainerId) ? device.ContainerId : null;
            }
        }
    }
}
