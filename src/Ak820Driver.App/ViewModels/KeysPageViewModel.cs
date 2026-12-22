using Ak820Driver.App.Controls;
using Ak820Driver.App.Services;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Keys;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ak820Driver.App.ViewModels;

/// <summary>A group of actions in the picker.</summary>
/// <param name="Title">Name on the page.</param>
/// <param name="Choices">The actions.</param>
/// <param name="TakesModifiers">True when Ctrl, Shift, Alt and Win can be added.</param>
/// <param name="IsMacro">True for the macro category, whose choices come from the stored macros.</param>
public sealed record ActionCategory(string Title, IReadOnlyList<KeyActionChoice> Choices, bool TakesModifiers = false, bool IsMacro = false);

/// <summary>A macro repeat mode as the page lists it.</summary>
/// <param name="Repeat">The mode.</param>
/// <param name="Title">Its name on the page.</param>
public sealed record MacroRepeatOption(MacroRepeat Repeat, string Title)
{
    public static IReadOnlyList<MacroRepeatOption> All { get; } =
    [
        new(MacroRepeat.Once, "Once"),
        new(MacroRepeat.Times, "Several times"),
        new(MacroRepeat.Toggle, "Until pressed again"),
    ];
}

public sealed partial class KeysPageViewModel : PageViewModel
{
    private static readonly RgbColor SelectedColor = new(0xFF, 0xF4, 0xE0);
    private static readonly RgbColor PendingColor = new(0xD9, 0x97, 0x6F);
    private static readonly RgbColor CustomizedColor = new(0x6A, 0x8F, 0x9E);
    private static readonly RgbColor PlainColor = RgbColor.Black;

    private const byte LeftCtrl = 0x01;
    private const byte LeftShift = 0x02;
    private const byte LeftAlt = 0x04;
    private const byte LeftWin = 0x08;
    private const int SpaceUsage = 0x2C;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LayerTitle))]
    private bool isFnLayer;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedKey))]
    [NotifyCanExecuteChangedFor(nameof(AssignCommand), nameof(ResetKeyCommand))]
    private LayoutKey? selectedKey;

    [ObservableProperty]
    private IReadOnlyList<RgbColor>? previewFrame;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Choices), nameof(TakesModifiers), nameof(IsMacroCategory))]
    private ActionCategory selectedCategory;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TakesCount))]
    private MacroRepeatOption selectedRepeat = MacroRepeatOption.All[0];

    [ObservableProperty]
    private decimal macroCount = 3;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AssignCommand))]
    private KeyActionChoice? selectedChoice;

    [ObservableProperty]
    private bool withCtrl;

    [ObservableProperty]
    private bool withShift;

    [ObservableProperty]
    private bool withAlt;

    [ObservableProperty]
    private bool withWin;

    [ObservableProperty]
    private bool isConfirming;

    [ObservableProperty]
    private string selectedKeyText = "Click a key on the board.";

    [ObservableProperty]
    private IReadOnlyList<string> changeLines = [];

    public KeysPageViewModel(KeysController keys, MacrosController macros, KeyboardService keyboard, KeyboardLayout layout)
        : base("Keys", "⇧")
    {
        Keys = keys;
        Macros = macros;
        Keyboard = keyboard;
        Layout = layout;
        Categories =
        [
            new ActionCategory("Key", BuildKeyChoices(layout), TakesModifiers: true),
            new ActionCategory("Media", KeyActionCatalog.Media),
            new ActionCategory("Mouse", KeyActionCatalog.Mouse),
            new ActionCategory("Keyboard function", KeyActionCatalog.Functions),
            new ActionCategory("Macro", [], IsMacro: true),
        ];
        macros.Changed += () =>
        {
            OnPropertyChanged(nameof(Choices));
            Refresh();
        };
        selectedCategory = Categories[0];
        keys.DraftChanged += Refresh;
        keys.PropertyChanged += (_, eventArgs) =>
        {
            if (eventArgs.PropertyName is nameof(KeysController.Draft) or nameof(KeysController.IsBusy))
            {
                Refresh();
            }
        };
        Refresh();
    }

    public KeysController Keys { get; }

    public MacrosController Macros { get; }

    public IReadOnlyList<MacroRepeatOption> RepeatOptions => MacroRepeatOption.All;

    public bool IsMacroCategory => SelectedCategory.IsMacro;

    public bool TakesCount => SelectedRepeat.Repeat == MacroRepeat.Times;

    public KeyboardService Keyboard { get; }

    public KeyboardLayout Layout { get; }

    public IReadOnlyList<ActionCategory> Categories { get; }

    /// <summary>The actions of the chosen category; for macros, the ones stored on the keyboard (save new macros first).</summary>
    public IReadOnlyList<KeyActionChoice> Choices => SelectedCategory.IsMacro
        ? Macros.Draft?.StoredMacros.Select(macro => new KeyActionChoice(Macros.NameOf(macro.Id), KeyActionCatalog.Macro(macro.Id, MacroRepeat.Once))).ToArray() ?? []
        : SelectedCategory.Choices;

    public bool TakesModifiers => SelectedCategory.TakesModifiers;

    public bool HasSelectedKey => SelectedKey is not null;

    public bool IsReady => Keys.Draft is not null;

    public bool HasChanges => Keys.Draft?.HasChanges == true;

    public string LayerTitle => IsFnLayer ? "With Fn held" : "Pressed alone";

    /// <summary>
    /// The last resort, as long as the keyboard still has it: the factory Fn layer puts factory reset on
    /// Fn+Space. Once the user moves it elsewhere the app never brings it back, so the text says so.
    /// </summary>
    public string FactoryResetHint => HasFactoryResetOnFnSpace()
        ? "Last resort: if the keys end up in a state you cannot fix here, Fn+Space resets the keyboard to factory settings " +
          "(on some boards it has to be held for a few seconds). It wipes everything stored on the keyboard: keys, the Fn layer, " +
          "lighting and the rest. Try \"Undo this session's changes\" or a backup from %APPDATA%\\AK820ProDriver\\backups first."
        : "Fn+Space no longer resets the keyboard: it was changed. To go back, use \"Undo this session's changes\", " +
          "\"Factory Fn layer\" or a backup from %APPDATA%\\AK820ProDriver\\backups.";

    private KeyLayer Layer => IsFnLayer ? KeyLayer.Fn : KeyLayer.Normal;

    private bool HasFactoryResetOnFnSpace()
    {
        var space = Layout.Keys.FirstOrDefault(key => key.HidUsage == SpaceUsage);
        if (Keys.Draft is not { } draft || space is null)
        {
            return true;
        }

        var action = draft.Stored(KeyLayer.Fn, space.LedIndex);
        return action.Page == KeyActionPage.Function && action.FunctionNumber == KeyActionNames.FactoryResetFunction;
    }

    partial void OnIsFnLayerChanged(bool value) => Refresh();

    partial void OnSelectedKeyChanged(LayoutKey? value) => Refresh();

    partial void OnSelectedCategoryChanged(ActionCategory value) => SelectedChoice = null;

    [RelayCommand]
    private void SelectKey(KeyPaintRequest request)
    {
        if (request.StartsStroke)
        {
            SelectedKey = Layout.Keys[request.Position];
        }
    }

    [RelayCommand(CanExecute = nameof(CanAssign))]
    private void Assign()
    {
        if (Keys.Draft is not { } draft || SelectedKey is not { } key || SelectedChoice is not { } choice)
        {
            return;
        }

        draft.Set(Layer, key.LedIndex, WithOptions(choice.Action));
        Keys.NotifyDraftEdited();
    }

    private bool CanAssign() => SelectedKey is not null && SelectedChoice is not null;

    [RelayCommand(CanExecute = nameof(CanResetKey))]
    private void ResetKey()
    {
        if (Keys.Draft is not { } draft || SelectedKey is not { } key)
        {
            return;
        }

        draft.ResetSlot(Layer, key.LedIndex);
        Keys.NotifyDraftEdited();
    }

    private bool CanResetKey() => SelectedKey is not null;

    [RelayCommand]
    private void AskToSave() => IsConfirming = HasChanges;

    [RelayCommand]
    private void CancelSave() => IsConfirming = false;

    [RelayCommand]
    private async Task ConfirmSaveAsync()
    {
        IsConfirming = false;
        await Keys.SaveAsync();
    }

    [RelayCommand]
    private void Discard()
    {
        Keys.Draft?.Discard();
        Keys.NotifyDraftEdited();
    }

    [RelayCommand]
    private void UseFactoryFnLayer()
    {
        Keys.Draft?.ResetFnLayerToFactory();
        IsFnLayer = true;
        Keys.NotifyDraftEdited();
    }

    [RelayCommand]
    private void UndoSession() => Keys.LoadSessionBackupIntoDraft();

    private static IReadOnlyList<KeyActionChoice> BuildKeyChoices(KeyboardLayout layout)
    {
        var fromLayout = layout.Keys
            .Where(key => key.HidUsage is > 0 and <= byte.MaxValue)
            .Select(key => new KeyActionChoice(KeyTitle(key), KeyAction.Keyboard(key.HidUsage)));
        var extras = Enumerable.Range(1, byte.MaxValue)
            .Where(usage => layout.Keys.All(key => key.HidUsage != usage) && HidUsageNames.Find(usage) is not null)
            .Select(usage => new KeyActionChoice(HidUsageNames.Find(usage)!, KeyAction.Keyboard(usage)));
        return fromLayout.Concat(extras).DistinctBy(choice => choice.Action).ToArray();
    }

    private static string KeyTitle(LayoutKey key) => string.IsNullOrWhiteSpace(key.Label) ? key.Name : key.Label;

    private KeyAction WithOptions(KeyAction action)
    {
        if (IsMacroCategory)
        {
            return KeyActionCatalog.Macro(action.Param1, SelectedRepeat.Repeat, (int)MacroCount);
        }

        if (!TakesModifiers)
        {
            return action;
        }

        var modifiers = (byte)((WithCtrl ? LeftCtrl : 0) | (WithShift ? LeftShift : 0) | (WithAlt ? LeftAlt : 0) | (WithWin ? LeftWin : 0));
        return action with { Param1 = modifiers };
    }

    private string Describe(KeyAction action) =>
        KeyActionNames.Describe(action, usage => Layout.Keys.FirstOrDefault(key => key.HidUsage == usage) is { } key ? KeyTitle(key) : HidUsageNames.Find(usage), Macros.NameOf);

    private void Refresh()
    {
        OnPropertyChanged(nameof(IsReady));
        OnPropertyChanged(nameof(HasChanges));
        OnPropertyChanged(nameof(FactoryResetHint));
        PreviewFrame = BuildFrame();
        SelectedKeyText = DescribeSelectedKey();
        ChangeLines = Keys.Draft?.Changes.Select(DescribeChange).ToArray() ?? [];
        if (!HasChanges)
        {
            IsConfirming = false;
        }
    }

    private RgbColor[] BuildFrame()
    {
        var frame = new RgbColor[Layout.Keys.Count];
        if (Keys.Draft is not { } draft)
        {
            return frame;
        }

        for (var position = 0; position < Layout.Keys.Count; position++)
        {
            var key = Layout.Keys[position];
            frame[position] = key == SelectedKey ? SelectedColor
                : draft.Current(Layer, key.LedIndex) != draft.Stored(Layer, key.LedIndex) ? PendingColor
                : IsCustomized(draft, key) ? CustomizedColor
                : PlainColor;
        }

        return frame;
    }

    /// <summary>A key counts as changed when it does not do its factory job: itself alone, its factory Fn action with Fn.</summary>
    private bool IsCustomized(KeyMapDraft draft, LayoutKey key)
    {
        var current = draft.Current(Layer, key.LedIndex);
        return Layer == KeyLayer.Fn
            ? current != draft.FactoryFn(key.LedIndex)
            : current != default && current != KeyAction.Keyboard(key.HidUsage);
    }

    private string DescribeSelectedKey()
    {
        if (SelectedKey is not { } key || Keys.Draft is not { } draft)
        {
            return "Click a key on the board.";
        }

        var current = draft.Current(Layer, key.LedIndex);
        var stored = draft.Stored(Layer, key.LedIndex);
        var prefix = IsFnLayer ? $"Fn+{KeyTitle(key)}" : KeyTitle(key);
        var text = $"{prefix}: {Describe(current)}";
        if (current != stored)
        {
            text += $" (on the keyboard now: {Describe(stored)})";
        }

        if (IsFnLayer && current != draft.FactoryFn(key.LedIndex))
        {
            text += $" · factory: {Describe(draft.FactoryFn(key.LedIndex))}";
        }

        return text;
    }

    private string DescribeChange(KeyChange change)
    {
        var key = Layout.Keys.FirstOrDefault(candidate => candidate.LedIndex == change.Slot);
        var name = key is null ? $"slot {change.Slot}" : KeyTitle(key);
        var prefix = change.Layer == KeyLayer.Fn ? $"Fn+{name}" : name;
        return $"{prefix}: {Describe(change.Before)} → {Describe(change.After)}";
    }
}
