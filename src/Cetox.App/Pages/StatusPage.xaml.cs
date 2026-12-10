using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Cetox.Core;
using Cetox.Core.Status;
using Cetox.Windows;

namespace Cetox.App.Pages;

/// <summary>Windows status: security, updates, disks/battery/devices, sign-in and the problems Windows recorded.</summary>
public partial class StatusPage : UserControl
{
    public sealed record Row(string Title, string Summary, string? Detail, string StateWord, Style ChipStyle, Geometry Icon, Brush IconBrush)
    {
        public string Spoken => $"{Title}: {StateWord}. {Summary}";

        public override string ToString() => Spoken; // what screen readers say for the row
    }

    public sealed record Area(string Name, IReadOnlyList<Row> Rows)
    {
        public override string ToString() => Name;
    }

    private bool _loaded;

    public StatusPage()
    {
        InitializeComponent();
        var t = Texts.Current;
        Heading.Text = t.StatusHeading;
        Intro.Text = t.StatusIntro;
        RefreshButton.Content = t.LookAgain;
        AutomationProperties.SetName(Areas, t.StatusHeading);
        NetworkLabel.Text = t.AreaNetwork;
        NetworkIntro.Text = t.NetworkIntro;
        NetworkButton.Content = t.CheckNetworkButton;
        AutomationProperties.SetName(NetworkRows, t.AreaNetwork);
    }

    /// <summary>Reads the checks the first time the page opens (they take a moment).</summary>
    public async void LoadOnce()
    {
        if (_loaded) return;
        _loaded = true;
        if (App.State.Status is { } ready) Show(ready); // already read by the Overview
        else await LoadAsync();
    }

    private async void OnRefresh(object sender, RoutedEventArgs e) => await LoadAsync();

    public async Task LoadAsync()
    {
        var t = Texts.Current;
        RefreshButton.IsEnabled = false;
        Summary.Text = t.StatusReading;
        try
        {
            var facts = await StatusProbe.ReadAllAsync();
            var checks = StatusPageModel.Build(t, facts, WindowsProbe.ReadWindows());
            App.State.Status = checks;
            Show(checks);
        }
        catch (Exception ex)
        {
            Summary.Text = t.MeasureFailed(ex.Message); // never fail silently
        }
        finally
        {
            RefreshButton.IsEnabled = true;
        }
    }

    public void Show(IReadOnlyList<StatusCheck> checks)
    {
        var t = Texts.Current;
        var (attention, problems) = StatusPageModel.Count(checks);
        Summary.Text = t.StatusCounts(attention, problems);
        var areas = new List<Area>();
        foreach (var area in Enum.GetValues<CheckArea>().Where(a => a != CheckArea.Network))
        {
            var rows = checks.Where(c => c.Area == area).Select(ToRow).ToList();
            if (area == CheckArea.Problems && rows.Count == 0)
                rows.Add(ToRow(new StatusCheck(area, t.NoProblemsRecorded, CheckState.Fine, "")));
            if (rows.Count > 0) areas.Add(new Area(AreaName(t, area), rows));
        }
        Areas.ItemsSource = areas;
    }

    private Row ToRow(StatusCheck c)
    {
        var t = Texts.Current;
        var (chip, icon, brush, word) = c.State switch
        {
            CheckState.Fine => ("ChipFine", "IconCheck", "Fine", t.StateFine),
            CheckState.Attention => ("ChipAttention", "IconWarning", "Attention", t.StateAttention),
            CheckState.Problem => ("ChipProblem", "IconCross", "Problem", t.StateProblem),
            _ => ("ChipStyle", "IconQuestion", "Muted", t.StateUnknown),
        };
        return new Row(c.Title, c.Summary, c.Detail, word, (Style)FindResource(chip), (Geometry)FindResource(icon), (Brush)FindResource(brush));
    }

    private async void OnCheckNetwork(object sender, RoutedEventArgs e)
    {
        var t = Texts.Current;
        NetworkButton.IsEnabled = false;
        NetworkStatus.Text = t.NetworkChecking;
        try
        {
            var checks = NetworkEvaluator.Checks(t, await NetworkProbe.CheckAsync()).ToList();
            NetworkRows.ItemsSource = checks.Select(ToRow).ToList();
            NetworkRows.Visibility = Visibility.Visible;
            NetworkStatus.Text = "";
            // The report includes the network lines once they were checked.
            App.State.Status = (App.State.Status ?? []).Where(c => c.Area != CheckArea.Network).Concat(checks).ToList();
        }
        catch (Exception ex)
        {
            NetworkStatus.Text = t.MeasureFailed(ex.Message);
        }
        finally
        {
            NetworkButton.IsEnabled = true;
        }
    }

    private static string AreaName(TextSet t, CheckArea a) => a switch
    {
        CheckArea.Security => t.AreaSecurity,
        CheckArea.Updates => t.AreaUpdates,
        CheckArea.Hardware => t.AreaHardware,
        CheckArea.SignIn => t.AreaSignIn,
        CheckArea.Problems => t.AreaProblems,
        _ => t.AreaNetwork,
    };
}
