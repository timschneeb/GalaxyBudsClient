using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Rfcomm;
using Windows.Devices.Enumeration;
using Windows.Networking.Sockets;
using Windows.Storage.Streams;
using GalaxyBudsClient.Platform.Interfaces;
using Serilog;
using BluetoothDevice = GalaxyBudsClient.Platform.Model.BluetoothDevice;
#pragma warning disable CS1998 // Async method lacks 'await' operators and will run synchronously
#pragma warning disable CS0169 // Field is never used

namespace GalaxyBudsClient.Platform.WindowsRT
{
    public class BluetoothService : IBluetoothService, IDisposable
    {
        public event EventHandler<BluetoothException>? BluetoothErrorAsync;
        public event EventHandler? Connecting;
        public event EventHandler? Connected;
        public event EventHandler? RfcommConnected;
        public event EventHandler<string>? Disconnected;
        public event EventHandler<byte[]>? NewDataAvailable;
        public bool IsStreamConnected { set; get; }
        public bool IsConnecting { set; get; }

        /// Earbuds that use LE Audio answer only some of the attempts to reach them over classic Bluetooth
        private const int MaxServiceLookups = 10;

        private readonly DeviceWatcher _deviceWatcher;
        private readonly DeviceWatcher? _leDeviceWatcher;
        private volatile bool _disposed;
        private StreamSocket? _socket;
        private DataWriter? _writer;
        private RfcommDeviceService? _service;
        private global::Windows.Devices.Bluetooth.BluetoothDevice? _bluetoothDevice;
        private string _currentUuid = string.Empty;
        private int _activeLookups;

        private Task? _loop; 
        private CancellationTokenSource _readerCancellation = new();
        private CancellationTokenSource _loopCancellation = new();
        private CancellationTokenSource _connectCancellation = new();

        private readonly ConcurrentDictionary<string, BluetoothDeviceRt> _deviceCache = new();
        private readonly LeConnectionTracker _leConnections = new();
        
        public BluetoothService()
        {
            Connecting += (sender, args) => IsConnecting = true;
            Connected += (sender, args) => IsConnecting = false;
            BluetoothErrorAsync += (sender, exception) =>
            {
                IsConnecting = false;
                IsStreamConnected = false;
            };
            Disconnected += (sender, exception) =>
            {
                IsConnecting = false;
                IsStreamConnected = false;
            };
            
            string[] requestedProperties = { 
                "System.Devices.Aep.DeviceAddress", 
                "System.Devices.Aep.IsConnected",
                "System.Devices.Aep.IsPaired",
                "System.Devices.Aep.ContainerId"
            };

            try
            {
                _deviceWatcher = DeviceInformation.CreateWatcher(
                    "(System.Devices.Aep.ProtocolId:=\"{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}\")",
                    requestedProperties,
                    DeviceInformationKind.AssociationEndpoint);

                _deviceWatcher.Added += async (watcher, deviceInfo) =>
                {
                    Log.Debug("WindowsRT.BluetoothService: Device added: {DeviceInfoId}", deviceInfo.Id);
                    if (deviceInfo.Name != string.Empty)
                    {
                        try
                        {
                            _deviceCache[deviceInfo.Id] =
                                new BluetoothDeviceRt(deviceInfo, await GetKnownServicesAsync(deviceInfo.Id), _leConnections);
                        }
                        catch (ArgumentException)
                        {
                            // Left over from another Bluetooth adapter. The same earbuds are listed again for
                            // the current one, so don't offer an entry that can't be connected.
                            Log.Warning("WindowsRT.BluetoothService: Ignoring {Id}, not usable with this adapter", deviceInfo.Id);
                        }
                    }
                };
               
                _deviceWatcher.Updated += async (watcher, deviceInfoUpdate) =>
                {
                    Log.Debug("WindowsRT.BluetoothService: Device updated: {Id}", deviceInfoUpdate.Id);
                    if (!_deviceCache.TryGetValue(deviceInfoUpdate.Id, out var device))
                        return;

                    // Unhandled exceptions in here would terminate the app
                    try
                    {
                        if (string.Equals(device.Address, _bluetoothDevice?.BluetoothAddressAsString(),
                                StringComparison.CurrentCultureIgnoreCase) &&
                            deviceInfoUpdate.Properties.TryGetValue("System.Devices.Aep.IsConnected", out var value) &&
                            value is bool isConnected)
                        {
                            if (isConnected && _activeLookups > 0)
                            {
                                // Caused by our own lookup, which can't be stopped if the attempt gets cancelled
                                Log.Debug("WindowsRT.BluetoothService: Target device connected by service lookup");
                            }
                            else if (isConnected)
                            {
                                Log.Debug($"WindowsRT.BluetoothService: Target device connected");
                                _ = ConnectAsync(device.Address, _currentUuid, CancellationToken.None);
                            }
                            else
                            {
                                Log.Debug($"WindowsRT.BluetoothService: Target device disconnected");
                                Disconnected?.Invoke(this, "Device disconnected");
                            }
                        }

                        device.Update(deviceInfoUpdate, await GetKnownServicesAsync(deviceInfoUpdate.Id));
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "WindowsRT.BluetoothService: Failed to handle device update");
                    }
                };

                _deviceWatcher.Removed += (watcher, deviceInfoUpdate) =>
                {
                    Log.Debug("WindowsRT.BluetoothService: Device removed: {Id}", deviceInfoUpdate.Id);
                    
                    if (_deviceCache.TryRemove(deviceInfoUpdate.Id, out var device) &&
                        string.Equals(device.Address, _bluetoothDevice?.BluetoothAddressAsString(),
                            StringComparison.CurrentCultureIgnoreCase))
                    {
                        Log.Debug($"WindowsRT.BluetoothService: Target device removed");
                        Disconnected?.Invoke(this,
                            "Device was removed/un-paired from Windows. Please check your computer's Bluetooth settings.");
                    }
                };

                _deviceWatcher.EnumerationCompleted += (watcher, obj) =>
                {
                    Log.Debug("WindowsRT.BluetoothService: Device enumeration complete");
                };

                _deviceWatcher.Stopped += (watcher, obj) =>
                {
                    Log.Warning("WindowsRT.BluetoothService: Device watcher stopped");
                };

                _deviceWatcher.Start();
                Log.Debug("WindowsRT.BluetoothService: Device watcher launched");
            }
            catch (ArgumentException ex)
            {
                Log.Error(ex, "WindowsRT.BluetoothService: Failed to set up device watcher. Protocol GUID probably not found");
                throw new PlatformNotSupportedException("Failed to set up device watcher. Make sure you have a compatible Bluetooth driver installed.");
            }

            _leDeviceWatcher = StartLeDeviceWatcher(requestedProperties);
        }
        
        /// <summary>
        /// Windows may connect the earbuds only over LE Audio. The classic device is still used to talk to them,
        /// but it doesn't tell when they are connected.
        /// </summary>
        private DeviceWatcher? StartLeDeviceWatcher(string[] requestedProperties)
        {
            try
            {
                var watcher = DeviceInformation.CreateWatcher(
                    BluetoothLEDevice.GetDeviceSelectorFromPairingState(true),
                    requestedProperties,
                    DeviceInformationKind.AssociationEndpoint);

                watcher.Added += (_, info) => _leConnections.Add(info.Id, info.GetContainerId(),
                    info.Properties.TryGetValue("System.Devices.Aep.IsConnected", out var value) && value is true);
                watcher.Removed += (_, update) => _leConnections.Remove(update.Id);
                watcher.Updated += (_, update) =>
                {
                    if (update.Properties.TryGetValue("System.Devices.Aep.IsConnected", out var value) &&
                        value is bool isConnected &&
                        _leConnections.Update(update.Id, isConnected) is { } containerId)
                    {
                        OnLeDeviceConnected(containerId);
                    }
                };

                watcher.Start();
                return watcher;
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "WindowsRT.BluetoothService: Failed to set up LE device watcher");
                return null;
            }
        }

        private void OnLeDeviceConnected(Guid containerId)
        {
            var target = _bluetoothDevice?.BluetoothAddressAsString();
            if (_disposed || target == null || !_deviceCache.Values.Any(x => x.ContainerId == containerId &&
                    string.Equals(x.Address, target, StringComparison.CurrentCultureIgnoreCase)))
                return;

            Log.Debug("WindowsRT.BluetoothService: Target device connected over LE");
            _ = ConnectAsync(target, _currentUuid, CancellationToken.None);
        }

        /// <returns>Null if the services are unknown, for example because Bluetooth is turned off</returns>
        /// <exception cref="ArgumentException">The device belongs to another Bluetooth adapter</exception>
        private static async Task<Guid[]?> GetKnownServicesAsync(string deviceId)
        {
            try
            {
                var device = await global::Windows.Devices.Bluetooth.BluetoothDevice.FromIdAsync(deviceId);
                if (device == null)
                {
                    Log.Warning("WindowsRT.BluetoothService: Device object of {Id} unavailable", deviceId);
                    return null;
                }

                var services = await device.GetRfcommServicesAsync(BluetoothCacheMode.Cached);
                return services?.Services?.Select(x => x.ServiceId.Uuid).ToArray();
            }
            catch (Exception ex) when (ex is not ArgumentException)
            {
                Log.Error(ex, "WindowsRT.BluetoothService: Failed to query services of {Id}", deviceId);
                return null;
            }
        }

        public async Task ConnectAsync(string macAddress, string serviceUuid, CancellationToken cancelToken)
        {
            if (IsConnecting)
            {
                Log.Debug($"WindowsRT.BluetoothService: Already connecting. Skipping request.");
                return;
            }
            if (IsStreamConnected)
            {
                Log.Debug($"WindowsRT.BluetoothService: Already connected. Skipping request.");
                return;
            }
            
            var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancelToken);
            Interlocked.Exchange(ref _connectCancellation, cancellation).Cancel();

            _currentUuid = serviceUuid;
            Connecting?.Invoke(this, EventArgs.Empty);

            try
            {
                // Prefer the entry of the adapter that is connected to the device
                var matches = _deviceCache.Values.Where(x =>
                    string.Equals(x.Address, macAddress, StringComparison.CurrentCultureIgnoreCase))
                    .OrderByDescending(x => x.IsClassicConnected).ToList();
                if (matches.Count <= 0)
                {
                    Log.Error("WindowsRT.BluetoothService: Registered device not available. Expected MAC: {MacAddress}", macAddress);
                    BluetoothErrorAsync?.Invoke(this, new BluetoothException(
                        BluetoothException.ErrorCodes.ConnectFailed,
                        "Device unavailable. No device with the registered MAC address found nearby. If you are certain that your earbuds are connected to this computer, please unregister them and try again."));
                    return;
                }

                Log.Debug("WindowsRT.BluetoothService: Selected \'{Name}\' ({Address}) from cache as target", matches[0].Name, matches[0].Address);

                // Windows can report denied access even though connecting works.
                // Try anyway and only use the status to explain a failed connection.
                var accessStatus = DeviceAccessInformation.CreateFromId(matches[0].Id).CurrentStatus;
                var accessError = accessStatus switch
                {
                    DeviceAccessStatus.DeniedByUser => "This app does not have access to connect to the remote device. Please grant access in Settings > Privacy > Other Devices",
                    DeviceAccessStatus.DeniedBySystem => "Access denied by system. This app does not have access to connect to the remote device",
                    _ => null
                };
                if (accessError != null)
                    Log.Warning("WindowsRT.BluetoothService: Device access status is {Status}. Trying to connect anyway", accessStatus);

                // If not, try to get the Bluetooth device
                try
                {
                    _bluetoothDevice = await global::Windows.Devices.Bluetooth.BluetoothDevice.FromIdAsync(matches[0].Id);
                }
                catch (Exception ex)
                {
                    Log.Error("WindowsRT.BluetoothService: Error while getting Bluetooth device from cached id: {Message}", ex.Message);
                    BluetoothErrorAsync?.Invoke(this,
                        new BluetoothException(BluetoothException.ErrorCodes.ConnectFailed,
                            ex.Message));
                    return;
                }

                // If we were unable to get a valid Bluetooth device object,
                // it's most likely because the user has specified that all unpaired devices
                // should not be interacted with.
                if (_bluetoothDevice == null)
                {
                    Log.Error($"WindowsRT.BluetoothService: BluetoothDevice.FromIdAsync returned NULL");
                    BluetoothErrorAsync?.Invoke(this,
                        new BluetoothException(BluetoothException.ErrorCodes.ConnectFailed,
                            accessError ?? "Unable to retrieve device object. Try to re-pair your Bluetooth device."));
                    return;
                }

                var service = await FindServiceAsync(_bluetoothDevice, matches[0], new Guid(serviceUuid), cancellation.Token);

                // Cancelled, or another backend took over in the meantime
                if (_disposed || cancellation.IsCancellationRequested)
                {
                    service?.Dispose();
                    return;
                }

                if (service != null)
                {
                    _service = service;
                }
                else
                {
                    Log.Error($"WindowsRT.BluetoothService: SPP service not discovered");
                    BluetoothErrorAsync?.Invoke(this,
                        new BluetoothException(BluetoothException.ErrorCodes.ConnectFailed,
                            accessError ?? "Unable to find Bluetooth service. Your earbuds are out of range or ran out of battery."));
                    return;
                }

                lock (this)
                {
                    _socket = new StreamSocket();
                }

                try
                {
                    await _socket.ConnectAsync(_service.ConnectionHostName, _service.ConnectionServiceName);
                    Connected?.Invoke(this, EventArgs.Empty);
                    Log.Debug($"WindowsRT.BluetoothService: Connected");

                    _writer = new DataWriter(_socket.OutputStream);

                    Log.Debug("WindowsRT.BluetoothService: Launching BluetoothServiceLoop...");
                    RfcommConnected?.Invoke(this, EventArgs.Empty);

                    IsStreamConnected = true;

                    _loopCancellation = new CancellationTokenSource();
                    _loop = Task.Run(BluetoothServiceLoop);
                }
                catch (Exception ex) when ((uint) ex.HResult == 0x80070490) // ERROR_ELEMENT_NOT_FOUND
                {
                    Log.Error(
                        "WindowsRT.BluetoothService: Error while connecting (HRESULT: ERROR_ELEMENT_NOT_FOUND): {Message}", ex.Message);
                    BluetoothErrorAsync?.Invoke(this,
                        new BluetoothException(BluetoothException.ErrorCodes.ConnectFailed,
                            "SPP server on remote device unavailable. Please reboot your earbuds by placing both into the case and closing it. (ERROR_ELEMENT_NOT_FOUND)"));
                }
                catch (Exception ex) when ((uint) ex.HResult == 0x80072740) // WSAEADDRINUSE
                {
                    Log.Error("WindowsRT.BluetoothService: Address already in use");
                    BluetoothErrorAsync?.Invoke(this,
                        new BluetoothException(BluetoothException.ErrorCodes.ConnectFailed,
                            "Target address already in use. Only one app can talk to the Galaxy Buds at a time. " +
                            "Please make sure to close duplicate instances of this app and close all applications that are interacting with the configuration protocol of the earbuds, such as Samsung's official app."));
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "WindowsRT.BluetoothService: Unknown error while connecting");
                BluetoothErrorAsync?.Invoke(this,
                    new BluetoothException(BluetoothException.ErrorCodes.ConnectFailed,
                        ex.Message));

            }
        }

        private async Task<RfcommDeviceService?> FindServiceAsync(global::Windows.Devices.Bluetooth.BluetoothDevice device,
            BluetoothDeviceRt entry, Guid serviceUuid, CancellationToken cancelToken)
        {
            for (var i = 1; !_disposed && !cancelToken.IsCancellationRequested; i++)
            {
                RfcommDeviceServicesResult result;
                Interlocked.Increment(ref _activeLookups);
                try
                {
                    // This should return a list of uncached Bluetooth services (so if the server was not active when paired, it will still be detected by this call
                    result = await device.GetRfcommServicesForIdAsync(
                        RfcommServiceId.FromUuid(serviceUuid), BluetoothCacheMode.Uncached);
                }
                finally
                {
                    Interlocked.Decrement(ref _activeLookups);
                }

                if (result.Services.Count > 0)
                    return result.Services[0];

                if (i >= MaxServiceLookups || !_leConnections.IsConnected(entry.ContainerId))
                    break;

                Log.Debug("WindowsRT.BluetoothService: SPP service not discovered, but connected over LE. Trying again ({Count})", i);
                await Task.Delay(1000, CancellationToken.None);
            }

            return null;
        }

        public async Task DisconnectAsync()
        {
            Log.Debug("WindowsRT.BluetoothService: Closing connection...");

            _connectCancellation.Cancel();
            _loopCancellation?.Cancel();
            
            if (_writer != null)
            {
                try
                {
                    _writer.DetachStream();
                    _writer = null;
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "WindowsRT.BluetoothService: Exception while detaching writer stream");
                }
            }

            if (_service != null)
            {
                _service.Dispose();
                _service = null;
            }
            lock (this)
            {
                if (_socket != null)
                {
                    _socket.Dispose();
                    _socket = null;
                }
            }

            IsConnecting = false;
            IsStreamConnected = false;
            Log.Debug("WindowsRT.BluetoothService: Memory freed. Disconnected");
            await Task.CompletedTask;
        }

        public async Task SendAsync(byte[] data)
        {
            if (!IsStreamConnected)
            {
                Log.Error("WindowsRT.BluetoothService: Cannot send message. Not connected");
                BluetoothErrorAsync?.Invoke(this, new BluetoothException(BluetoothException.ErrorCodes.SendFailed,
                    "Stream disconnected while dispatching a message"));
                await DisconnectAsync();
                return;
            }

            try
            {
                if (_writer == null)
                {
                    Log.Warning("WindowsRT.BluetoothService: Cannot send message. Writer is NULL");
                    IsStreamConnected = false;
                    BluetoothErrorAsync?.Invoke(this, new BluetoothException(BluetoothException.ErrorCodes.SendFailed,
                        "Stream disconnected while dispatching a message"));
                    await DisconnectAsync();    
                    return;
                }

                _writer.WriteBytes(data);
                await _writer.StoreAsync();
            }
            catch (Exception ex) when ((uint) ex.HResult == 0x80072745)
            {
                // The remote device has disconnected the connection
                Log.Error("WindowsRT.BluetoothService: Remote closed connection while dispatching message");
                BluetoothErrorAsync?.Invoke(this,
                    new BluetoothException(BluetoothException.ErrorCodes.SendFailed,
                        "Remote device closed connection: " + ex.HResult + " - " + ex.Message));
                await DisconnectAsync();
            }
            catch (Exception ex)
            {
                Log.Error("WindowsRT.BluetoothService: Error while sending: {Message}", ex.Message);       
                BluetoothErrorAsync?.Invoke(this,                                                                  
                    new BluetoothException(BluetoothException.ErrorCodes.SendFailed,                               
                        "Remote device closed connection: " + ex.HResult + " - " + ex.Message));  
                await DisconnectAsync();      
            }
        }

        public async Task<BluetoothDevice[]> GetDevicesAsync()
        {
            await Task.Delay(100);
            return _deviceCache.Values.Cast<BluetoothDevice>().ToArray();
        }

        public void Dispose()
        {
            _disposed = true;
            if (_deviceWatcher.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted)
                _deviceWatcher.Stop();
            if (_leDeviceWatcher?.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted)
                _leDeviceWatcher.Stop();
        }

        private async void BluetoothServiceLoop()
        {
            // A new connection replaces the token source; keep the one of this loop
            var cancelToken = _loopCancellation.Token;

            while (true)
            {
                try
                {
                    cancelToken.ThrowIfCancellationRequested();
                    Task.Delay(100).Wait(cancelToken);
                }
                catch (OperationCanceledException)
                {
                    IsStreamConnected = false;
                    Log.Debug("WindowsRT.BluetoothService: BluetoothServiceLoop cancelled");
                    return;
                }
                
                try
                {  
                    Stream? incoming = null;
                    if (_socket == null)
                    {
                        Log.Error($"WindowsRT.BluetoothService: StreamSocket is null");
                        BluetoothErrorAsync?.Invoke(this,
                            new BluetoothException(BluetoothException.ErrorCodes.ReceiveFailed, 
                                "Cannot retrieve incoming data stream. Device probably disconnected."));
                        await DisconnectAsync();    
                        return;
                    }
                
                    lock (_socket)
                    {
                        incoming = _socket?.InputStream.AsStreamForRead();
                    }

                    if (incoming == null)
                    {
                        Log.Error($"WindowsRT.BluetoothService: Cannot retrieve incoming data stream");
                        BluetoothErrorAsync?.Invoke(this,
                            new BluetoothException(BluetoothException.ErrorCodes.ReceiveFailed, 
                                "Cannot retrieve incoming data stream. Device probably disconnected."));
                        await DisconnectAsync();    
                        return;
                    }
                    
                    byte[] buffer = new byte[10000];
                    
                    var b = incoming.Read(buffer, 0, buffer.Length);
                    if (b == 0)
                    {
                        // Closed by us
                        if (cancelToken.IsCancellationRequested)
                            return;

                        // EOS
                        Log.Warning("WindowsRT.BluetoothService: End of stream. Connection closed by remote host");
                        await DisconnectAsync();
                        Disconnected?.Invoke(this, "Connection closed by the earbuds");
                        return;
                    }

                    buffer = buffer.ShrinkTo(b);

                    NewDataAvailable?.Invoke(this, buffer);
                }
                catch (Exception) when (cancelToken.IsCancellationRequested)
                {
                    // Closed by us. Leave the next connection alone if there already is one
                    return;
                }
                catch (Exception ex)
                {
                    if (_socket == null)
                    {
                        switch ((uint) ex.HResult)
                        {
                            // the user closed the socket.
                            case 0x80072745:

                                BluetoothErrorAsync?.Invoke(this, new BluetoothException(
                                    BluetoothException.ErrorCodes.ReceiveFailed,
                                    "Disconnect triggered by remote device"));
                                break;
                            case 0x800703E3:
                                Log.Debug(
                                    "WindowsRT.BluetoothService: The I/O operation has been aborted because of either a thread exit or an application request");
                                break;
                        }
                    }
                    else
                    {
                        BluetoothErrorAsync?.Invoke(this, new BluetoothException(
                            BluetoothException.ErrorCodes.ReceiveFailed,
                            "Failed to read stream: " + ex.Message));
                    }

                    await DisconnectAsync();
                }
            }
        }
    }
}