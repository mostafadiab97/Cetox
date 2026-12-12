using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Cetox.Core;
using Cetox.Core.Look;

namespace Cetox.App;

/// <summary>
/// System · Light · Dark (owner, inbox 9). Picking one repaints the window at once and is remembered in settings.json
/// (App.SetChoice); "--theme" still wins for tests and Windows high contrast wins over everything (ThemeRule). Arrow
/// keys move between the three and select, like radio buttons in Windows; the selected one is announced by its name.
/// </summary>
public partial class ThemeSwitch : UserControl
{
    private bool _filling;

    public ThemeSwitch()
    {
        InitializeComponent();
        var t = Texts.Current;
        Label.Text = t.LookGroup;
        AutomationProperties.SetName(Group, t.LookGroup);
        SystemOption.Content = t.LookSystem;
        LightOption.Content = t.LookLight;
        DarkOption.Content = t.LookDark;
        Show(App.Choice);
    }

    private RadioButton[] Options => [SystemOption, LightOption, DarkOption];

    private void Show(ThemeChoice choice)
    {
        _filling = true;
        Options[(int)choice].IsChecked = true;
        _filling = false;
    }

    private void OnChecked(object sender, RoutedEventArgs e)
    {
        if (_filling) return;
        var choice = (ThemeChoice)Array.IndexOf(Options, sender);
        if (!App.SetChoice(choice)) Label.Text = Texts.Current.SettingsNotSaved; // shown now, but not remembered: say so
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        var step = e.Key switch { Key.Right or Key.Down => 1, Key.Left or Key.Up => -1, _ => 0 };
        if (step == 0) return;
        var options = Options;
        var current = Array.FindIndex(options, o => o.IsChecked == true);
        var next = options[(current + step + options.Length) % options.Length];
        next.IsChecked = true;
        next.Focus();
        e.Handled = true;
    }
}
