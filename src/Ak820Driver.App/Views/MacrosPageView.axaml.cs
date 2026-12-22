using System.ComponentModel;
using Ak820Driver.App.Input;
using Ak820Driver.App.ViewModels;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;

namespace Ak820Driver.App.Views;

public sealed partial class MacrosPageView : UserControl
{
    private MacrosPageViewModel? viewModel;

    public MacrosPageView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as MacrosPageViewModel);
        AddHandler(KeyDownEvent, OnKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, OnKeyUp, Avalonia.Interactivity.RoutingStrategies.Tunnel);
    }

    private void Attach(MacrosPageViewModel? newViewModel)
    {
        if (viewModel is not null)
        {
            viewModel.PropertyChanged -= OnViewModelChanged;
        }

        viewModel = newViewModel;
        if (viewModel is not null)
        {
            viewModel.PropertyChanged += OnViewModelChanged;
        }
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName == nameof(MacrosPageViewModel.IsRecording) && viewModel?.IsRecording == true)
        {
            Dispatcher.UIThread.Post(() => this.FindControl<Border>("RecordingBox")?.Focus());
        }
    }

    /// <summary>While recording, every key goes to the macro and nowhere else, so Tab or the arrows do not move around the page.</summary>
    private void OnKeyDown(object? sender, KeyEventArgs eventArgs)
    {
        if (viewModel is { IsRecording: true } && PhysicalKeyHidMap.TryGetHidUsage(eventArgs.PhysicalKey, out var usage))
        {
            viewModel.RecordPress(usage);
            eventArgs.Handled = true;
        }
    }

    private void OnKeyUp(object? sender, KeyEventArgs eventArgs)
    {
        if (viewModel is { IsRecording: true } && PhysicalKeyHidMap.TryGetHidUsage(eventArgs.PhysicalKey, out var usage))
        {
            viewModel.RecordRelease(usage);
            eventArgs.Handled = true;
        }
    }
}
