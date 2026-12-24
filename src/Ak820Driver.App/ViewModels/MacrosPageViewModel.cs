using System.Collections.ObjectModel;
using System.Diagnostics;
using Ak820Driver.App.Services;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Protocol.Keys;
using Ak820Driver.Protocol.Macros;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ak820Driver.App.ViewModels;

/// <summary>A macro in the list. It stays the same object while its texts change, so the list keeps its selection.</summary>
/// <param name="id">Slot.</param>
public sealed partial class MacroItem(int id) : ObservableObject
{
    /// <summary>Name.</summary>
    [ObservableProperty]
    private string title = string.Empty;

    /// <summary>Steps, keys bound to it, unsaved state.</summary>
    [ObservableProperty]
    private string summary = string.Empty;

    /// <summary>Slot.</summary>
    public int Id { get; } = id;

    /// <summary>What screen readers say for the row.</summary>
    public override string ToString() => $"{Title}, {Summary}";
}

/// <summary>A step in the editor. It stays the same object while its text changes, so the list keeps its selection.</summary>
/// <param name="position">Index in the macro.</param>
public sealed partial class MacroStepItem(int position) : ObservableObject
{
    /// <summary>What it does and how long it waits.</summary>
    [ObservableProperty]
    private string text = string.Empty;

    /// <summary>Index in the macro.</summary>
    public int Position { get; } = position;

    /// <summary>What screen readers say for the row.</summary>
    public override string ToString() => Text;
}

public sealed partial class MacrosPageViewModel : PageViewModel
{
    private const int DefaultDelay = 20;

    private readonly Stopwatch recordingClock = new();
    private MacroRecorder? recorder;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand), nameof(StartRecordingCommand), nameof(EvenDelaysCommand), nameof(RemoveStepCommand), nameof(AddTapCommand), nameof(AddPressCommand), nameof(AddReleaseCommand))]
    private MacroItem? selectedMacro;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveStepCommand), nameof(MoveStepUpCommand), nameof(MoveStepDownCommand))]
    [NotifyPropertyChangedFor(nameof(InsertHint))]
    private MacroStepItem? selectedStep;

    [ObservableProperty]
    private IReadOnlyList<string> changeLines = [];

    [ObservableProperty]
    private string selectedName = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddTapCommand), nameof(AddPressCommand), nameof(AddReleaseCommand))]
    private MacroInputOption? newStepInput;

    [ObservableProperty]
    private string heldWarning = string.Empty;

    [ObservableProperty]
    private decimal evenDelay = DefaultDelay;

    [ObservableProperty]
    private decimal? selectedStepDelay;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool isRecording;

    [ObservableProperty]
    private int recordedStepCount;

    [ObservableProperty]
    private bool isConfirming;

    [ObservableProperty]
    private string deleteWarning = string.Empty;

    public MacrosPageViewModel(MacrosController macros, KeysController keys, KeyboardService keyboard, KeyboardLayout layout)
        : base("Macros", "⏺")
    {
        Macros = macros;
        Keys = keys;
        Keyboard = keyboard;
        Layout = layout;
        InputOptions = MacroInputOption.Create(layout);
        macros.Changed += Refresh;
        macros.PropertyChanged += (_, eventArgs) =>
        {
            if (eventArgs.PropertyName is nameof(MacrosController.Draft) or nameof(MacrosController.IsBusy))
            {
                Refresh();
            }
        };
        keys.DraftChanged += Refresh;
        Refresh();
    }

    /// <summary>
    /// Updated in place: replacing the list drops the selection for a moment, which hides the editor and takes
    /// the keyboard focus from the box being typed in.
    /// </summary>
    public ObservableCollection<MacroItem> MacroItems { get; } = [];

    /// <summary>The steps of the selected macro, updated in place like <see cref="MacroItems"/>.</summary>
    public ObservableCollection<MacroStepItem> Steps { get; } = [];

    public MacrosController Macros { get; }

    public KeysController Keys { get; }

    public KeyboardService Keyboard { get; }

    public KeyboardLayout Layout { get; }

    /// <summary>Everything a step can press.</summary>
    public IReadOnlyList<MacroInputOption> InputOptions { get; }

    public string InsertHint => SelectedStep is null
        ? $"Goes to the end with a wait of {DefaultDelay} ms. Select a step to add after it."
        : $"Goes after the selected step with a wait of {DefaultDelay} ms.";

    public bool IsReady => Macros.Draft is not null;

    public bool HasSelection => SelectedMacro is not null;

    public bool HasChanges => Macros.Draft?.HasChanges == true;

    public bool IsIdle => !IsRecording;

    public bool HasHeldWarning => HeldWarning.Length > 0;

    public bool HasDeleteWarning => DeleteWarning.Length > 0;

    public string SpaceText => Macros.Draft is { } draft
        ? $"{draft.BytesUsed} of {draft.BytesAvailable} bytes used" + (draft.Fits ? string.Empty : ": too much, remove steps before saving")
        : string.Empty;

    public bool CanSave => Macros.Draft is { HasChanges: true, Fits: true } draft && !IsRecording && !LeavesInputHeld(draft);

    /// <summary>Called by the view for every key that goes down while recording.</summary>
    public void RecordPress(byte hidUsage)
    {
        recorder?.Press(hidUsage, recordingClock.Elapsed);
        RecordedStepCount = recorder?.StepCount ?? 0;
    }

    /// <summary>Called by the view for every key that goes up while recording.</summary>
    public void RecordRelease(byte hidUsage)
    {
        recorder?.Release(hidUsage, recordingClock.Elapsed);
        RecordedStepCount = recorder?.StepCount ?? 0;
    }

    /// <summary>
    /// The name box and the delete warning are reset only when a different macro is chosen.
    /// </summary>
    partial void OnSelectedMacroChanged(MacroItem? oldValue, MacroItem? newValue)
    {
        if (oldValue?.Id != newValue?.Id)
        {
            DeleteWarning = string.Empty;
            OnPropertyChanged(nameof(HasDeleteWarning));
            SelectedName = newValue is null ? string.Empty : Macros.NameOf(newValue.Id);
        }

        RefreshSteps();
    }

    partial void OnSelectedNameChanged(string value)
    {
        if (SelectedMacro is { } macro && value.Trim() != Macros.NameOf(macro.Id))
        {
            Macros.Rename(macro.Id, value);
        }
    }

    partial void OnSelectedStepChanged(MacroStepItem? value) => ShowSelectedStepDelay();

    partial void OnSelectedStepDelayChanged(decimal? value)
    {
        if (value is not { } delay || SelectedStep is not { } step || CurrentSteps() is not { } current || current[step.Position].DelayMilliseconds == (int)delay)
        {
            return;
        }

        var edited = current.ToArray();
        edited[step.Position] = edited[step.Position] with { DelayMilliseconds = (int)Math.Clamp(delay, 0, ushort.MaxValue) };
        SetSteps(edited, keepStep: step.Position);
    }

    [RelayCommand]
    private void New()
    {
        if (Macros.Draft is not { } draft || draft.FreeId() is null)
        {
            return;
        }

        var id = draft.Add();
        Macros.NotifyEdited();
        SelectedMacro = MacroItems.FirstOrDefault(item => item.Id == id);
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Delete()
    {
        if (SelectedMacro is not { } macro || Macros.Draft is not { } draft)
        {
            return;
        }

        var boundTo = BoundKeys(macro.Id);
        if (boundTo.Count > 0 && DeleteWarning.Length == 0)
        {
            DeleteWarning = $"{Macros.NameOf(macro.Id)} runs on {string.Join(", ", boundTo)}. After deleting it that key does nothing until you change it on the Keys page. Press Delete again to delete anyway.";
            OnPropertyChanged(nameof(HasDeleteWarning));
            return;
        }

        draft.Remove(macro.Id);
        SelectedMacro = null;
        Macros.NotifyEdited();
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void StartRecording()
    {
        recorder = new MacroRecorder();
        RecordedStepCount = 0;
        recordingClock.Restart();
        IsRecording = true;
        OnPropertyChanged(nameof(CanSave));
    }

    [RelayCommand]
    private void StopRecording()
    {
        if (recorder is not null && SelectedMacro is not null)
        {
            SetSteps(recorder.Finish(), keepStep: null);
        }

        recorder = null;
        recordingClock.Stop();
        IsRecording = false;
        OnPropertyChanged(nameof(CanSave));
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void EvenDelays()
    {
        if (CurrentSteps() is not { Count: > 0 } current)
        {
            return;
        }

        var delay = (int)Math.Clamp(EvenDelay, 0, ushort.MaxValue);
        SetSteps(current.Select((step, position) => step with { DelayMilliseconds = position == current.Count - 1 ? 0 : delay }).ToArray(), keepStep: null);
    }

    [RelayCommand(CanExecute = nameof(CanRemoveStep))]
    private void RemoveStep()
    {
        if (SelectedStep is not { } step || CurrentSteps() is not { } current)
        {
            return;
        }

        SetSteps(current.Where((_, position) => position != step.Position).ToArray(), keepStep: null);
    }

    [RelayCommand(CanExecute = nameof(CanAddStep))]
    private void AddTap() => AddSteps((input, delay) => [input.Press(delay), input.Release(delay)]);

    [RelayCommand(CanExecute = nameof(CanAddStep))]
    private void AddPress() => AddSteps((input, delay) => [input.Press(delay)]);

    [RelayCommand(CanExecute = nameof(CanAddStep))]
    private void AddRelease() => AddSteps((input, delay) => [input.Release(delay)]);

    private bool CanAddStep() => SelectedMacro is not null && NewStepInput is not null;

    /// <summary>Selects the last added step, so the next one goes after it.</summary>
    private void AddSteps(Func<MacroInput, int, MacroAction[]> createSteps)
    {
        if (NewStepInput is not { } option || CurrentSteps() is not { } current)
        {
            return;
        }

        var added = createSteps(option.Input, DefaultDelay);
        var insertAfter = SelectedStep?.Position ?? current.Count - 1;
        SetSteps(MacroEditing.Insert(current, insertAfter, added), keepStep: insertAfter + added.Length);
    }

    [RelayCommand(CanExecute = nameof(CanMoveStepUp))]
    private void MoveStepUp() => MoveStep(-1);

    [RelayCommand(CanExecute = nameof(CanMoveStepDown))]
    private void MoveStepDown() => MoveStep(1);

    private bool CanMoveStepUp() => SelectedStep is { Position: > 0 };

    private bool CanMoveStepDown() => SelectedStep is { } step && step.Position < Steps.Count - 1;

    private void MoveStep(int offset)
    {
        if (SelectedStep is { } step && CurrentSteps() is { } current)
        {
            SetSteps(MacroEditing.Move(current, step.Position, offset), keepStep: step.Position + offset);
        }
    }

    [RelayCommand]
    private void ReleaseHeld()
    {
        if (CurrentSteps() is { } current)
        {
            SetSteps(MacroEditing.ReleaseHeld(current), keepStep: null);
        }
    }

    private bool CanRemoveStep() => SelectedMacro is not null && SelectedStep is not null;

    [RelayCommand]
    private void AskToSave() => IsConfirming = CanSave;

    [RelayCommand]
    private void CancelSave() => IsConfirming = false;

    [RelayCommand]
    private async Task ConfirmSaveAsync()
    {
        IsConfirming = false;
        await Macros.SaveAsync();
    }

    [RelayCommand]
    private void Discard()
    {
        Macros.Draft?.Discard();
        Macros.NotifyEdited();
    }

    /// <summary>Only edited macros count: one stored by the official driver must not block saving others.</summary>
    private static bool LeavesInputHeld(MacroDraft draft) =>
        draft.ChangedIds.Any(id => draft.Steps(id) is { } steps && MacroEditing.HeldAtEnd(steps).Count > 0);

    private IReadOnlyList<MacroAction>? CurrentSteps() => SelectedMacro is { } macro ? Macros.Draft?.Steps(macro.Id) : null;

    private void SetSteps(IReadOnlyList<MacroAction> newSteps, int? keepStep)
    {
        if (SelectedMacro is not { } macro || Macros.Draft is not { } draft)
        {
            return;
        }

        draft.SetSteps(macro.Id, newSteps);
        Macros.NotifyEdited();
        if (keepStep is { } position && position < Steps.Count)
        {
            SelectedStep = Steps[position];
        }
    }

    /// <summary>Keys that run a macro, as the keyboard holds them now.</summary>
    private List<string> BoundKeys(int macroId)
    {
        var bound = new List<string>();
        if (Keys.Draft is not { } keyDraft)
        {
            return bound;
        }

        foreach (var layer in new[] { KeyLayer.Normal, KeyLayer.Fn })
        {
            foreach (var key in Layout.Keys)
            {
                var action = keyDraft.Stored(layer, key.LedIndex);
                if (action.Page == KeyActionPage.Macro && action.Param1 == macroId)
                {
                    bound.Add(layer == KeyLayer.Fn ? $"Fn+{key.Name}" : key.Name);
                }
            }
        }

        return bound;
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(IsReady));
        OnPropertyChanged(nameof(HasChanges));
        OnPropertyChanged(nameof(SpaceText));
        OnPropertyChanged(nameof(CanSave));
        RefreshMacroItems();

        RefreshSteps();
        ChangeLines = Macros.Draft is { } draft ? draft.ChangedIds.Select(id => DescribeChange(draft, id)).ToArray() : [];
        if (!CanSave)
        {
            IsConfirming = false;
        }
    }

    private void RefreshMacroItems()
    {
        var macros = Macros.Draft?.Macros ?? [];
        foreach (var gone in MacroItems.Where(item => macros.All(macro => macro.Id != item.Id)).ToArray())
        {
            MacroItems.Remove(gone);
        }

        for (var index = 0; index < macros.Count; index++)
        {
            if (index == MacroItems.Count || MacroItems[index].Id != macros[index].Id)
            {
                MacroItems.Insert(index, new MacroItem(macros[index].Id));
            }

            MacroItems[index].Title = Macros.NameOf(macros[index].Id);
            MacroItems[index].Summary = Summarize(macros[index]);
        }

        if (SelectedMacro is { } selected && !MacroItems.Contains(selected))
        {
            SelectedMacro = null;
        }
    }

    private void RefreshSteps()
    {
        var current = CurrentSteps() ?? [];
        while (Steps.Count > current.Count)
        {
            Steps.RemoveAt(Steps.Count - 1);
        }

        for (var position = 0; position < current.Count; position++)
        {
            if (position == Steps.Count)
            {
                Steps.Add(new MacroStepItem(position));
            }

            Steps[position].Text = DescribeStep(current[position]);
        }

        if (SelectedStep is { } selected && !Steps.Contains(selected))
        {
            SelectedStep = null;
        }

        ShowSelectedStepDelay();
        MoveStepDownCommand.NotifyCanExecuteChanged();
        var held = MacroEditing.HeldAtEnd(CurrentSteps() ?? []);
        HeldWarning = held.Count == 0 ? string.Empty
            : $"{string.Join(", ", held.Select(NameOf))} would stay pressed after this macro. Add a release before saving.";
        OnPropertyChanged(nameof(HasHeldWarning));
    }

    private void ShowSelectedStepDelay() =>
        SelectedStepDelay = SelectedStep is { } step && CurrentSteps() is { } current && step.Position < current.Count
            ? current[step.Position].DelayMilliseconds
            : null;

    private string Summarize(Macro macro)
    {
        var bound = BoundKeys(macro.Id);
        var summary = $"{macro.Actions.Count} step(s)" + (bound.Count > 0 ? $" · on {string.Join(", ", bound)}" : string.Empty);
        if (Macros.Draft is { } draft && draft.ChangedIds.Contains(macro.Id))
        {
            summary += " · not saved";
        }

        return summary;
    }

    private string DescribeChange(MacroDraft draft, int id) =>
        draft.Steps(id) is not { } current ? $"{Macros.NameOf(id)}: delete"
        : !draft.IsStored(id) ? $"{Macros.NameOf(id)}: new, {current.Count} step(s)"
        : $"{Macros.NameOf(id)}: {current.Count} step(s)";

    private string DescribeStep(MacroAction step)
    {
        return $"{(step.IsPress ? "↓" : "↑")} {NameOf(new MacroInput(step.Kind, step.Code))}   {step.DelayMilliseconds} ms";
    }

    private string NameOf(MacroInput input) =>
        InputOptions.FirstOrDefault(option => option.Input == input)?.Title ?? $"{input.Kind} 0x{input.Code:X2}";
}
