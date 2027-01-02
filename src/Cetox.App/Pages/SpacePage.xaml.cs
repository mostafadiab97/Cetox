using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Cetox.Core;
using Cetox.Core.Space;
using Cetox.Windows;
using Microsoft.Win32;

namespace Cetox.App.Pages;

public partial class SpacePage : UserControl
{
    /// <summary>Clean up, with Look started (review F-05).</summary>
    public event Action? CleanRequested;

    private void OnToCleanup(object sender, RoutedEventArgs e) => CleanRequested?.Invoke();

    private CancellationTokenSource? _cancel;

    public SpacePage()
    {
        InitializeComponent();
        App.ThemeChanged += () => { if (_historyRoot is { } root) ShowHistory(root); }; // a new colour mode rebuilds the rows that carry colours (inbox 11)
        var t = Texts.Current;
        Heading.Text = t.SpaceHeading;
        Intro.Text = t.SpaceIntro;
        ToCleanupText.Text = t.SpaceToCleanup;
        ToCleanup.Content = t.OpenCleanup;
        ChooseButton.Content = t.ChooseFolder;
        ScanButton.Content = t.Scan;
        StopButton.Content = t.Stop;
        TreeHeading.Text = t.FolderTreeHeading;
        FilesHeading.Text = t.BiggestFilesHeading;
        ViewList.Content = t.SpaceViewList;
        ViewMap.Content = t.SpaceViewMap;
        AutomationProperties.SetName(ViewGroup, t.SpaceView);
        Map.Opened += folder => Choose(folder.FullPath, () => { Files.SelectedItem = null; Unselect(); });
        ShowChosen(null);
        AutomationProperties.SetName(Target, t.ColumnFolder);
        AutomationProperties.SetName(Tree, t.FolderTreeHeading);
        AutomationProperties.SetName(Files, t.BiggestFilesHeading);
        foreach (var d in App.Pc.Drives()) Target.Items.Add(d.Name + "\\");
        if (Target.Items.Count > 0) Target.SelectedIndex = 0;
    }

    public void StartScan(string root)
    {
        if (!Target.Items.Contains(root)) Target.Items.Add(root);
        Target.SelectedItem = root;
        _ = ScanAsync(root);
    }

    private void OnChoose(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Multiselect = false };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) StartScan(dialog.FolderName);
    }

    private void OnScan(object sender, RoutedEventArgs e)
    {
        if (Target.SelectedItem is string root) _ = ScanAsync(root);
    }

    private void OnStop(object sender, RoutedEventArgs e)
    {
        if (_cancel is not { IsCancellationRequested: false } scan) return;
        scan.Cancel();
        StopButton.IsEnabled = false; // answers at once (inbox 102)
        StopButton.Content = Texts.Current.Stopping;
        Status.Text = Texts.Current.StoppingNote;
    }

    private async Task ScanAsync(string root)
    {
        var t = Texts.Current;
        // A new scan replaces a running one. Only the newest scan may touch the screen (review 0.1, finding 6).
        _cancel?.Cancel();
        var mine = new CancellationTokenSource();
        _cancel = mine;
        ScanButton.IsEnabled = false;
        StopButton.IsEnabled = true;
        StopButton.Content = t.Stop;
        Notes.Text = "";
        Tree.ItemsSource = null;
        Map.Show(null);
        Files.ItemsSource = null;
        var progress = new Progress<ScanProgress>(p => { if (_cancel == mine && !mine.IsCancellationRequested) Status.Text = t.ScanRunning(p.Files, SizeFormat.Bytes(p.Bytes)); });
        try
        {
            var result = await SpaceScanner.ScanAsync(root, progress, mine.Token);
            if (_cancel != mine) return;
            App.State.LastScan = result;
            Show(result);
            App.State.RecordScan(result);
            ShowHistory(result.Root.FullPath);
        }
        catch (Exception ex)
        {
            // Never fail silently: any error (a bad path, a full memory) ends on the status line, not in "Scanning…".
            if (_cancel == mine) Status.Text = t.ScanFailed(ex.Message);
        }
        finally
        {
            if (_cancel == mine)
            {
                ScanButton.IsEnabled = true;
                StopButton.IsEnabled = false;
                StopButton.Content = t.Stop;
                // Forget the finished scan before disposing it: the next "Scan" calls Cancel() on _cancel, and
                // cancelling a disposed token fails, which made a second scan impossible (owner, 0.1.0 test 3).
                _cancel = null;
            }
            mine.Dispose();
        }
    }

    /// <summary>Review U-02: the lists fill what the window shows under the top block (at least 320 px, then the page
    /// scrolls). A fixed height, not "as tall as the content", keeps the folder tree virtualised.</summary>
    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        var page = ((FrameworkElement)Lists.Parent).Margin;
        Lists.Height = Math.Max(Lists.MinHeight, Scroller.ViewportHeight - Top.ActualHeight - page.Top - page.Bottom);
    }

    private void Show(SpaceScanResult r)
    {
        var t = Texts.Current;
        Status.Text = r.Cancelled ? t.ScanStopped : t.ScanDoneSize(SizeFormat.Bytes(r.Root.Size), r.Root.FileCount, r.Root.FolderCount, r.Elapsed.TotalSeconds);
        var notes = new List<string>();
        if (r.UnreadableFolders > 0) notes.Add(t.UnreadableNote(r.UnreadableFolders));
        if (r.OddNames > 0) notes.Add(t.OddNamesNote(r.OddNames));
        if (r.Root.CloudOnlySize > 0) notes.Add(t.CloudOnlyNote(SizeFormat.Bytes(r.Root.CloudOnlySize)));
        notes.Add(t.HardlinkNote);
        Notes.Text = string.Join(Environment.NewLine, notes);

        var root = new FolderItem(r.Root);
        root.Describe(t);
        root.LoadChildren(t);
        // The top folder starts open, so its biggest subfolders show at once (the owner should not have to click first).
        root.IsExpanded = true;
        Tree.ItemsSource = new[] { root };
        Map.Show(r.Root);
        Files.ItemsSource = r.BiggestFiles.Select(f => new FileRow(
            f.Name, f.FolderPath, SizeFormat.Bytes(f.Size),
            f.LastWriteUtc.ToLocalTime().ToString("d MMM yyyy", Texts.EnglishFormat))).ToList();
    }

    private void OnExpanded(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is TreeViewItem { DataContext: FolderItem item }) item.LoadChildren(Texts.Current);
    }

    /// <summary>One day of the free-space chart.</summary>
    public sealed record HistoryBar(double Height, Brush Brush, string Spoken)
    {
        public override string ToString() => Spoken;
    }

    /// <summary>Free space of the scanned drive over 30 days, and what grew since the previous scan of this folder.</summary>
    private string? _historyRoot;

    private void ShowHistory(string root)
    {
        _historyRoot = root;
        var t = Texts.Current;
        var history = App.State.History;
        var drive = Path.GetPathRoot(root)?.TrimEnd('\\') ?? root;
        var days = history.Daily(drive, 30, DateTimeOffset.Now);
        HistoryHeading.Text = t.HistoryHeading(drive);
        HistoryEmpty.Text = Cetox.Core.Watch.HistoryText.Summary(t, days, DateOnly.FromDateTime(DateTime.Now));
        var most = days.Count == 0 ? 1 : Math.Max(1, days.Max(d => d.Total));
        var level = App.State.WarnPercent;
        HistoryBars.ItemsSource = days.Select(d => new HistoryBar(
            Math.Max(2, 70.0 * d.Free / most),
            (Brush)FindResource(100.0 * d.Free / Math.Max(1, d.Total) < level ? "Attention" : "BarFill"),
            t.HistoryBar(d.Day, SizeFormat.Bytes(d.Free)))).ToList();
        HistoryBars.Visibility = days.Count >= 2 ? Visibility.Visible : Visibility.Collapsed;
        AutomationProperties.SetName(HistoryBars, t.HistoryHeading(drive));

        if (history.LastTwo(root) is { } pair)
        {
            GrewHeading.Text = t.GrewHeading(pair.Before.Time.ToLocalTime());
            var grew = Cetox.Core.Watch.SpaceHistory.Grew(pair.Before, pair.After).Take(6).ToList();
            GrewText.Text = grew.Count == 0 ? t.GrewNothing
                : string.Join(Environment.NewLine, grew.Select(g => (g.AtLeast ? t.GrewAtLeast : t.GrewLine)(Path.Join(root, g.Path), SizeFormat.Bytes(g.Delta))));
        }
        else
        {
            // First scan of this folder: say so, instead of an empty box (seen in the 0.4 screenshots).
            GrewHeading.Text = t.GrewFirstHeading;
            GrewText.Text = t.GrewFirstScan;
        }
        HistoryRow.Visibility = Visibility.Visible;
    }

    /// <summary>List or map (MAP-02): the same folders, the same numbers. The button follows what the view on screen shows.</summary>
    private void OnView(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized) return;
        var map = ViewMap.IsChecked == true;
        Map.Visibility = map ? Visibility.Visible : Visibility.Collapsed;
        Tree.Visibility = map ? Visibility.Collapsed : Visibility.Visible;
        if (Files.SelectedItem is not null) return; // a chosen file stays chosen in both views
        if (map) ShowChosen(Map.Shown?.Parent is null ? null : Map.Shown.FullPath);
        else ShowChosen((Tree.SelectedItem as FolderItem)?.Node?.FullPath);
    }

    private void OnViewKey(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key is not (System.Windows.Input.Key.Left or System.Windows.Input.Key.Right or System.Windows.Input.Key.Up or System.Windows.Input.Key.Down)) return;
        var next = ViewMap.IsChecked == true ? ViewList : ViewMap;
        next.IsChecked = true;
        next.Focus();
        e.Handled = true;
    }

    /// <summary>The folder the button opens: of the row selected last, in the tree or in the biggest files (SPC-07).</summary>
    private string? _chosen;

    private void OnTreeSelected(object sender, RoutedPropertyChangedEventArgs<object> e) =>
        Choose(Tree.SelectedItem is FolderItem { Node: { } n } ? n.FullPath : null, () => Files.SelectedItem = null);

    private void OnFileSelected(object sender, SelectionChangedEventArgs e) =>
        Choose((Files.SelectedItem as FileRow)?.Folder, Unselect);

    private bool _choosing;

    /// <summary>One selection on the page: a row chosen in one list clears the other, so choosing the same row again counts too.</summary>
    private void Choose(string? folder, Action clearOther)
    {
        if (_choosing) return;
        _choosing = true;
        if (folder is not null) clearOther();
        _choosing = false;
        ShowChosen(folder);
    }

    private void Unselect()
    {
        if (Tree.SelectedItem is FolderItem item) item.IsSelected = false;
    }

    private void ShowChosen(string? folder)
    {
        _chosen = folder;
        OpenText.Text = folder is null ? Texts.Current.OpenFolder : Texts.Current.OpenFolderNamed(folder); // text, not content: "_" is no access key here
        OpenButton.IsEnabled = folder is not null;
        OpenButton.ToolTip = folder;
        AutomationProperties.SetName(OpenButton, OpenText.Text);
        AutomationProperties.SetHelpText(OpenButton, folder ?? "");
    }

    /// <summary>Opens the folder of the selected file or tree row in Explorer (the Shell opens it; Cetox starts no
    /// command window, L-01).</summary>
    private void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        if (_chosen is not { } folder) return;
        try
        {
            if (!FolderOpener.Open(folder)) Status.Text = Texts.Current.OpenFolderGone; // Explorer itself, never the bare path through the shell (review X-06)
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Status.Text = Texts.Current.OpenFolderFailed(ex.Message);
        }
    }
}
