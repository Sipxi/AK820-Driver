using Ak820Driver.Core.Profiles;
using Ak820Driver.Effects.Music;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ak820Driver.App.ViewModels;

/// <summary>One program on the Profiles page.</summary>
public sealed partial class ProfileRowViewModel : ViewModelBase
{
    private readonly Action<ProfileRowViewModel> remove;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPalette))]
    private ProfileLightingOption? selectedOption;

    [ObservableProperty]
    private MusicPalette? selectedPalette;

    [ObservableProperty]
    private bool isActive;

    public ProfileRowViewModel(AppProfileRule rule, IReadOnlyList<ProfileLightingOption> options, Action<ProfileRowViewModel> remove)
    {
        this.remove = remove;
        Program = rule.Program;
        Options = options;
        selectedOption = options.FirstOrDefault(option => option.Source == rule.Lighting.Source && option.Mode == rule.Lighting.Mode)
            ?? ProfileLightingOption.KeyboardLighting;
        selectedPalette = MusicPalette.Find(rule.Lighting.Palette);
    }

    public string Program { get; }

    public IReadOnlyList<ProfileLightingOption> Options { get; }

    public IReadOnlyList<MusicPalette> Palettes => MusicPalette.All;

    public bool HasPalette => SelectedOption?.HasPalette == true;

    public AppProfileRule ToRule()
    {
        var option = SelectedOption ?? ProfileLightingOption.KeyboardLighting;
        var palette = option.HasPalette ? SelectedPalette?.Name ?? string.Empty : string.Empty;
        return new AppProfileRule(Program, new ProfileLighting(option.Source, option.Mode, palette));
    }

    [RelayCommand]
    private void Remove() => remove(this);
}
