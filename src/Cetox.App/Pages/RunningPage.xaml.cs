using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Cetox.Core;
using Cetox.Windows;

namespace Cetox.App.Pages;

public partial class RunningPage : UserControl
{
    private bool _loaded;

    public sealed record Row(string App, int Count, string Memory, string Cpu, double MemoryShare)
    {
        public override string ToString() => $"{App}, {Memory}, {Cpu}"; // what a screen reader says for the row
    }

    public RunningPage()
    {
        InitializeComponent();
        var t = Texts.Current;
        Heading.Text = t.RunningHeading;
        Intro.Text = t.RunningIntro;
        RefreshButton.Content = t.Refresh;
        ColApp.Header = t.ColumnApp;
        ColCount.Header = t.ColumnProcesses;
        ColMemory.Header = t.ColumnMemory;
        ColCpu.Header = t.ColumnProcessor;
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
            List.ItemsSource = apps.Take(40).Select(a => new Row(
                a.Description is { } d && !d.Equals(a.Name, StringComparison.OrdinalIgnoreCase) ? $"{d} ({a.Name})" : a.Name,
                a.ProcessCount,
                SizeFormat.Bytes(a.PrivateBytes),
                a.CpuUnknown ? t.Unknown : a.CpuPercent.ToString("0.0", CultureInfo.CurrentCulture) + "%",
                100.0 * a.PrivateBytes / most)).ToList();
            Status.Text = "";
        }
        catch (Exception ex)
        {
            Status.Text = t.MeasureFailed(ex.Message); // never stay on "Measuring…"
        }
        finally
        {
            RefreshButton.IsEnabled = true;
        }
    }
}
