using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using GalaxyBudsClient.Interface.Controls;
using GalaxyBudsClient.Interface.ViewModels.Dialogs;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Interface.Dialogs;

public partial class SelfDiagnosisView : UserControl
{
    // Space around the content of a FATaskDialog
    private const double DialogPadding = 56;

    private SelfDiagnosisDialogViewModel? _viewModel;

    public SelfDiagnosisView()
    {
        Resources["LeftEarbud"] = EarbudIcon.GetImage(Devices.L);
        Resources["RightEarbud"] = EarbudIcon.GetImage(Devices.R);
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // Keep the same width for all items, but fit on phones
        if (TopLevel.GetTopLevel(this) is { ClientSize.Width: > DialogPadding } topLevel)
            Width = Math.Min(Width, topLevel.ClientSize.Width - DialogPadding);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_viewModel != null)
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel = DataContext as SelfDiagnosisDialogViewModel;
        if (_viewModel != null)
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SelfDiagnosisDialogViewModel.CurrentItem) || _viewModel == null)
            return;

        // Show the results from the top. Wait until the panel below the item has been added or removed.
        var item = _viewModel.CurrentItem ?? _viewModel.Items[0];
        Dispatcher.UIThread.Post(() => ItemList.ContainerFromItem(item)?.BringIntoView(), DispatcherPriority.Background);
    }

    private void OnRetryClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SelfDiagnosisItemViewModel item })
            _ = _viewModel?.RetryAsync(item);
    }
}
