using Cetox.Core;
using Cetox.Core.Processes;
using Cetox.Core.Reports;
using Cetox.Core.Space;
using Cetox.Core.Startup;
using Cetox.Windows;

namespace Cetox.App;

/// <summary>What the pages have measured so far, shared so the report can include it. Lives only in memory: Cetox
/// keeps no scan results on disk.</summary>
public sealed class AppState
{
    public SpaceScanResult? LastScan { get; set; }
    public IReadOnlyList<StartupItem>? Startup { get; set; }
    public IReadOnlyList<AppUsage>? Running { get; set; }
    public IReadOnlyList<Cetox.Core.Status.StatusCheck>? Status { get; set; }
    public SettingsStore Settings { get; } = SettingsStore.ForCurrentUser();
    public Updater Updater { get; } = new();

    public static string AppVersion =>
        typeof(AppState).Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "?";

    public string BuildReport(bool hideFileNames = false) => HealthReport.Build(Texts.Current, new ReportInput(
        AppVersion, DateTimeOffset.Now, WindowsProbe.ReadWindows(), WindowsProbe.ReadDrives(),
        LastScan, Startup, Running, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), hideFileNames, Status));
}
