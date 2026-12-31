using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Cetox.App;

/// <summary>Tells screen readers "2 of 4" for the entries of every drop-down (switched on in its style). Windows works the
/// numbers out itself only while the list is open; after a choice the closed list named its entries without them.</summary>
public static class ListPlaces
{
    public static readonly DependencyProperty SayProperty =
        DependencyProperty.RegisterAttached("Say", typeof(bool), typeof(ListPlaces), new PropertyMetadata(false, OnSay));

    public static bool GetSay(DependencyObject d) => (bool)d.GetValue(SayProperty);
    public static void SetSay(DependencyObject d, bool value) => d.SetValue(SayProperty, value);

    private static void OnSay(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ItemsControl list || !(bool)e.NewValue) return;
        list.ItemContainerGenerator.StatusChanged += (_, _) =>
        {
            if (list.ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated) return;
            for (var i = 0; i < list.Items.Count; i++)
            {
                if (list.ItemContainerGenerator.ContainerFromIndex(i) is not { } entry) continue;
                AutomationProperties.SetPositionInSet(entry, i + 1);
                AutomationProperties.SetSizeOfSet(entry, list.Items.Count);
            }
        };
    }
}
