using Ak820Driver.App.ViewModels;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace Ak820Driver.App.Views;

public sealed partial class ScreenPageView : UserControl
{
    private static readonly FilePickerFileType Pictures = new("Pictures")
    {
        Patterns = ["*.png", "*.jpg", "*.jpeg", "*.bmp", "*.gif", "*.webp"],
    };

    public ScreenPageView() => InitializeComponent();

    private async void OnChooseFileClicked(object? sender, RoutedEventArgs eventArgs)
    {
        if (DataContext is not ScreenPageViewModel viewModel || TopLevel.GetTopLevel(this) is not { } topLevel)
        {
            return;
        }

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose a picture for the keyboard screen",
            AllowMultiple = false,
            FileTypeFilter = [Pictures],
        });
        if (files is [var file] && file.TryGetLocalPath() is { } path)
        {
            await viewModel.LoadFileAsync(path);
        }
    }
}
