using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Cetox.App;

/// <summary>
/// Test-only (UI tests, gated like the sandbox: CETOX_UI_TEST=1): checks the pointer rule (Q43 A, D-051) inside Cetox.
/// The hand over every enabled clickable control itself, never over empty space or the rows around controls. For
/// every page (and Clean up after a look) it asks WPF which element the mouse would hit at each point and finds the
/// pointer the way WPF does: the first element up the tree that sets one. CI runners have no visible pointer, so this
/// cannot be read from Windows from outside (0.9 CI).
/// </summary>
internal static class PointerCheck
{
    public static async Task RunAsync(MainWindow window, string file)
    {
        var lines = new List<string>();
        var wrong = 0;
        var measured = 0;
        // Self-test first: with the hand set on the whole page (the 0.5.0 symptom), the check must see mistakes;
        // otherwise it could not tell and the run fails.
        await Settle();
        var root = (FrameworkElement)window.Content;
        root.Cursor = Cursors.Hand;
        int seen = 0, ignored = 0;
        Check(window, "self-test", [], ref seen, ref ignored);
        root.Cursor = null;
        lines.Add($"self-test: {seen} points with the hand on the whole page");
        if (seen < 10)
        {
            wrong++;
            lines.Add("WRONG the check cannot see a hand where it does not belong");
        }
        foreach (var tab in window.Nav.Items.OfType<TabItem>().ToList())
        {
            window.Nav.SelectedItem = tab;
            await Settle();
            Check(window, tab.Name, lines, ref wrong, ref measured);
            if (tab.Content is Pages.CleanupPage cleanup)
            {
                await cleanup.LookAsync();
                await Settle();
                Check(window, tab.Name + "+look", lines, ref wrong, ref measured);
            }
        }
        lines.Insert(0, $"measured {measured}, wrong {wrong}");
        System.IO.File.WriteAllText(file, string.Join(Environment.NewLine, lines), Encoding.UTF8);
        Application.Current.Shutdown(wrong == 0 && measured > 50 ? 0 : 1);
    }

    private static async Task Settle()
    {
        await Task.Delay(400);
        await Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
    }

    /// <summary>Buttons, tick boxes, choices, tabs, lists to pick from. Not: column headers (they do not sort) and the
    /// arrows of scroll bars (the arrow is Windows' convention there).</summary>
    private static bool Clickable(DependencyObject d) =>
        (d is ButtonBase and not GridViewColumnHeader || d is ComboBox or ComboBoxItem or TabItem) && !InScrollBar(d);

    private static bool InScrollBar(DependencyObject d)
    {
        for (var p = Parent(d); p is not null; p = Parent(p)) if (p is ScrollBar) return true;
        return false;
    }

    /// <summary>The pointer WPF shows over <paramref name="hit"/>: the first element up the tree with one set.</summary>
    private static Cursor? Effective(DependencyObject? hit)
    {
        for (var d = hit; d is not null; d = Parent(d))
        {
            if (d is FrameworkElement { Cursor: { } c }) return c;
            if (d is FrameworkContentElement { Cursor: { } cc }) return cc;
        }
        return null; // the window's own: the arrow
    }

    private static DependencyObject? Parent(DependencyObject d) =>
        d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) ?? LogicalTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);

    private static bool InsideClickable(DependencyObject? hit)
    {
        for (var d = hit; d is not null; d = Parent(d))
        {
            if (Clickable(d)) return true;
            if (d is Window) return false;
        }
        return false;
    }

    private static void Check(Window window, string page, List<string> lines, ref int wrong, ref int measured)
    {
        var root = (FrameworkElement)window.Content;
        // 1. Every visible, enabled clickable control: the hand at its centre.
        foreach (var control in Descendants(root).OfType<FrameworkElement>().Where(e => Clickable(e) && e.IsVisible && e.IsEnabled && e.ActualWidth > 0))
        {
            var centre = control.TranslatePoint(new Point(control.ActualWidth / 2, control.ActualHeight / 2), root);
            if (centre.X < 0 || centre.Y < 0 || centre.X > root.ActualWidth || centre.Y > root.ActualHeight) continue; // scrolled away
            var hit = root.InputHitTest(centre) as DependencyObject;
            if (hit is null || !IsWithin(hit, control)) continue; // something else lies on top (a scroll viewer's edge)
            measured++;
            if (Effective(hit) != Cursors.Hand)
            {
                wrong++;
                lines.Add($"WRONG {page}: no hand over {control.GetType().Name} '{AutomationName(control)}'");
            }
        }
        // 2. A grid of points on no clickable control: never the hand.
        for (var y = 4.0; y < root.ActualHeight - 4; y += 23)
            for (var x = 4.0; x < root.ActualWidth - 4; x += 31)
            {
                var hit = root.InputHitTest(new Point(x, y)) as DependencyObject;
                if (InsideClickable(hit)) continue;
                measured++;
                if (Effective(hit) == Cursors.Hand)
                {
                    wrong++;
                    lines.Add($"WRONG {page}: hand on empty space at ({x:0},{y:0}) over {hit?.GetType().Name} (inside {Owner(hit)})");
                }
            }
    }

    private static bool IsWithin(DependencyObject hit, DependencyObject control)
    {
        for (var d = hit; d is not null; d = Parent(d)) if (ReferenceEquals(d, control)) return true;
        return false;
    }

    private static string Owner(DependencyObject? hit)
    {
        for (var d = hit; d is not null; d = Parent(d))
            if (d is FrameworkElement { Name.Length: > 0 } fe) return fe.Name;
        return "?";
    }

    private static string AutomationName(FrameworkElement e) =>
        System.Windows.Automation.AutomationProperties.GetAutomationId(e) is { Length: > 0 } id ? id : e.Name;

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        var queue = new Queue<DependencyObject>([root]);
        while (queue.Count > 0)
        {
            var d = queue.Dequeue();
            yield return d;
            if (d is Visual or System.Windows.Media.Media3D.Visual3D)
                for (var i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) queue.Enqueue(VisualTreeHelper.GetChild(d, i));
        }
    }
}
