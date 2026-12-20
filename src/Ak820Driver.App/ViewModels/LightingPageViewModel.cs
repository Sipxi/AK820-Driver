using System.ComponentModel;
using Ak820Driver.App.Controls;
using Ak820Driver.App.Services;
using Ak820Driver.App.Services.Live;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Commands;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ak820Driver.App.ViewModels;

public sealed partial class LightingPageViewModel : PageViewModel
{
    [ObservableProperty]
    private string colorHex = string.Empty;

    [ObservableProperty]
    private HsvColor pickerColor;

    [ObservableProperty]
    private IReadOnlyList<RgbColor>? customFrame;

    public LightingPageViewModel(LightingController lighting, MusicController music, LiveController live, KeyboardService keyboard)
        : base("Lighting", "◐")
    {
        Lighting = lighting;
        Music = music;
        Live = live;
        Keyboard = keyboard;
        colorHex = lighting.Color.ToString();
        pickerColor = ToHsv(lighting.Color);
        lighting.PropertyChanged += OnLightingChanged;
        lighting.CustomColorsChanged += RefreshCustomFrame;
        RefreshCustomFrame();
    }

    public LightingController Lighting { get; }

    public MusicController Music { get; }

    public LiveController Live { get; }

    public KeyboardService Keyboard { get; }

    public IReadOnlyList<RgbColor> Swatches { get; } =
    [
        new(0xFF, 0x4D, 0x00), new(0xFF, 0x00, 0x00), new(0xFF, 0xB0, 0x00), new(0xFF, 0xE1, 0x4D),
        new(0x4D, 0xFF, 0x6A), new(0x00, 0xFF, 0xC8), new(0x00, 0xA0, 0xFF), new(0x30, 0x50, 0xFF),
        new(0x9B, 0x4D, 0xFF), new(0xFF, 0x4D, 0xD2), new(0xFF, 0xC8, 0xA0), new(0xFF, 0xFF, 0xFF),
    ];

    public KeyboardLayout Layout => Music.Layout;

    public bool IsCustomMode => Lighting.SelectedMode.Id == LightingModeCatalog.CustomModeId;

    public bool ShowsColor => Lighting.SelectedMode.UsesColor || IsCustomMode;

    public bool ShowsRainbowSwitch => Lighting.SelectedMode.UsesColor;

    public bool ShowsColorPicker => IsCustomMode || !Lighting.IsRainbow;

    public bool ShowsSpeed => Lighting.SelectedMode.UsesSpeed;

    public bool ShowsBrightness => Lighting.SelectedMode.Id != LightingModeCatalog.OffModeId;

    public bool ShowsDirection => Lighting.SelectedMode.Axis != DirectionAxis.None;

    public bool IsVertical => Lighting.SelectedMode.Axis == DirectionAxis.Vertical;

    public string FirstDirectionGlyph => IsVertical ? "↑" : "←";

    public string SecondDirectionGlyph => IsVertical ? "↓" : "→";

    public bool IsFirstDirection => Lighting.Direction == (IsVertical ? LightingModeCatalog.DirectionUp : LightingModeCatalog.DirectionLeft);

    public bool IsSecondDirection => Lighting.Direction == (IsVertical ? LightingModeCatalog.DirectionDown : LightingModeCatalog.DirectionRight);

    [RelayCommand]
    private void PickSwatch(RgbColor swatch) => Lighting.Color = swatch;

    [RelayCommand]
    private void PaintKey(KeyPaintRequest request) => Lighting.PaintStroke(Layout.Keys[request.Position].LedIndex, request.StartsStroke);

    [RelayCommand]
    private void FillAllKeys() => Lighting.FillKeys(Layout.Keys.Select(key => key.LedIndex));

    [RelayCommand]
    private void ClearKeys() => Lighting.ClearKeys();

    [RelayCommand]
    private void PickFirstDirection() =>
        Lighting.Direction = IsVertical ? LightingModeCatalog.DirectionUp : LightingModeCatalog.DirectionLeft;

    [RelayCommand]
    private void PickSecondDirection() =>
        Lighting.Direction = IsVertical ? LightingModeCatalog.DirectionDown : LightingModeCatalog.DirectionRight;

    [RelayCommand]
    private Task RestoreAsync() => Lighting.RestoreAsync();

    partial void OnPickerColorChanged(HsvColor value)
    {
        var rgb = value.ToRgb();
        var picked = new RgbColor(rgb.R, rgb.G, rgb.B);
        if (picked != Lighting.Color)
        {
            Lighting.Color = picked;
        }
    }

    partial void OnColorHexChanged(string value)
    {
        if (RgbColor.TryParseHex(value, out var parsed) && parsed != Lighting.Color)
        {
            Lighting.Color = parsed;
        }
    }

    private void RefreshCustomFrame() =>
        CustomFrame = Layout.Keys.Select(key => Lighting.CustomColors[key.LedIndex]).ToArray();

    private static HsvColor ToHsv(RgbColor color) => Color.FromRgb(color.Red, color.Green, color.Blue).ToHsv();

    private void OnLightingChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(LightingController.SelectedMode):
                OnPropertyChanged(nameof(IsCustomMode));
                OnPropertyChanged(nameof(ShowsRainbowSwitch));
                OnPropertyChanged(nameof(ShowsColorPicker));
                OnPropertyChanged(nameof(ShowsColor));
                OnPropertyChanged(nameof(ShowsSpeed));
                OnPropertyChanged(nameof(ShowsBrightness));
                OnPropertyChanged(nameof(ShowsDirection));
                OnPropertyChanged(nameof(IsVertical));
                OnPropertyChanged(nameof(FirstDirectionGlyph));
                OnPropertyChanged(nameof(SecondDirectionGlyph));
                OnPropertyChanged(nameof(IsFirstDirection));
                OnPropertyChanged(nameof(IsSecondDirection));
                break;
            case nameof(LightingController.IsRainbow):
                OnPropertyChanged(nameof(ShowsColorPicker));
                break;
            case nameof(LightingController.Direction):
                OnPropertyChanged(nameof(IsFirstDirection));
                OnPropertyChanged(nameof(IsSecondDirection));
                break;
            case nameof(LightingController.Color):
                ColorHex = Lighting.Color.ToString();
                var current = PickerColor.ToRgb();
                if (new RgbColor(current.R, current.G, current.B) != Lighting.Color)
                {
                    PickerColor = ToHsv(Lighting.Color);
                }

                break;
        }
    }
}
