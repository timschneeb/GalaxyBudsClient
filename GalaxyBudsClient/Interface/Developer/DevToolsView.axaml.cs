using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using AvaloniaHex.Document;
using GalaxyBudsClient.Interface.Dialogs;
using GalaxyBudsClient.Interface.ViewModels.Developer;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Model;
using GalaxyBudsClient.Model.Config;
using GalaxyBudsClient.Platform;
using GalaxyBudsClient.Utils;
using GalaxyBudsClient.Utils.Extensions;

namespace GalaxyBudsClient.Interface.Developer;

public partial class DevToolsView : UserControl
{
    private readonly List<FilePickerFileType> _filters =
    [
        new FilePickerFileType("Hex dump") { Patterns = new List<string> { "*.bin", "*.hex" } },
        new FilePickerFileType("All files") { Patterns = new List<string> { "*" } }
    ];
    
    private DevToolsViewModel ViewModel => (DevToolsViewModel)DataContext!;
        
    public DevToolsView()
    {
        InitializeComponent();

        var monoFonts = new FontFamily(null, $"{Program.AvaresUrl}/Resources/Fonts/RobotoMono-Regular.ttf#Roboto Mono,Consolas,Hack,Monospace,monospace");
        HexEditor.FontFamily = monoFonts;
        
        DataContext = new DevToolsViewModel();
        RefreshMessageIdSuggestions();
        // Default the message-type selector to Request so it doesn't require a pick every time
        SendMsgType.SelectedItem = MsgTypes.Request;

        ViewModel.PropertyChanged += OnPropertyChanged;
        BluetoothImpl.Instance.Device.DeviceChanged += OnDeviceChanged;
        BluetoothImpl.Instance.NewDataReceived += OnNewDataReceived;
    }

    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(DevToolsViewModel.UseAlternativeProtocol):
                SelectProtocol();
                RefreshMessageIdSuggestions();
                break;
        }
    }

    private void OnDeviceChanged(object? sender, Device? device) =>
        Dispatcher.UIThread.Post(RefreshMessageIdSuggestions);

    private void RefreshMessageIdSuggestions()
    {
        SendMsgId.IsDropDownOpen = false;
        SendMsgId.ItemsSource = DeveloperMessageIds.GetSuggestions(BluetoothImpl.Instance.CurrentModel,
            ViewModel.UseAlternativeProtocol);
    }

    private void SelectProtocol()
    {
        if(ViewModel.UseAlternativeProtocol)
        {
            BluetoothImpl.Instance.NewDataReceivedAlternative += OnNewDataReceivedAlternative;
            BluetoothImpl.Instance.NewDataReceived -= OnNewDataReceived;
        }
        else
        {
            BluetoothImpl.Instance.NewDataReceivedAlternative -= OnNewDataReceivedAlternative;
            BluetoothImpl.Instance.NewDataReceived += OnNewDataReceived;
        }
        
        HexEditor.Document?.RemoveBytes(0, HexEditor.Document.Length);
        ViewModel.SelectedMessage = null;
        ViewModel.HasProperties = false;
        ViewModel.MsgTableDataSource.Clear();
        ViewModel.MsgTableDataView.Refresh();
    }

    private void OnNewDataReceived(object? sender, byte[] raw) => AddReceivedData(raw, alternative: false);

    private void OnNewDataReceivedAlternative(object? sender, byte[] raw) => AddReceivedData(raw, alternative: true);

    private void AddReceivedData(byte[] raw, bool alternative)
    {
        var model = BluetoothImpl.Instance.CurrentModel;
        Dispatcher.UIThread.Post(() =>
        {
            if (ViewModel.UseAlternativeProtocol != alternative)
                return;

            try
            {
                HexEditor.Document ??= new InMemoryBinaryDocument();
                HexEditor.Document.InsertBytes(HexEditor.Document.Length, new ReadOnlySpan<byte>(raw));
                
                if(ViewModel.IsAutoscrollEnabled)
                    HexEditor.Caret.Location = new BitLocation(HexEditor.Document.Length - 1);
                HexEditor.HexView.InvalidateVisualLines();

                var msg = SppMessage.Decode(raw, model, alternative);
                var holder = CreateMessageRow(msg, alternative);
                
                ViewModel.MsgTableDataSource.Add(holder);
                ViewModel.MsgTableDataView.Refresh();
                
                if(ViewModel.IsAutoscrollEnabled)
                    MsgTable.ScrollIntoView(holder, null);
            }
            catch(InvalidPacketException){}
        });
    }

    private static MessageViewHolder CreateMessageRow(SppMessage message, bool alternative) =>
        alternative ? new MessageViewHolder(new SppAlternativeMessage(message)) : new MessageViewHolder(message);

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        // Remove every handler added in the ctor / SelectProtocol — otherwise, if the view is
        // unloaded while the alternative protocol is active, NewDataReceivedAlternative (and the
        // VM PropertyChanged) keep this dead view alive on the BluetoothImpl singleton.
        BluetoothImpl.Instance.NewDataReceived -= OnNewDataReceived;
        BluetoothImpl.Instance.NewDataReceivedAlternative -= OnNewDataReceivedAlternative;
        BluetoothImpl.Instance.Device.DeviceChanged -= OnDeviceChanged;
        ViewModel.PropertyChanged -= OnPropertyChanged;

        HexEditor.Document = null;
        ViewModel.MsgTableDataSource.Clear();
        ViewModel.MsgTableDataView.Refresh();

        base.OnUnloaded(e);
    }

    private void CopyPayload_OnClick(object? sender, RoutedEventArgs e)
    {
        var item = (MessageViewHolder?)MsgTable.SelectedItem;
        if (item != null)
        {
            TopLevel.GetTopLevel(this)?.Clipboard?.SetTextAsync(item.Payload);
        }
    }
       
    private void OpenMsgIdList_Click(object? sender, RoutedEventArgs e)
    {
        SendMsgId.Text ??= string.Empty;
        SendMsgId.PopulateComplete();
        SendMsgId.IsDropDownOpen = true;
    }

    private void SendMsg_Click(object? sender, RoutedEventArgs e)
    {
        var alternative = ViewModel.UseAlternativeProtocol;
        var msgId = DeveloperMessageIds.Parse(SendMsgId.Text, BluetoothImpl.Instance.CurrentModel, alternative);

        if (msgId == null || SendMsgType.SelectedItem == null)
        {
            _ = new MessageBox
            {
                Title = "Error", 
                Description = msgId == null ? "Enter a valid message ID or select a suggestion." : "Select a message type."
            }.ShowAsync(this);
            return;
        }

        byte[] payload;
        try
        {
            payload = SendMsgPayload.Text.HexStringToByteArray();
        }
        catch (Exception)
        {
            _ = new MessageBox
            {
                Title = "Invalid payload format",
                Description = "Correct format: 00 01 FF E5 [...]"
            }.ShowAsync(this);
            return;
        }

        if (alternative)
        {
            var msg = new SppAlternativeMessage(msgId.Value,
                payload,
                (MsgTypes?)SendMsgType.SelectedItem ?? MsgTypes.Request);
            _ = BluetoothImpl.Instance.SendAltAsync(msg);
        }
        else
        {
            var msg = new SppMessage
            {
                Id = msgId.Value,
                Payload = payload,
                Type = (MsgTypes?)SendMsgType.SelectedItem ?? MsgTypes.Request
            };
            _ = BluetoothImpl.Instance.SendAsync(msg);
        }
    }
        
    private void Clear_OnClick(object? sender, RoutedEventArgs e)
    {
        HexEditor.Document?.RemoveBytes(0, HexEditor.Document.Length);
        ViewModel.MsgTableDataSource.Clear();
        ViewModel.MsgTableDataView.Refresh();
    }

    private async void LoadDump_OnClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null)
            return;
        
        var file = await topLevel.OpenFilePickerAsync(_filters);
        if (file == null)
            return;

        var result = await new DumpImportDialog().OpenDialogAsync(topLevel);
        if(result == null)
            return;

        var content = await file.TryReadAllBytes();
        if (content == null)
            return;
        
        try
        {
            HexEditor.Document ??= new InMemoryBinaryDocument();
            HexEditor.Document.RemoveBytes(0, HexEditor.Document.Length);
            HexEditor.Document.InsertBytes(HexEditor.Document.Length, new ReadOnlySpan<byte>(content));
        }
        catch (Exception ex)
        {
            _ = new MessageBox
            {
                Title = "Error while reading file",
                Description = ex.Message
            }.ShowAsync(this);
            return;
        }

        if (result.Replay)
        {
            _ = Task.Run(() => { BluetoothImpl.Instance.ProcessDataBlock(content.ToList(), result.Model); });
        }
        else
        {
            try
            {
                var alternative = ViewModel.UseAlternativeProtocol;
                foreach (var m in SppMessage.DecodeRawChunk([..content], result.Model, alternative))
                    ViewModel.MsgTableDataSource.Add(CreateMessageRow(m, alternative));
                ViewModel.MsgTableDataView.Refresh();
            }
            catch (InvalidPacketException ex)
            {
                _ = new MessageBox
                {
                    Title = "Error while decoding message",
                    Description = $"Error code: {ex.ErrorCode}\n\n{ex.Message}"
                }.ShowAsync(this);
            }
        }
    }

    private async void SaveDump_OnClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null)
            return;
        
        var path = await topLevel.SaveFilePickerAsync(_filters, "*.bin", "dump.bin");
        if (path == null)
            return;
            
        try
        {
            await using var fs = await path.OpenWriteAsync();
            HexEditor.Document?.WriteAllToStream(fs);
        }
        catch (Exception ex)
        {
            await new MessageBox
            {
                Title = "Error while saving file", 
                Description = ex.Message
            }.ShowAsync(this);             
        }
    }

    // Workaround for (Fluent)Avalonia issue: MenuItem.IsChecked does not work as two way binding
    private void OnAutoScrollClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item)
        {
            ViewModel.IsAutoscrollEnabled = item.IsChecked;
        }
    }

    private void OnUseAlternativeProtocolClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item)
        {
            ViewModel.UseAlternativeProtocol = item.IsChecked;
        }
    }

    private void OnOpenOnStartupClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item)
        {
            Settings.Data.OpenDevToolsOnStartup = item.IsChecked;
        }
    }
}
