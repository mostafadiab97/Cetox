using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Cetox.App;

/// <summary>The space bar ticks the row the keyboard is on (WND-12), as if its tick box was clicked. A row whose box is
/// hidden or off stays as it is; on the box itself, or on a button in the row, the key keeps its own meaning.</summary>
public static class RowTick
{
    public static readonly DependencyProperty WithSpaceProperty =
        DependencyProperty.RegisterAttached("WithSpace", typeof(bool), typeof(RowTick), new PropertyMetadata(false, OnWithSpace));

    public static bool GetWithSpace(DependencyObject d) => (bool)d.GetValue(WithSpaceProperty);
    public static void SetWithSpace(DependencyObject d, bool value) => d.SetValue(WithSpaceProperty, value);

    private static void OnWithSpace(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ListBox list) return;
        list.PreviewKeyDown -= OnKey;
        if ((bool)e.NewValue) list.PreviewKeyDown += OnKey;
    }

    private static void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Space || Keyboard.Modifiers != ModifierKeys.None || e.OriginalSource is not ListBoxItem row) return;
        if (Box(row) is not { IsEnabled: true } box) return;
        e.Handled = true;
        if (!e.IsRepeat) ((IToggleProvider)new CheckBoxAutomationPeer(box)).Toggle();
    }

    /// <summary>The tick box in a row, when it shows one.</summary>
    internal static CheckBox? Box(DependencyObject under)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(under); i++)
        {
            var child = VisualTreeHelper.GetChild(under, i);
            if (child is CheckBox { IsVisible: true } box) return box;
            if (Box(child) is { } inside) return inside;
        }
        return null;
    }
}
