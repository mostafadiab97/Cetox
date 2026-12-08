using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Cetox.Core;
using Cetox.Core.Reports;
using Cetox.Windows;

namespace Cetox.App.Pages;

public partial class OverviewPage : UserControl
{
    public event Action<string>? ScanRequested;

    public sealed record DriveRow(string Line, double UsedPercent, string Warning, Visibility WarningVisibility, string ScanLabel, string Root);

    public OverviewPage()
    {
        InitializeComponent();
        var t = Texts.Current;
        Heading.Text = t.OverviewHeading;
        LooksOnly.Text = t.LooksOnly;
        WindowsHeading.Text = t.WindowsHeading;
        DrivesHeading.Text = t.DrivesHeading;
        AutomationProperties.SetName(DriveList, t.DrivesHeading);

        var w = WindowsProbe.ReadWindows();
        EditionLine.Text = $"{t.EditionLabel}: {WindowsNaming.FriendlyName(w.ProductName, w.Build) ?? t.Unknown}";
        VersionLine.Text = $"{t.VersionLabel}: {w.DisplayVersion ?? t.Unknown}";
        BuildLine.Text = $"{t.BuildLabel}: {WindowsNaming.FullBuild(w.Build, w.UpdateRevision) ?? t.Unknown}";
        DriveList.ItemsSource = WindowsProbe.ReadDrives().Select(d => new DriveRow(
            $"{d.Name} {HealthReport.DriveLine(t, d)}",
            d.PercentFree is { } free ? 100 - free : 0,
            t.LowSpaceWarning,
            HealthReport.IsLow(d) ? Visibility.Visible : Visibility.Collapsed,
            t.ScanDrive(d.Name),
            d.Name + "\\")).ToList();
    }

    private void OnScan(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string root }) ScanRequested?.Invoke(root);
    }
}
