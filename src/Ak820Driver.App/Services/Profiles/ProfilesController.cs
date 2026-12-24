using Ak820Driver.App.Services.Live;
using Ak820Driver.Core.Profiles;
using Ak820Driver.Core.Settings;
using Ak820Driver.Effects.Music;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services.Profiles;

/// <summary>
/// Switches between music, live modes and the keyboard's own lighting when the program in front changes.
/// It never writes to the keyboard's memory: that would wear out the flash. Lives on the UI thread.
/// </summary>
public sealed partial class ProfilesController : ObservableObject, IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan SettleTime = TimeSpan.FromSeconds(1);

    private readonly MusicController music;
    private readonly LiveController live;
    private readonly TimeProvider timeProvider;
    private readonly ActiveProgramGate gate = new(SettleTime);
    private readonly AppProfileSwitcher switcher = new();
    private readonly DispatcherTimer pollTimer;

    [ObservableProperty]
    private bool isEnabled;

    [ObservableProperty]
    private IReadOnlyList<AppProfileRule> rules;

    [ObservableProperty]
    private AppProfileRule? activeRule;

    public ProfilesController(MusicController music, LiveController live, TimeProvider timeProvider, AppProfileSettings settings)
    {
        this.music = music;
        this.live = live;
        this.timeProvider = timeProvider;
        isEnabled = settings.Enabled;
        rules = settings.Rules;
        pollTimer = new DispatcherTimer(PollInterval, DispatcherPriority.Background, (_, _) => Poll());
        UpdatePolling();
    }

    public AppProfileSettings Settings => new(IsEnabled, Rules);

    /// <summary>The user's own selection: the one to save, also while a profile covers it.</summary>
    public LightingSelection UsualSelection => switcher.Usual ?? CurrentSelection;

    private LightingSelection CurrentSelection => new(
        music.IsEnabled ? LightingSource.Music : live.IsEnabled ? LightingSource.Live : LightingSource.Keyboard,
        music.SelectedEffect.Name,
        music.Palette.Name,
        live.SelectedMode.Name,
        live.Palette.Name);

    public void Dispose() => pollTimer.Stop();

    partial void OnIsEnabledChanged(bool value) => UpdatePolling();

    partial void OnRulesChanged(IReadOnlyList<AppProfileRule> value)
    {
        UpdatePolling();
        if (pollTimer.IsEnabled && RuleFor(gate.Settled) != ActiveRule)
        {
            SwitchTo(RuleFor(gate.Settled));
        }
    }

    private void UpdatePolling()
    {
        var shouldPoll = IsEnabled && Rules.Count > 0;
        if (shouldPoll == pollTimer.IsEnabled)
        {
            return;
        }

        if (shouldPoll)
        {
            pollTimer.Start();
            return;
        }

        pollTimer.Stop();
        gate.Reset();
        SwitchTo(null);
    }

    private void Poll()
    {
        if (gate.Observe(ProgramWatcher.ReadActiveProgram(), timeProvider.GetUtcNow()))
        {
            SwitchTo(RuleFor(gate.Settled));
        }
    }

    private AppProfileRule? RuleFor(string? program) => Rules.FirstOrDefault(rule => rule.Matches(program));

    private void SwitchTo(AppProfileRule? rule)
    {
        if (switcher.SwitchTo(rule, CurrentSelection) is { } selection)
        {
            AppLog.Write(rule is null ? "Profile ended, back to the usual lighting" : $"Profile for {rule.Program}: {rule.Lighting.Source} {rule.Lighting.Mode}");
            Show(selection);
        }

        ActiveRule = rule;
    }

    /// <summary>Switches the unwanted sources off first, so nothing streams with half-applied choices.</summary>
    private void Show(LightingSelection selection)
    {
        if (selection.Source != LightingSource.Music)
        {
            music.IsEnabled = false;
        }

        if (selection.Source != LightingSource.Live)
        {
            live.IsEnabled = false;
        }

        music.SelectedEffect = music.Effects.FirstOrDefault(effect => effect.Name == selection.MusicEffect) ?? music.SelectedEffect;
        music.Palette = MusicPalette.Find(selection.MusicPalette);
        live.SelectedMode = live.Modes.FirstOrDefault(mode => mode.Name == selection.LiveMode) ?? live.SelectedMode;
        live.Palette = MusicPalette.Find(selection.LivePalette);
        music.IsEnabled = selection.Source == LightingSource.Music;
        live.IsEnabled = selection.Source == LightingSource.Live;
    }
}
