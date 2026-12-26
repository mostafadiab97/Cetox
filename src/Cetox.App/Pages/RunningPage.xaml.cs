using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Cetox.Core;
using Cetox.Windows;

namespace Cetox.App.Pages;

public partial class RunningPage : UserControl
{
    private bool _loaded;

    public sealed record Row(string App, int Count, string Memory, string Cpu, double MemoryShare, Cetox.Core.Processes.AppUsage Usage)
    {
        public string CloseLabel => Texts.Current.AppClose;
        public string CloseName => Texts.Current.AppCloseName(App);
        public string CloseId => "Close-" + Usage.Name;
        public Visibility CloseVisibility => Usage.Closable ? Visibility.Visible : Visibility.Collapsed;
        public string NoWindow => Usage.Closable ? "" : Texts.Current.AppNoWindow;
        public Visibility NoWindowVisibility => Usage.Closable ? Visibility.Collapsed : Visibility.Visible;
        public override string ToString() => $"{App}, {Memory}, {Cpu}"; // what a screen reader says for the row
    }

    private (string App, string Path)? _closed;

    public RunningPage()
    {
        InitializeComponent();
        foreach (var (column, path) in new[] { (ColApp, "App"), (ColCpu, "Cpu"), (ColCount, "Count") }) TableColumns.Trim(column, path);
        TableColumns.Share(List, (ColApp, 1, 160)); // review U-03
        var t = Texts.Current;
        Heading.Text = t.RunningHeading;
        Intro.Text = t.RunningIntro;
        RefreshButton.Content = t.Refresh;
        ColApp.Header = t.ColumnApp;
        ColCount.Header = t.ColumnProcesses;
        ColMemory.Header = t.ColumnMemory;
        ColCpu.Header = t.ColumnProcessor;
        ColAction.Header = t.ColumnAction;
        StartAgain.Content = t.AppStartAgain;
        AutomationProperties.SetName(List, t.RunningHeading);
    }

    public void LoadOnce()
    {
        if (_loaded) return;
        _loaded = true;
        _ = MeasureAsync();
    }

    private void OnRefresh(object sender, RoutedEventArgs e) => _ = MeasureAsync();

    private async Task MeasureAsync()
    {
        var t = Texts.Current;
        RefreshButton.IsEnabled = false;
        Status.Text = t.Measuring;
        try
        {
            var apps = await ProcessProbe.MeasureAsync(TimeSpan.FromSeconds(1));
            App.State.Running = apps;
            var most = Math.Max(1, apps.Count > 0 ? apps[0].PrivateBytes : 1);
            // The 40 heaviest, and every app with a window (it can be closed, so it is shown wherever it ranks).
            List.ItemsSource = apps.Where((a, i) => i < 40 || a.Closable).Select(a => new Row(
                a.Description is { } d && !d.Equals(a.Name, StringComparison.OrdinalIgnoreCase) ? $"{d} ({a.Name})" : a.Name,
                a.ProcessCount,
                SizeFormat.Bytes(a.PrivateBytes),
                a.CpuUnknown ? t.Unknown : a.CpuPercent.ToString("0.0", Texts.EnglishFormat) + "%",
                100.0 * a.PrivateBytes / most, a)).ToList();
            Status.Text = "";
        }
        catch (Exception ex)
        {
            Cetox.Core.Diagnostics.Diag.Problem("running", "shown to the user", ex);
            Status.Text = t.MeasureFailed(ex.Message); // never stay on "Measuring…"
        }
        finally
        {
            RefreshButton.IsEnabled = true;
        }
    }

    /// <summary>Asks the app to close the normal way, waits a few seconds, says what happened, then measures again.</summary>
    private async void OnClose(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Row row } button) return;
        var t = Texts.Current;
        button.IsEnabled = false;
        App.State.Busy++;
        AppCloser.Result result;
        try { result = await AppCloser.CloseAsync(row.Usage.Name, App.State.ActionLog, TimeSpan.FromSeconds(5)); }
        finally { App.State.Busy--; }
        CloseResult.Text = result.Logged ? t.AppClosed(row.App, result.Asked, result.StillOpen) : t.AppCloseNotLogged(row.App);
        _closed = result.Logged && result.Asked > 0 && result.StillOpen == 0 && row.Usage.ProgramPath is { } path ? (row.App, path) : null;
        StartAgain.Visibility = _closed is null ? Visibility.Collapsed : Visibility.Visible;
        ClosePanel.Visibility = Visibility.Visible;
        await MeasureAsync();
    }

    private void OnStartAgain(object sender, RoutedEventArgs e)
    {
        if (_closed is not { } closed) return;
        CloseResult.Text = Texts.Current.AppStarted(closed.App, AppCloser.StartAgain(closed.Path, App.State.ActionLog));
        StartAgain.Visibility = Visibility.Collapsed;
        _closed = null;
    }
}
