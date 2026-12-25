using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;
using FluentAvalonia.UI.Controls;
using FluentAvalonia.UI.Controls.Primitives;
using GalaxyBudsClient.Generated.I18N;
using GalaxyBudsClient.Interface.ViewModels.Dialogs;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Platform;
using Symbol = FluentIcons.Common.Symbol;
using SymbolIconSource = FluentIcons.Avalonia.Fluent.SymbolIconSource;

namespace GalaxyBudsClient.Interface.Dialogs;

public class SelfDiagnosisDialog : FATaskDialog
{
    private readonly SelfDiagnosisDialogViewModel _viewModel;
    /// <summary>
    /// Skips the current item, or repeats the failed ones at the end. Doesn't close the dialog.
    /// </summary>
    private readonly FATaskDialogButton _actionButton = new(Strings.SelfdiagSkip, nameof(_actionButton));
    private readonly FATaskDialogButton _closeButton = new(Strings.Cancel, FATaskDialogStandardResult.Close);

    private ItemsControl? _buttonsHost;

    public SelfDiagnosisDialog() : this(new SelfDiagnosisDialogViewModel(
        BluetoothImpl.Instance.DeviceSpec,
        DeviceMessageCache.Instance.BasicStatusUpdate,
        BluetoothImpl.Instance.SendAsync,
        () => BluetoothImpl.Instance.IsConnected))
    {
    }

    internal SelfDiagnosisDialog(SelfDiagnosisDialogViewModel viewModel)
    {
        _viewModel = viewModel;

        Buttons = [_actionButton, _closeButton];
        IconSource = new SymbolIconSource { Symbol = Symbol.Beaker };
        Content = new SelfDiagnosisView { DataContext = viewModel };
        XamlRoot = TopLevel.GetTopLevel(MainView.Instance);
        UpdateState();
    }

    protected override Type StyleKeyOverride => typeof(FATaskDialog);

    public async Task ExecuteAsync()
    {
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        SppMessageReceiver.Instance.AnyMessageDecoded += OnMessageDecoded;
        BluetoothImpl.Instance.PropertyChanged += OnBluetoothPropertyChanged;
        try
        {
            var dialog = ShowAsync(true);
            await Task.WhenAll(dialog, _viewModel.RunAllAsync());
        }
        finally
        {
            BluetoothImpl.Instance.PropertyChanged -= OnBluetoothPropertyChanged;
            SppMessageReceiver.Instance.AnyMessageDecoded -= OnMessageDecoded;
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _buttonsHost = e.NameScope.Find<ItemsControl>("ButtonsHost");
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        UpdateState();
    }

    protected override void OnClosing(FATaskDialogClosingEventArgs args)
    {
        if (Equals(args.Result, _actionButton.DialogResult))
        {
            args.Cancel = true;
            if (_viewModel.IsRunning)
                _viewModel.Skip();
            else
                _ = _viewModel.RetryFailedAsync();
            return;
        }

        _viewModel.Close();
        base.OnClosing(args);
    }

    private void UpdateState()
    {
        var isRunning = _viewModel.IsRunning;
        Header = _viewModel.Header;
        _closeButton.Text = isRunning ? Strings.Cancel : Strings.WindowClose;
        _actionButton.Text = isRunning ? Strings.SelfdiagSkip : Strings.SelfdiagRetryFailed;

        // FATaskDialogButton has no property to hide it
        if (_buttonsHost?.ItemsSource?.OfType<FATaskDialogButtonHost>()
                .FirstOrDefault(x => x.DataContext == _actionButton) is not { } button)
            return;
        button.IsVisible = isRunning ? _viewModel.CanSkip : _viewModel.CanRetryFailed;
        button.Classes.Set("accent", !isRunning);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e) => UpdateState();

    private void OnMessageDecoded(object? sender, BaseMessageDecoder decoder) => _viewModel.OnMessageDecoded(decoder);

    private void OnBluetoothPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(BluetoothImpl.IsConnected) && !BluetoothImpl.Instance.IsConnected)
            Dispatcher.UIThread.Post(_viewModel.OnDisconnected);
    }
}
