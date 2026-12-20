using Ak820Driver.App.ViewModels;
using Avalonia.Controls;

namespace Ak820Driver.App.Services;

/// <summary>Builds the tray menu: music on/off, effect choice, open and quit. Keeps check marks in sync.</summary>
public static class TrayMenuBuilder
{
    public static NativeMenu Build(MusicController music, IReadOnlyList<EffectOption> effectOptions, Action openWindow, Action quit)
    {
        var musicItem = new NativeMenuItem("Music mode") { ToggleType = MenuItemToggleType.CheckBox, IsChecked = music.IsEnabled };
        musicItem.Click += (_, _) => music.IsEnabled = !music.IsEnabled;

        var effectItems = effectOptions.Select(option =>
        {
            var item = new NativeMenuItem(option.Title) { ToggleType = MenuItemToggleType.Radio, IsChecked = option.Effect == music.SelectedEffect };
            item.Click += (_, _) => music.SelectedEffect = option.Effect;
            return (option, item);
        }).ToArray();

        var effectMenu = new NativeMenu();
        foreach (var (_, item) in effectItems)
        {
            effectMenu.Items.Add(item);
        }

        music.PropertyChanged += (_, eventArgs) =>
        {
            musicItem.IsChecked = music.IsEnabled;
            foreach (var (option, item) in effectItems)
            {
                item.IsChecked = option.Effect == music.SelectedEffect;
            }
        };

        var openItem = new NativeMenuItem("Open AK820 Pro Driver");
        openItem.Click += (_, _) => openWindow();
        var quitItem = new NativeMenuItem("Quit");
        quitItem.Click += (_, _) => quit();

        var menu = new NativeMenu();
        menu.Items.Add(musicItem);
        menu.Items.Add(new NativeMenuItem("Effect") { Menu = effectMenu });
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(openItem);
        menu.Items.Add(quitItem);
        return menu;
    }
}
