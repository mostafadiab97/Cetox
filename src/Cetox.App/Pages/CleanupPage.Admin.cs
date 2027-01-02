using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Cetox.Core;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Cetox.Core.Reports;
using Cetox.Windows;

namespace Cetox.App.Pages;

/// <summary>Windows' own files on the Clean up page: the administrator helper's list, old drivers, the note for IT.</summary>
public partial class CleanupPage
{
    /// <summary>
    /// Windows' own places (FR-16): listed by the administrator helper after Windows' prompt (a normal account may not
    /// even look inside them), then deleted for good by the same helper, which waits for the user's decision. Without administrator rights
    /// on this account, a report for IT instead (0.9 plan, section 6).
    /// </summary>
    private async Task ReviewAdmin(TextSet t, IReadOnlyList<CleanupLocation> places)
    {
        var mine = ++_review;
        EndAdminSession();
        _choices = [];
        _safe = [];
        _planned = [];
        DriveRow.Visibility = Visibility.Collapsed; // nothing of a previous normal review stays on screen (review 0.9, 12)
        AppsCard.Visibility = WarnCard.Visibility = Visibility.Collapsed;
        LeftoversNote.Visibility = Visibility.Collapsed;
        ReviewHeading.Text = t.ReviewHeading;
        ReviewList.ItemsSource = null;
        _adminPlaces = places;
        // Every account gets Windows' own prompt (D-056): an administrator says Yes, a standard account asks for an
        // administrator's name and password. Cetox never sees them. No at the prompt: nothing changed, the note for IT.
        if (places.Any(p => p.Id == OldDrivers.PlaceId))
        {
            await ReviewDrivers(t, mine);
            return;
        }
        // Program leftovers go to the Recycle Bin of the account that moves them: on a standard account that would be
        // the administrator's, out of reach, so the helper refuses; say so before any prompt (review 0.10, 4).
        if (places.Any(p => p.Id == AdminCatalog.ProgramLeftovers) && !AdminBridge.CanElevate())
        {
            ShowReview(ReviewState.Report);
            ReviewSummary.Text = t.LeftoversNeedAdminAccount + " " + t.AdminReportIntro;
            ReviewList.ItemsSource = AdminNote(t, places).Select(l => new ReviewRow(l)).ToList();
            return;
        }
        ShowReview(ReviewState.Listing);
        ReviewSummary.Text = t.AdminListing;
        var found = await AdminBridge.OpenAsync(CancellationToken.None);
        if (mine != _review)
        {
            found.Session?.Dispose(); // the user went back meanwhile: the helper ends, nothing changed
            return;
        }
        if (found.Session is not { } session)
        {
            if (AdminBridge.NothingRan(found.Problem)) ShowAdminReport(t, found.Problem);
            else
            {
                Cetox.Core.Diagnostics.Diag.Problem("admin", "listing: " + (found.Problem ?? "no reason given"));
                ReviewSummary.Text = t.AdminFailed(found.Problem ?? "");
            }
            return;
        }
        var ids = places.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        _adminSession = session;
        var files = session.Files.Where(f => ids.Contains(f.PlaceId)).ToList();
        _adminLeftovers = ids.Contains(AdminCatalog.ProgramLeftovers);
        if (files.Count == 0)
        {
            EndAdminSession();
            ReviewSummary.Text = t.ReviewNothing;
            ShowReview(ReviewState.Empty);
            return;
        }
        // Windows' own files are all included; program leftovers are ticked by the user, folder by folder or file by file.
        _safe = _adminLeftovers ? [] : files;
        var rows = ListRows(t, places, _safe, new YourFilesPlanner.Result(_adminLeftovers ? files : [], []), new SafetyGuard([], []));
        _choices = rows.Where(r => r.Choosable).ToList();
        ShowRows(rows);
        _filling = true;
        WayHolding.IsChecked = false;
        // Leftovers go only to the Recycle Bin, so it must have room (review 0.9, 3); the helper checks again.
        var binFits = !_adminLeftovers || files.GroupBy(f => f.Path[..2], StringComparer.OrdinalIgnoreCase)
            .All(g => ShellRecycleBin.Fits(g.Key, g.Sum(f => f.Size), g.Max(f => f.Size)));
        // Each kind has exactly one way (AdminProtocol.Check): only that one is shown, with the sentence why (review
        // F-03, U-01), so nothing looks pre-selected and no choice is shown without words or with a stale reason.
        ShowWays(holding: false, recycle: _adminLeftovers, permanent: !_adminLeftovers);
        WayRecycleText.Text = binFits ? t.WayRecycle : WhyNoBin(t, files.Select(f => f.Path[..2]).Distinct().Select(ShellRecycleBin.Off));
        WayRecycle.IsEnabled = _adminLeftovers && binFits;
        WayPermanent.IsEnabled = !_adminLeftovers;
        WayRecycle.IsChecked = _adminLeftovers && binFits;
        WayPermanent.IsChecked = false; // never selected by Cetox, also as the only way (WAY-03, D-088): WhyText says what to do
        WhyText.Text = _adminLeftovers ? (binFits ? t.AdminLeftoversWhy : t.AdminLeftoversNoRoom) : t.AdminWayWhy + " " + t.AdminSelectWay;
        if (session.LeftOut > 0) WhyText.Text += " " + t.AdminNamesLeftOut(session.LeftOut);
        WhyText.Visibility = Visibility.Visible;
        _filling = false;
        ShowReview(ReviewState.Review);
        Recompute();
    }

    /// <summary>Closes the pipe, which ends the helper. Called whenever its list is no longer on screen.</summary>
    private void EndAdminSession()
    {
        _adminSession?.Dispose();
        _adminSession = null;
    }

    /// <summary>Old drivers: Windows' driver store can be read without rights; each package gets its own tick box.</summary>
    private async Task ReviewDrivers(TextSet t, int mine)
    {
        _adminDrivers = true;
        ShowReview(ReviewState.Listing);
        ReviewSummary.Text = t.ReviewListing;
        IReadOnlyList<DriverPackage> old;
        try { old = await Task.Run(DriverStore.Old); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            Cetox.Core.Diagnostics.Diag.Problem("cleanup", "shown to the user", ex);
            if (mine == _review) ReviewSummary.Text = t.ReviewFailed(ex.Message); // never fail silently
            return;
        }
        if (mine != _review) return;
        if (old.Count == 0)
        {
            ReviewSummary.Text = t.ReviewNothing;
            ShowReview(ReviewState.Empty);
            return;
        }
        var infFolder = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "INF");
        var rows = new List<ReviewRow> { new(PlaceName(t, OldDrivers.PlaceId)) };
        rows.AddRange(old.Select(p => new ReviewRow("   " + t.DriverLine(SizeFormat.Bytes(p.Size), p.Original, p.Provider,
                p.Date == DateTime.MinValue ? "?" : p.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), p.Inf),
            new PlannedFile(Path.Join(infFolder, p.Inf), p.Size, p.Date, OldDrivers.PlaceId, infFolder, UserChose: true))));
        _choices = rows.Where(r => r.Choosable).ToList();
        ShowRows(rows);
        _filling = true;
        ShowWays(holding: false, recycle: false, permanent: true); // Windows' own call is the only way (review F-03, U-01)
        WayHolding.IsChecked = WayRecycle.IsChecked = false;
        WayPermanent.IsEnabled = true;
        WayPermanent.IsChecked = false; // the user selects it (WAY-03, D-088)
        WhyText.Text = t.DriversWhy + " " + t.AdminSelectWay;
        WhyText.Visibility = Visibility.Visible;
        _filling = false;
        ShowReview(ReviewState.Review);
        Recompute();
    }

    /// <summary>"Copy note for IT" (review F-12): the same note as after declining the prompt, copied straight away, with
    /// no administrator prompt at all; for a colleague whose work laptop has no administrator password.</summary>
    private void OnCopyNoteForIt(object sender, RoutedEventArgs e)
    {
        var t = Texts.Current;
        var places = _rows.Where(r => r.Item.Location.Risk == CleanupRisk.AdminOnly).Select(r => r.Item.Location).Where(l => AdminCatalog.Has(l.Id)).ToList();
        try
        {
            Clipboard.SetText(string.Join(Environment.NewLine, AdminNote(t, places)));
            Status.Text = t.NoteForItCopied;
        }
        catch (System.Runtime.InteropServices.ExternalException) { Status.Text = t.ClipboardBusy; }
    }

    /// <summary>No at Windows' prompt (D-056): nothing changed, and the note for IT to copy.</summary>
    private void ShowAdminReport(TextSet t, string? problem)
    {
        ShowReview(ReviewState.Report);
        ReviewSummary.Text = (problem == AdminBridge.Declined ? t.AdminDeclined : t.AdminBlocked((problem ?? "")[Math.Min(AdminBridge.BlockedPrefix.Length, problem?.Length ?? 0)..])) + " " + t.AdminReportIntro;
        ReviewList.ItemsSource = AdminNote(t, _adminPlaces).Select(l => new ReviewRow(l)).ToList();
    }

    /// <summary>Windows' own files: the approved list goes to the administrator helper that made it (no second prompt);
    /// its log lines are written here before it touches a file. Old drivers get their one prompt here.</summary>
    private async Task ActAdmin(TextSet t)
    {
        var way = _adminLeftovers ? RemoveWay.RecycleBin : RemoveWay.Permanent;
        if (ChosenWay != way || _planned.Count == 0) return;
        var plan = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), way, null, _planned, DateTimeOffset.Now, Confirmed: true);
        var freeBefore = new Dictionary<string, long>();
        Dictionary<string, long>? binBefore = null; // the same account's bin: the helper refuses another's
        ShowReview(ReviewState.Work);
        WorkStop.Visibility = Visibility.Collapsed; // the helper's batch is short and cannot be stopped from here
        WorkBar.Visibility = Visibility.Collapsed; // nothing to measure; a moving bar has no place in the theme and looked full (second review U-15)
        WorkText.Text = _adminDrivers ? t.AdminWaiting : t.AdminWorking;
        App.State.Busy++;
        AdminBridge.BatchRun run;
        var restart = false;
        try
        {
            (freeBefore, binBefore) = await Task.Run(() => (FreeSpace(plan), way == RemoveWay.RecycleBin ? BinItems(plan) : null)); // review S-04
            if (_adminDrivers)
            {
                var (outcomes, problem) = await AdminBridge.DriversAsync(_planned.Select(f => Path.GetFileName(f.Path)).ToList(), App.State.ActionLog, CancellationToken.None);
                restart = outcomes?.Any(o => o.NeedsRestart) == true;
                run = outcomes is null ? new AdminBridge.BatchRun(null, problem) : new AdminBridge.BatchRun(OldDrivers.Result(plan, outcomes, problem), problem);
            }
            else if (_adminSession is { } session) run = await session.RunAsync(plan, App.State.ActionLog);
            else run = new AdminBridge.BatchRun(null, t.AdminListExpired);
        }
        catch (Exception ex)
        {
            run = new AdminBridge.BatchRun(null, ex.Message); // never fail silently
        }
        finally
        {
            App.State.Busy--;
            EndAdminSession(); // one list, one batch
            WorkBar.Visibility = Visibility.Visible;
        }
        if (run.Result is null && AdminBridge.NothingRan(run.Problem))
        {
            ShowAdminReport(t, run.Problem); // nothing changed; the note for IT
            return;
        }
        if (run.Problem is { } said) Cetox.Core.Diagnostics.Diag.Info("admin", "batch: " + said);
        var notStarted = run.Result is not null ? null : t.AdminFailed(run.Problem ?? "");
        var extra = run.Result is not null && run.Problem is { } p && p != AdminBridge.Declined ? new List<string> { t.AdminFailed(p) } : [];
        if (restart) extra.Add(t.DriversRestart);
        if (binBefore is not null && run.Result is { } moved && BinCount.Shortfall(binBefore, ShellRecycleBin.Items, moved.Count(Outcome.Done)) is > 0 and var missing)
        {
            extra.Add(t.RecycleMaybePermanent(missing));
            App.State.ActionLog.Append(ActionLogFormat.Note("recycle-check", plan.Id, DateTimeOffset.Now, [$"bin gained {missing} fewer items than handed over"]));
        }
        _lastResult = run.Result;
        ShowResult(t, plan, run.Result, notStarted, freeBefore, extra);
        App.State.NotifyHolding();
    }

    private List<string> AdminNote(TextSet t, IReadOnlyList<CleanupLocation> places) =>
        AdminCatalog.NoteForIt(t, places, _rows.Select(r => r.Item).ToList(), Environment.GetFolderPath(Environment.SpecialFolder.Windows));
}
