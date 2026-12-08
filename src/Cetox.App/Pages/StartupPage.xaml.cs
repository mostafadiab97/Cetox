using System.Windows.Automation;
using System.Windows.Controls;
using Cetox.Core;
using Cetox.Core.Startup;
using Cetox.Windows;

namespace Cetox.App.Pages;

public partial class StartupPage : UserControl
{
    private bool _loaded;

    public sealed record Row(string Name, string Publisher, string Scope, string State, string Program)
    {
        public override string ToString() => $"{Name}, {State}, {Publisher}"; // spoken by screen readers
    }

    public StartupPage()
    {
        InitializeComponent();
        var t = Texts.Current;
        Heading.Text = t.StartupHeading;
        Intro.Text = t.StartupIntro;
        Gap.Text = t.StartupNotListedYet;
        ColName.Header = t.ColumnName;
        ColPublisher.Header = t.ColumnPublisher;
        ColScope.Header = t.ColumnStartsFor;
        ColState.Header = t.ColumnState;
        ColProgram.Header = t.ColumnProgram;
        AutomationProperties.SetName(List, t.StartupHeading);
    }

    public void LoadOnce()
    {
        if (_loaded) return;
        _loaded = true;
        var t = Texts.Current;
        var items = StartupProbe.Read();
        App.State.Startup = items;
        Summary.Text = t.StartupSummary(items.Count(i => i.Enabled), items.Count);
        List.ItemsSource = items
            .OrderByDescending(i => i.Enabled).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .Select(i => new Row(
                i.Description is { } d && !d.Equals(i.Name, StringComparison.OrdinalIgnoreCase) ? $"{i.Name} ({d})" : i.Name,
                i.Publisher ?? t.Unknown,
                i.Scope == StartupScope.ThisUser ? t.ScopeThisUser : t.ScopeAllUsers,
                i.Enabled ? t.StateOn : t.StateOff,
                i.FileExists ? i.ExecutablePath ?? i.Command : $"{i.ExecutablePath ?? i.Command} ({t.FileMissing})"))
            .ToList();
    }
}
