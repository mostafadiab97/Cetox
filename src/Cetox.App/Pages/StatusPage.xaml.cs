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
        App.ThemeChanged += Repaint; // a new colour mode rebuilds the rows that carry colours (inbox 11)
        var t = Texts.Current;
        Heading.Text = t.StatusHeading;
        Intro.Text = t.StatusIntro;
        RefreshButton.Content = t.LookAgain;
        AutomationProperties.SetName(Areas, t.StatusHeading);
        ErrorCodeHeading.Text = t.ErrorCodeHeading;
        ErrorCodeIntro.Text = t.ErrorCodeIntro;
        ErrorCodeButton.Content = t.ErrorCodeButton;
        AutomationProperties.SetName(ErrorCodeBox, t.ErrorCodeLabel);
        // A message copied from Windows has several lines; a box of one line would keep only the first.
        DataObject.AddPastingHandler(ErrorCodeBox, (_, e) =>
        {
            if (e.DataObject.GetData(DataFormats.UnicodeText) is not string text) return;
            var line = new DataObject();
            line.SetData(DataFormats.UnicodeText, text.ReplaceLineEndings(" "));
            e.DataObject = line;
        });
        AdviceHeading.Text = t.AdviceHeading;
        AdviceIntro.Text = t.AdviceIntro;
        AutomationProperties.SetName(AdviceList, t.AdviceHeading);
        NetworkLabel.Text = t.AreaNetwork;
        NetworkIntro.Text = t.NetworkIntro;
        NetworkButton.Content = t.CheckNetworkButton;
        AutomationProperties.SetName(NetworkRows, t.AreaNetwork);
        App.State.StatusChanged += () => { if (_loaded && App.State.Status is { } now) Show(now); };
    }

    /// <summary>Reads the checks the first time the page opens (they take a moment).</summary>
    public async void LoadOnce()
    {
        if (_loaded) return;
        _loaded = true;
        await LoadAsync(again: false); // shares the Overview's reading if it is still running
    }

    private async void OnRefresh(object sender, RoutedEventArgs e) => await LoadAsync(again: true);

    public async Task LoadAsync(bool again)
    {
        var t = Texts.Current;
        RefreshButton.IsEnabled = false;
        Summary.Text = t.StatusReading;
        _ = ShowAdviceAsync(); // beside the checks: neither waits for the other
        try
        {
            Show(await App.State.LoadStatusAsync(again));
        }
        catch (Exception ex)
        {
            Cetox.Core.Diagnostics.Diag.Problem("status", "shown to the user", ex);
            Summary.Text = t.StatusReadFailed(ex.Message); // never fail silently, with this page's button name (F-07)
        }
        finally
        {
            RefreshButton.IsEnabled = true;
        }
    }

    private IReadOnlyList<Cetox.Core.Hardware.Advice>? _advice;

    private async Task ShowAdviceAsync()
    {
        _advice = await App.State.LoadAdviceAsync();
        ShowAdvice();
    }

    private void ShowAdvice()
    {
        AdviceList.ItemsSource = _advice?.Select(a =>
            ToRow(new StatusCheck(CheckArea.Hardware, a.Title, Cetox.Core.Hardware.HardwareAdvisor.State(a.Kind), a.Text)) with { StateWord = Texts.Current.AdviceWord(a.Kind) }).ToList();
        AdviceList.Visibility = _advice is { Count: > 0 } ? Visibility.Visible : Visibility.Collapsed;
    }

    // ----- Error codes (COD): from Cetox's own list, nothing goes online ------------------------------------------------

    private void OnExplainCode(object sender, RoutedEventArgs e) => ExplainCode();

    private void OnCodeKey(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter) return;
        e.Handled = true;
        ExplainCode();
    }

    private void ExplainCode()
    {
        var t = Texts.Current;
        ErrorCodeAnswer.Text = t.ErrorCodeSaid(Cetox.Core.Errors.ErrorCodes.Explain(t, ErrorCodeBox.Text));
        ErrorCodeAnswer.Visibility = Visibility.Visible;
    }

    private IReadOnlyList<StatusCheck>? _shown;
    private IReadOnlyList<StatusCheck>? _network;

    /// <summary>A new colour mode: the rows are built again, so their status colours follow (inbox 11).</summary>
    private void Repaint()
    {
        ShowAdvice();
        if (_shown is { } checks) Show(checks);
        if (_network is { } network) NetworkRows.ItemsSource = network.Select(ToRow).ToList();
    }

    public void Show(IReadOnlyList<StatusCheck> checks)
    {
        _shown = checks;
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
        Areas.Visibility = Visibility.Visible; // an empty list has no size (accessibility check)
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
            _network = checks;
            NetworkRows.ItemsSource = checks.Select(ToRow).ToList();
            NetworkRows.Visibility = Visibility.Visible;
            NetworkStatus.Text = "";
            App.State.Network = checks; // the report includes the network lines once they were checked
        }
        catch (Exception ex)
        {
            Cetox.Core.Diagnostics.Diag.Problem("status", "shown to the user", ex);
            NetworkStatus.Text = t.NetworkCheckFailed(ex.Message);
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
