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

/// <summary>The holding area and the log on the Clean up page.</summary>
public partial class CleanupPage
{
    private async Task ShowHoldingAsync()
    {
        var t = Texts.Current;
        var (batches, expired, away) = await Task.Run(() =>
        {
            var all = App.State.Holding.Batches();
            return (all, App.State.ExpiredHeld(all), App.State.Holding.Unreachable());
        });
        var rows = batches.OrderByDescending(b => b.Made).Select(b => new HeldRow(b, t.HoldingBatchLine(b.Made, b.Drive, b.Files.Count, SizeFormat.Bytes(b.Bytes)))).ToList();
        HeldList.ItemsSource = rows;
        ShowNewest(t, rows);
        HoldingViewEmpty.Visibility = batches.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        HeldList.Visibility = batches.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        HoldingEmpty.Visibility = batches.Count == 0 && away.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        // Never "nothing is held" while batches wait on a drive that cannot be reached (review D-02); batches found
        // again after a reinstall (D-061) and a recovery that failed (review D-06) are said here too.
        var notes = new List<string>();
        var missing = away.Where(a => !a.DriveThere).ToList();
        var gone = away.Where(a => a.DriveThere).ToList();
        if (missing.Count > 0) notes.Add(t.HoldingUnreachable(missing.Count, string.Join(", ", missing.Select(a => a.Batch.Drive).Distinct(StringComparer.OrdinalIgnoreCase))));
        if (gone.Count > 0) notes.Add(t.HoldingFolderGone(gone.Count, string.Join(", ", gone.Select(a => a.Batch.Drive).Distinct(StringComparer.OrdinalIgnoreCase))));
        _gone = gone.Select(a => a.Batch).ToList();
        HoldingForget.Content = t.ForgetBatches;
        HoldingForget.Visibility = gone.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (App.State.FoundAgain > 0)
        {
            notes.Add(t.HoldingFoundAgain(App.State.FoundAgain));
            App.State.FoundAgain = 0; // shown once
        }
        if (App.State.RecoveryProblem is { } problem) notes.Add(t.RecoveryFailedNote(problem));
        HoldingNotice.Text = string.Join(Environment.NewLine, notes);
        HoldingNotice.Visibility = notes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ConflictRow.Visibility = batches.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        _expired = expired;
        // The card names each batch it would remove (review D-03); "Show files" on that batch lists its files.
        ExpiredText.Text = expired.Count == 0 ? "" : t.ExpiredCard(expired.Count, SizeFormat.Bytes(expired.Sum(b => b.Bytes)), App.State.HoldingDays)
            + Environment.NewLine + t.ExpiredListHeading + Environment.NewLine
            + string.Join(Environment.NewLine, expired.Select(b => "   " + t.HoldingBatchLine(b.Made, b.Drive, b.Files.Count, SizeFormat.Bytes(b.Bytes))));
        ExpiredCard.Visibility = expired.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (App.State.Reconciled is { Count: > 0 } found)
        {
            var all = found.SelectMany(f => f.Results).ToList();
            ReconciledNote.Text = t.Reconciled(DateTimeOffset.Now, all.Count(r => r.Outcome == Outcome.Done),
                all.Count(r => r.Outcome is not (Outcome.Done or Outcome.Failed)), all.Count(r => r.Outcome == Outcome.Failed));
            ReconciledNote.Visibility = Visibility.Visible;
            App.State.Reconciled = []; // shown once
        }
        if (LogView.Visibility == Visibility.Visible) LogText.Text = await Task.Run(() => App.State.LogSummary(t));
    }

    /// <summary>The side card: the newest batch, and how many more wait (HLD-11).</summary>
    private void ShowNewest(TextSet t, List<HeldRow> rows)
    {
        NewestPanel.Visibility = rows.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        HeldMore.Visibility = rows.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        HeldMore.Content = t.HeldMore(rows.Count - 1);
        NewestPanel.DataContext = rows.FirstOrDefault();
        if (rows.Count == 0) return;
        var newest = rows[0];
        NewestText.Text = newest.Line + Environment.NewLine + t.DaysLeft(HoldingExpiry.DaysLeft(newest.Batch.Batch, DateTimeOffset.Now, App.State.HoldingDays));
        AutomationProperties.SetName(NewestRestore, newest.RestoreName);
        AutomationProperties.SetName(NewestFiles, $"{t.HeldFilesButton}: {newest.Line}");
    }

    /// <summary>The choice stands with the held batches, so the card's Restore says it in its hint.</summary>
    private void OnConflictChoice(object sender, SelectionChangedEventArgs e)
    {
        var hint = Texts.Current.RestoreHint((ConflictChoice.SelectedItem as ComboBoxItem)?.Content as string ?? "");
        NewestRestore.ToolTip = hint;
        AutomationProperties.SetHelpText(NewestRestore, hint);
    }

    /// <summary>"Files": the newest batch's files, in the main part.</summary>
    private void OnNewestFiles(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is { } row) row.ShowFiles = true;
        OnHeldMore(sender, e);
    }

    private void OnHeldMore(object sender, RoutedEventArgs e)
    {
        ShowOther(HoldingView);
        FocusNext(PlacesBack);
    }

    private IReadOnlyList<HoldingManifest> _expired = [];
    private IReadOnlyList<HoldingManifest> _gone = [];

    /// <summary>After a restore or removal (review 0.12, 7): the reserve given up for its log lines is said, and made again.</summary>
    private static string ReserveNote()
    {
        var used = LogReserve.TakeUsed();
        _ = Task.Run(() => LogReserve.Make());
        return used ? " " + Texts.Current.ReserveUsed : "";
    }

    /// <summary>"Forget these batches" (review 0.12, 3): only Cetox's lists of batches it can no longer reach go.</summary>
    private async void OnForgetBatches(object sender, RoutedEventArgs e)
    {
        var listed = _gone;
        if (listed.Count == 0) return;
        HoldingForget.IsEnabled = false;
        try
        {
            var forgotten = await Task.Run(() => listed.Count(b => App.State.Holding.Forget(b)));
            HoldingResult.Text = Texts.Current.BatchesForgotten(forgotten, listed.Count);
        }
        finally { HoldingForget.IsEnabled = true; }
        App.State.NotifyHolding();
    }

    private async void OnExpiredRemove(object sender, RoutedEventArgs e)
    {
        var listed = _expired; // exactly the listed batches (Q36 A), even if another expires meanwhile
        if (listed.Count == 0) return;
        ExpiredRemove.IsEnabled = false;
        var total = listed.Sum(b => b.Files.Count);
        IReadOnlyList<FileResult>? removed;
        try { removed = await Locked(HoldStop, (progress, stop) => App.State.Holding.Remove(listed, progress, stop), Working(total), say => HoldingResult.Text = say); }
        finally { ExpiredRemove.IsEnabled = true; } // also after an error (short review 0.5.1)
        if (removed is null) return;
        HoldingResult.Text = ResultLines.Said(Texts.Current, removed, Texts.Current.RemovedResult) + (App.State.Holding.ListSaved ? "" : Texts.Current.ListNotSaved) + ReserveNote();
        App.State.NotifyHolding();
    }

    /// <summary>"Working: n of total files…" in the holding area's result line while a restore or removal runs.</summary>
    private Action<int> Working(int total) => n => HoldingResult.Text = Texts.Current.Working(n, total);

    private static HeldRow? RowOf(object sender) => (sender as FrameworkElement)?.DataContext as HeldRow;

    private async void OnRestoreHeld(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        var conflict = ConflictChoice.SelectedItem is ComboBoxItem { Tag: RestoreConflict c } ? c : RestoreConflict.KeepBoth;
        HeldList.IsEnabled = NewestPanel.IsEnabled = false;
        IReadOnlyList<FileResult>? back;
        try { back = await Locked(HoldStop, (progress, stop) => App.State.Holding.Restore(row.Batch, conflict, progress: progress, stop: stop), Working(row.Batch.Files.Count), say => HoldingResult.Text = say); }
        finally { HeldList.IsEnabled = NewestPanel.IsEnabled = true; }
        if (back is null) return;
        HoldingResult.Text = ResultLines.Said(Texts.Current, back, Texts.Current.RestoredResult) + (App.State.Holding.ListSaved ? "" : Texts.Current.ListNotSaved) + ReserveNote();
        App.State.NotifyHolding();
    }

    private void OnRemoveHeld(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        row.ShowFiles = true; // the last step lists what goes (review D-03)
        row.Confirm = true;
    }

    private void OnHeldFiles(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is { } row) row.ShowFiles = !row.ShowFiles;
    }

    /// <summary>Only the ticked files of one batch come back (review D-03); the rest stay held.</summary>
    private async void OnRestoreSelected(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        var only = row.Files.Where(f => f.Ticked).Select(f => f.Entry.Original).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (only.Count == 0) return;
        var conflict = ConflictChoice.SelectedItem is ComboBoxItem { Tag: RestoreConflict c } ? c : RestoreConflict.KeepBoth;
        HeldList.IsEnabled = NewestPanel.IsEnabled = false;
        IReadOnlyList<FileResult>? back;
        try { back = await Locked(HoldStop, (progress, stop) => App.State.Holding.Restore(row.Batch, conflict, only, progress, stop), Working(only.Count), say => HoldingResult.Text = say); }
        finally { HeldList.IsEnabled = NewestPanel.IsEnabled = true; }
        if (back is null) return;
        HoldingResult.Text = ResultLines.Said(Texts.Current, back, Texts.Current.RestoredResult) + (App.State.Holding.ListSaved ? "" : Texts.Current.ListNotSaved) + ReserveNote();
        App.State.NotifyHolding();
    }

    private void OnRemoveHeldNo(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is { } row) row.Confirm = false;
    }

    private async void OnRemoveHeldYes(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        HeldList.IsEnabled = NewestPanel.IsEnabled = false;
        IReadOnlyList<FileResult>? removed;
        try { removed = await Locked(HoldStop, (progress, stop) => App.State.Holding.Remove([row.Batch], progress, stop), Working(row.Batch.Files.Count), say => HoldingResult.Text = say); }
        finally { HeldList.IsEnabled = NewestPanel.IsEnabled = true; }
        if (removed is null) return;
        HoldingResult.Text = ResultLines.Said(Texts.Current, removed, Texts.Current.RemovedResult) + (App.State.Holding.ListSaved ? "" : Texts.Current.ListNotSaved) + ReserveNote();
        App.State.NotifyHolding();
    }

    private async void OnShowLog(object sender, RoutedEventArgs e)
    {
        var t = Texts.Current;
        var show = LogView.Visibility != Visibility.Visible;
        ShowOther(show ? LogView : null);
        LogText.Text = show ? t.LogReading : "";
        LogStays.Text = t.LogStays; // what stays on the PC is said where the log is shown (helper review 0.13 c, 7)
        LogCopied.Visibility = Visibility.Collapsed;
        if (!show) return;
        // Read off the window's thread: the log can be many megabytes (review S-04). Hidden again meanwhile: nothing is shown.
        var text = await Task.Run(() => App.State.LogSummary(t));
        if (LogView.Visibility == Visibility.Visible) LogText.Text = text;
    }

    /// <summary>The same lines as shown, newest first, hidden like the diagnostic copy.</summary>
    private async void OnCopyLog(object sender, RoutedEventArgs e)
    {
        var text = await Task.Run(() => AppState.Hidden(App.State.LogSummary(Texts.Current)));
        try
        {
            Clipboard.SetText(text); // like the diagnostic copy (review X-05)
            LogCopied.Text = Texts.Current.LogCopied;
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            LogCopied.Text = Texts.Current.ClipboardBusy; // never silent; the button can be pressed again
        }
        LogCopied.Visibility = Visibility.Visible;
    }
}
