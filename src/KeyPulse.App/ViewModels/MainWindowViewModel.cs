using CommunityToolkit.Mvvm.ComponentModel;

namespace KeyPulse.App.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty]
    private PageViewModel selectedPage;

    public MainWindowViewModel()
    {
        Pages = [new MusicPageViewModel(), new LightingPageViewModel(), new DevicePageViewModel()];
        selectedPage = Pages[0];
    }

    public IReadOnlyList<PageViewModel> Pages { get; }
}
