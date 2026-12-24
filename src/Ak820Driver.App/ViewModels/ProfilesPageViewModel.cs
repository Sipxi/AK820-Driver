using System.Collections.ObjectModel;
using System.ComponentModel;
using Ak820Driver.App.Services.Profiles;
using Ak820Driver.Core.Profiles;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ak820Driver.App.ViewModels;

public sealed partial class ProfilesPageViewModel : PageViewModel
{
    private readonly IReadOnlyList<ProfileLightingOption> options;

    [ObservableProperty]
    private IReadOnlyList<string> availablePrograms = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    private string? selectedProgram;

    public ProfilesPageViewModel(ProfilesController profiles, IReadOnlyList<ProfileLightingOption> options)
        : base("Profiles", "❖")
    {
        Profiles = profiles;
        this.options = options;
        foreach (var rule in profiles.Rules)
        {
            AddRow(rule);
        }

        profiles.PropertyChanged += OnProfilesChanged;
    }

    public ProfilesController Profiles { get; }

    public ObservableCollection<ProfileRowViewModel> Rows { get; } = [];

    public bool HasNoRows => Rows.Count == 0;

    public string ActiveText => Profiles switch
    {
        { IsEnabled: false } => "Profiles are off.",
        { ActiveRule: { } rule } => $"Showing the profile for {rule.Program}.",
        _ => "Showing your usual lighting.",
    };

    public override void OnShown() => RefreshProgramsCommand.Execute(null);

    [RelayCommand]
    private async Task RefreshProgramsAsync()
    {
        var running = await Task.Run(ProgramWatcher.ReadRunningPrograms);
        var selected = SelectedProgram;
        AvailablePrograms = [.. running.Where(program => !Rows.Any(row => row.ToRule().Matches(program)))];
        SelectedProgram = AvailablePrograms.Contains(selected) ? selected : null;
    }

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add()
    {
        if (SelectedProgram is not { } program)
        {
            return;
        }

        AddRow(new AppProfileRule(program, new ProfileLighting(LightingSource.Keyboard)));
        AvailablePrograms = [.. AvailablePrograms.Where(available => available != program)];
        SelectedProgram = null;
        ApplyRows();
    }

    private bool CanAdd() => SelectedProgram is not null;

    private void AddRow(AppProfileRule rule)
    {
        var row = new ProfileRowViewModel(rule, options, RemoveRow);
        row.PropertyChanged += OnRowChanged;
        Rows.Add(row);
    }

    private void RemoveRow(ProfileRowViewModel row)
    {
        // Unsubscribed first: the pickers clear their selection when the row leaves the page.
        row.PropertyChanged -= OnRowChanged;
        Rows.Remove(row);
        ApplyRows();
        RefreshProgramsCommand.Execute(null);
    }

    private void ApplyRows()
    {
        Profiles.Rules = [.. Rows.Select(row => row.ToRule())];
        OnPropertyChanged(nameof(HasNoRows));
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (sender is ProfileRowViewModel { SelectedOption: not null, SelectedPalette: not null }
            && eventArgs.PropertyName is (nameof(ProfileRowViewModel.SelectedOption) or nameof(ProfileRowViewModel.SelectedPalette)))
        {
            ApplyRows();
        }
    }

    private void OnProfilesChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(ProfilesController.ActiveRule))
        {
            foreach (var row in Rows)
            {
                row.IsActive = Profiles.ActiveRule?.Matches(row.Program) == true;
            }
        }

        OnPropertyChanged(nameof(ActiveText));
    }
}
