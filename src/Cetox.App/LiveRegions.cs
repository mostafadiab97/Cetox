using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;

namespace Cetox.App;

/// <summary>
/// Inbox 67: a text marked as a live region ("Polite") is only read out by a screen reader when the app raises
/// LiveRegionChanged; WPF does not do that by itself. Every such text in the window (TextBlock or TextBox) raises it
/// when its text changes, so results ("Copied", "Done: …", "3 selected") are heard, not only shown.
/// </summary>
internal static class LiveRegions
{
    public static void Watch(DependencyObject root)
    {
        foreach (var element in Walk(root))
        {
            if (AutomationProperties.GetLiveSetting(element) == AutomationLiveSetting.Off) continue;
            var text = element switch { TextBlock => TextBlock.TextProperty, TextBox => TextBox.TextProperty, _ => null };
            if (text is null || element is not UIElement ui) continue;
            DependencyPropertyDescriptor.FromProperty(text, element.GetType()).AddValueChanged(element, (_, _) => Raise(ui));
        }
    }

    private static void Raise(UIElement element)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged)) return; // nobody listening: nothing to do
        (UIElementAutomationPeer.FromElement(element) ?? UIElementAutomationPeer.CreatePeerForElement(element))
            ?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    /// <summary>Every element of the window, pages included (logical tree: pages that were never shown are there too).</summary>
    private static IEnumerable<DependencyObject> Walk(DependencyObject root)
    {
        var seen = new HashSet<DependencyObject>();
        var stack = new Stack<DependencyObject>([root]);
        while (stack.Count > 0)
        {
            var d = stack.Pop();
            if (!seen.Add(d)) continue;
            yield return d;
            foreach (var child in LogicalTreeHelper.GetChildren(d).OfType<DependencyObject>()) stack.Push(child);
            if (d is Visual or System.Windows.Media.Media3D.Visual3D)
                for (var i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) stack.Push(VisualTreeHelper.GetChild(d, i));
        }
    }
}
