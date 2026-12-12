using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Cetox.Core;
using Cetox.Core.Cleanup;
using Cetox.Core.Reports;
using Cetox.Windows;

namespace Cetox.App.Pages;

/// <summary>What could be cleaned (0.3): measures the catalog places and explains each. Removes nothing.</summary>
public partial class CleanupPage : UserControl
{
    public sealed record Row(string Name, string Explain, string Loss, string SizeText, string RiskWord, string Detail, Style ChipStyle,
        Geometry Icon, Brush IconBrush)
    {
        public string Spoken => $"{Name}: {SizeText}, {RiskWord}. {Explain}";

        public override string ToString() => Spoken;
    }

    public sealed record Group(string Name, IReadOnlyList<Row> Rows)
    {
        public override string ToString() => Name;
    }

    private CancellationTokenSource? _cancel;

    public CleanupPage()
    {
        InitializeComponent();
        App.ThemeChanged += () => { if (_shown is { } items) Show(items); }; // a new colour mode rebuilds the rows that carry colours (inbox 11)
        var t = Texts.Current;
        Heading.Text = t.CleanupHeading;
        Intro.Text = t.CleanupIntro;
        LooksOnly.Text = t.LooksOnlyNote;
        LookButton.Content = t.CleanupLook;
        StopButton.Content = t.Stop;
        SafeLabel.Text = t.RiskTile(CleanupRisk.Safe);
        CheckLabel.Text = t.RiskTile(CleanupRisk.CheckFirst);
        YoursLabel.Text = t.RiskTile(CleanupRisk.YourFiles);
        AdminLabel.Text = t.RiskTile(CleanupRisk.AdminOnly);
        AutomationProperties.SetName(Groups, t.CleanupHeading);
    }

    private async void OnLook(object sender, RoutedEventArgs e) => await LookAsync();

    private void OnStop(object sender, RoutedEventArgs e) => _cancel?.Cancel();

    public async Task LookAsync()
    {
        var t = Texts.Current;
        _cancel?.Cancel();
        var mine = new CancellationTokenSource();
        _cancel = mine;
        LookButton.IsEnabled = false;
        StopButton.IsEnabled = true;
        var found = new List<CleanupItem>();
        var next = 0;
        Status.Text = t.CleanupLooking(PlaceName(t, CleanupCatalog.All[0].Id));
        var progress = new Progress<CleanupItem>(item =>
        {
            if (_cancel != mine) return;
            found.Add(item);
            next++;
            Status.Text = next < CleanupCatalog.All.Count ? t.CleanupLooking(PlaceName(t, CleanupCatalog.All[next].Id)) : "";
            Show(found);
        });
        try
        {
            await CleanupProbe.MeasureAllAsync(progress, mine.Token);
            if (_cancel == mine) Status.Text = t.CleanupDone(DateTimeOffset.Now);
        }
        catch (OperationCanceledException)
        {
            if (_cancel == mine) Status.Text = t.CleanupStopped;
        }
        catch (Exception ex)
        {
            if (_cancel == mine) Status.Text = t.MeasureFailed(ex.Message); // never fail silently
        }
        finally
        {
            if (_cancel == mine)
            {
                LookButton.IsEnabled = true;
                StopButton.IsEnabled = false;
                _cancel = null;
                App.State.SetCleanup(found, stopped: found.Count < CleanupCatalog.All.Count);
            }
            mine.Dispose();
        }
    }

    private static string PlaceName(TextSet t, string id) => t.CleanupPlaces.TryGetValue(id, out var w) ? w.Name : id;

    private IReadOnlyList<CleanupItem>? _shown;

    private void Show(IReadOnlyList<CleanupItem> items)
    {
        _shown = items;
        var t = Texts.Current;
        var totals = CleanupSummary.ByRisk(items);
        SafeFigure.Text = SizeFormat.Bytes(totals[CleanupRisk.Safe]);
        CheckFigure.Text = SizeFormat.Bytes(totals[CleanupRisk.CheckFirst]);
        YoursFigure.Text = SizeFormat.Bytes(totals[CleanupRisk.YourFiles]);
        AdminFigure.Text = SizeFormat.Bytes(totals[CleanupRisk.AdminOnly]);
        Tiles.Visibility = Visibility.Visible;
        Groups.ItemsSource = items.Where(i => !i.IsEmpty)
            .GroupBy(i => i.Location.Group).OrderBy(g => g.Key)
            .Select(g => new Group(t.CleanupGroupName(g.Key), g.OrderByDescending(i => i.Bytes).Select(ToRow).ToList()))
            .ToList();
        Groups.Visibility = Visibility.Visible; // an empty list has no size (accessibility check)
    }

    private Row ToRow(CleanupItem i)
    {
        var t = Texts.Current;
        var words = t.CleanupPlaces.TryGetValue(i.Location.Id, out var w) ? w : new CleanupText(i.Location.Id, "", "");
        var (chip, icon, brush) = i.Location.Risk switch
        {
            CleanupRisk.Safe => ("ChipFine", "IconCheck", "Fine"),
            CleanupRisk.CheckFirst => ("ChipAttention", "IconWarning", "Attention"),
            CleanupRisk.YourFiles => ("ChipStyle", "IconFolder", "Ink"),
            _ => ("ChipStyle", "IconShield", "Muted"),
        };
        var size = i.NotReadable ? t.SizeNotReadable : $"{SizeFormat.Bytes(i.Bytes)}";
        var detail = string.Join(Environment.NewLine, i.Entries.Take(12).Select(e => e switch
        {
            { Copies: { } c, Size: { } s } => $"{t.CopiesLine(c, SizeFormat.Bytes(s))}   {e.Path}",
            { Size: { } s, Changed: { } d } => $"{SizeFormat.Bytes(s),10}   {e.Path}   ({t.ChangedOn(d.ToLocalTime())})",
            { Size: { } s } => $"{SizeFormat.Bytes(s),10}   {e.Path}",
            _ => e.Path,
        }));
        return new Row(words.Name, words.Explain, t.IfRemoved + words.Loss, size, t.RiskWord(i.Location.Risk), detail,
            (Style)FindResource(chip), (Geometry)FindResource(icon), (Brush)FindResource(brush));
    }
}
