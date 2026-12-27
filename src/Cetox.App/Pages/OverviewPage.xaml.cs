using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Cetox.Core;
using Cetox.Core.Overview;
using Cetox.Core.Processes;
using Cetox.Core.Reports;
using Cetox.Windows;

namespace Cetox.App.Pages;

/// <summary>The first page (D-028): what is worth a look, a few figures at a glance, and the drives.</summary>
public partial class OverviewPage : UserControl
{
    public event Action<string>? ScanRequested;
    public event Action<FindingTarget>? OpenRequested;


    public sealed record FindingRow(Finding Finding, string Title, string Detail, string Action, Style ChipStyle, Geometry Icon,
        Brush IconBrush, Style ButtonStyle)
    {
        public string SecondAction => Finding.SecondAction ?? "";
        public Visibility SecondVisibility => Finding.SecondAction is null ? Visibility.Collapsed : Visibility.Visible;
        public string Spoken => $"{Title}. {Detail}";

        public override string ToString() => Spoken; // what screen readers say for the card
    }

    public sealed record DriveRow(string Name, double UsedPercent, string FreeText, Style BarStyle, string Spoken)
    {
        public override string ToString() => Spoken;
    }

    private bool _measuring;
    private bool _lookAgain;

    public OverviewPage()
    {
        InitializeComponent();
        var t = Texts.Current;
        Heading.Text = t.OverviewHeading;
        LookAgainButton.Content = t.LookAgain;
        IntroTitle.Text = t.IntroTitle;
        IntroSteps.Text = t.IntroSteps;
        IntroDone.Content = t.IntroDone;
        Intro.Visibility = App.State.Settings.Load().IntroSeen == true || Cetox.Windows.ExamplePc.Active ? Visibility.Collapsed : Visibility.Visible;
        GlanceLabel.Text = t.AtAGlance;
        DrivesLabel.Text = t.DrivesHeading;
        NothingText.Text = t.NothingToLookAt;
        MemoryLabel.Text = t.TileMemory;
        HeaviestLabel.Text = t.TileHeaviest;
        StartupLabel.Text = t.TileStartup;
        WindowsLabel.Text = t.TileWindows;
        AutomationProperties.SetName(DriveList, t.DrivesHeading);
        AutomationProperties.SetName(MemoryTile, t.TileMemory);
        AutomationProperties.SetName(HeaviestTile, t.TileHeaviest);
        AutomationProperties.SetName(StartupTile, t.TileStartup);
        AutomationProperties.SetName(WindowsTile, t.TileWindows);
        Loaded += async (_, _) => { if (!_measuring && App.State.Running is null) await RefreshAsync(); };
        // Held batches past their days (Q36 A): read off the window's thread, at start and after any cleaning.
        Loaded += async (_, _) => await ReadExpiredAsync();
        App.State.HoldingChanged += () => _ = ReadExpiredAsync();
        App.State.StatusChanged += ShowFindings; // a reading from either page updates the cards
        App.State.CleanupChanged += ShowFindings;
        // Drive bars and the warning card follow a new level at once, from the drives already read (review 0.4, finding
        // 12: no new reading of Windows on the UI thread); a new colour mode rebuilds the rows with its colours.
        App.State.WarnLevelChanged += ShowDrives;
        App.ThemeChanged += ShowDrives;
        _ = ShowQuickFactsAsync();
    }

    private bool _factsRead;

    /// <summary>What takes a moment only: Windows, drives, memory, startup list, the findings. Read off the window's
    /// thread (review 0.4, 12): a slow or sleeping drive never freezes the window.</summary>
    private async Task ShowQuickFactsAsync()
    {
        var t = Texts.Current;
        try
        {
            var known = App.State.Startup;
            var (w, memory, startup, drives) = await Task.Run(() => (WindowsProbe.ReadWindows(), WindowsProbe.ReadMemory(), known ?? StartupProbe.Read(), WindowsProbe.ReadDrives()));
            App.State.Startup ??= startup;
            _drives = drives;
            _factsRead = true;
            ShowFacts(t, w, memory);
        }
        catch (Exception ex)
        {
            Cetox.Core.Diagnostics.Diag.Problem("overview", "shown to the user", ex);
            LookedAt.Text = t.OverviewFactFailed(ex.Message); // never fail silently
        }
    }

    private void ShowFacts(TextSet t, WindowsFacts w, (long Total, long Available)? read)
    {
        LookedAt.Text = t.LookedAt(DateTimeOffset.Now);
        WindowsName.Text = $"{WindowsNaming.FriendlyName(w.ProductName, w.Build) ?? t.Unknown} · {w.DisplayVersion ?? t.Unknown}";
        WindowsBuild.Text = $"{t.BuildLabel} {WindowsNaming.FullBuild(w.Build, w.UpdateRevision) ?? t.Unknown}";

        if (read is { } memory && memory.Total > 0)
        {
            var used = memory.Total - memory.Available;
            MemoryFigure.Text = SizeFormat.Bytes(used);
            MemoryOf.Text = t.OfTotal(SizeFormat.Bytes(memory.Total));
            MemoryBar.Value = 100.0 * used / memory.Total;
            AutomationProperties.SetName(MemoryBar, $"{t.TileMemory}: {MemoryFigure.Text} {MemoryOf.Text}");
            AutomationProperties.SetName(MemoryTile, $"{t.TileMemory}: {MemoryFigure.Text} {MemoryOf.Text}"); // the value is part of the name (U-09)
        }
        AutomationProperties.SetName(WindowsTile, $"{t.TileWindows}: {WindowsName.Text}, {WindowsBuild.Text}");

        var startup = App.State.Startup ?? [];
        var on = startup.Count(s => s.Enabled);
        StartupFigure.Text = on.ToString(Texts.EnglishFormat);
        StartupOff.Text = t.StartupOnOff(startup.Count - on);
        AutomationProperties.SetName(StartupTile, $"{t.TileStartup}: {StartupFigure.Text} {StartupOff.Text}");
        ShowDrives();
    }

    /// <summary>Drive rows and the "Worth a look" cards from the drives already read.</summary>
    private void ShowDrives()
    {
        var t = Texts.Current;
        DriveList.ItemsSource = _drives.Select(d => new DriveRow(
            d.Name,
            d.PercentFree is { } free ? 100 - free : 0,
            d.FreeBytes is { } f && d.TotalBytes is { } all ? t.DriveFreeOf(SizeFormat.Bytes(f), SizeFormat.Bytes(all)) : t.DriveUnreadable,
            (Style)FindResource(Cetox.Core.Watch.SpaceWarning.IsBelow(d, App.State.WarnPercent) ? "AttentionBar" : "BarStyle"),
            $"{d.Name} {HealthReport.DriveLine(t, d)}")).ToList();
        ShowFindings();
    }

    private IReadOnlyList<DriveFacts> _drives = [];
    private bool _statusFailed;
    private IReadOnlyList<Cetox.Core.Actions.HeldBatch> _expiredHeld = [];

    private async Task ReadExpiredAsync()
    {
        try
        {
            _expiredHeld = await Task.Run(() => App.State.ExpiredHeld().Select(m => m.Batch).ToList());
            ShowFindings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>The "Worth a look" cards; shown again when the Windows status has been read.</summary>
    private void ShowFindings()
    {
        var t = Texts.Current;
        var findings = Findings.Build(t, _drives, App.State.Startup, App.State.Status, App.State.Cleanup, App.State.WarnPercent, App.State.History,
            expiredHeld: _expiredHeld, heldDays: App.State.HoldingDays);
        var state = Cetox.Core.Overview.NothingCard.Of(findings.Count, App.State.Status is not null && _factsRead, _statusFailed,
            App.State.Status?.Any(c => c.State == Cetox.Core.Status.CheckState.Unknown) == true);
        FindingsLabel.Text = state == NothingState.Reading ? t.WorthALookPlain : t.WorthALook(findings.Count);
        FindingList.ItemsSource = findings.Select((f, i) => Row(f, i == 0)).ToList();
        // Inbox 64 (U-01): green only after the Windows status was read; while reading, neutral; failed, said so.
        NothingCard.Visibility = state == NothingState.Hidden ? Visibility.Collapsed : Visibility.Visible;
        NothingText.Text = state switch
        {
            NothingState.Reading => t.StillReadingStatus,
            NothingState.NotRead => t.StatusNotRead,
            NothingState.Partly => t.StatusPartlyRead,
            _ => t.NothingToLookAt,
        };
        NothingChip.Style = (Style)FindResource(state switch { NothingState.Fine => "ChipFine", NothingState.NotRead or NothingState.Partly => "ChipAttention", _ => "ChipStyle" });
        NothingIcon.Data = (Geometry)FindResource(state switch { NothingState.Fine => "IconCheck", NothingState.NotRead or NothingState.Partly => "IconWarning", _ => "IconInfo" });
        NothingIcon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,
            state switch { NothingState.Fine => "Fine", NothingState.NotRead or NothingState.Partly => "Attention", _ => "Ink" });
        FindingList.Visibility = findings.Count == 0 ? Visibility.Collapsed : Visibility.Visible; // an empty list has no size
    }

    private FindingRow Row(Finding f, bool first)
    {
        var (chip, brush) = f.Level switch
        {
            FindingLevel.Problem => ("ChipProblem", "Problem"),
            FindingLevel.Attention => ("ChipAttention", "Attention"),
            _ => ("ChipStyle", "Ink"),
        };
        var icon = f.Target switch
        {
            FindingTarget.Space => "IconDisk",
            FindingTarget.Startup => "IconPower",
            FindingTarget.Running => "IconPulse",
            FindingTarget.Cleanup => "IconClean",
            _ => "IconShield",
        };
        return new FindingRow(f, f.Title, f.Detail, f.Action, (Style)FindResource(chip), (Geometry)FindResource(icon),
            (Brush)FindResource(brush), (Style)FindResource(first ? "PrimaryButton" : "SecondaryButton"));
    }

    /// <summary>The one-second measurement of running apps, for the "heaviest app" tile.</summary>
    private async Task RefreshAsync()
    {
        var t = Texts.Current;
        _measuring = true;
        LookAgainButton.IsEnabled = false;
        HeaviestName.Text = t.Measuring;
        HeaviestDetail.Text = "";
        try
        {
            App.State.Running = await ProcessProbe.MeasureAsync(TimeSpan.FromSeconds(1));
            var top = App.State.Running.FirstOrDefault();
            HeaviestName.Text = top?.Description ?? top?.Name ?? t.Unknown;
            HeaviestDetail.Text = top is null ? "" : t.HeaviestDetail(SizeFormat.Bytes(top.PrivateBytes),
                top.CpuUnknown ? t.Unknown : $"{top.CpuPercent:0.#}%");
            AutomationProperties.SetName(HeaviestTile, $"{t.TileHeaviest}: {HeaviestName.Text}, {HeaviestDetail.Text}");
        }
        catch (Exception ex)
        {
            HeaviestName.Text = t.Unknown;
            Cetox.Core.Diagnostics.Diag.Problem("overview", "shown to the user", ex);
            HeaviestDetail.Text = t.OverviewFactFailed(ex.Message);
        }
        try
        {
            // The Windows status takes a few seconds (WMI, event logs); its card joins "Worth a look" when ready.
            await App.State.LoadStatusAsync(again: _lookAgain);
            _lookAgain = false;
            _statusFailed = false;
            ShowFindings();
        }
        catch (Exception ex)
        {
            // The status page shows its own error when opened; here the card says it failed (U-01), never "all is well".
            Cetox.Core.Diagnostics.Diag.Problem("overview", "Windows status not read", ex);
            _statusFailed = true;
            ShowFindings();
        }
        finally
        {
            _measuring = false;
            LookAgainButton.IsEnabled = true;
        }
    }

    private void OnIntroDone(object sender, RoutedEventArgs e)
    {
        Intro.Visibility = Visibility.Collapsed;
        var store = App.State.Settings;
        var settings = store.Load();
        settings.IntroSeen = true;
        if (!store.Save(settings)) Cetox.Core.Diagnostics.Diag.Problem("settings", "the closed introduction could not be saved"); // shown again next time
    }

    private async void OnLookAgain(object sender, RoutedEventArgs e)
    {
        App.State.Startup = null;
        _lookAgain = true;
        await ShowQuickFactsAsync();
        await RefreshAsync();
    }

    private void OnFinding(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: FindingRow row }) return;
        if (row.Finding.Target == FindingTarget.Space && row.Finding.Argument is { } root) ScanRequested?.Invoke(root);
        else if (row.Finding.Target == FindingTarget.Cleanup && row.Finding.SecondAction is not null) CleanRequested?.Invoke(); // a full drive (F-05)
        else OpenRequested?.Invoke(row.Finding.Target);
    }

    private void OnFindingSecond(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: FindingRow { Finding.Argument: { } root } }) ScanRequested?.Invoke(root);
    }

    /// <summary>Clean up, with Look started (it only measures; nothing changes).</summary>
    public event Action? CleanRequested;

    private void OnRunningTile(object sender, RoutedEventArgs e) => OpenRequested?.Invoke(FindingTarget.Running);

    private void OnStartupTile(object sender, RoutedEventArgs e) => OpenRequested?.Invoke(FindingTarget.Startup);

    private void OnStatusTile(object sender, RoutedEventArgs e) => OpenRequested?.Invoke(FindingTarget.Status);
}
