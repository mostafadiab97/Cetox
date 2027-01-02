using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using Cetox.Core;
using Cetox.Windows;

namespace Cetox.App;

public partial class MainWindow : Window
{
    private bool _bannerAsksFirstRun;

    public MainWindow()
    {
        InitializeComponent();
        Glass.Attach(this, forcedSolid: App.ForcedSolid);
        TitleIcon.Attach(this);
        // Small screens (a laptop at 125 %, the 1024x768 CI runner): never open larger than the free screen area.
        var area = SystemParameters.WorkArea;
        MinWidth = Math.Min(MinWidth, area.Width);
        MinHeight = Math.Min(MinHeight, area.Height);
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        WindowPlacing.Attach(this);
        var t = Texts.Current;
        Title = $"{t.AppTitle} {AppState.AppVersion}";
        Nav.Tag = t.AppTitle;
        NavHeader(TabOverview, "IconHome", t.NavOverview);
        NavHeader(TabSpace, "IconDisk", t.NavSpace);
        NavHeader(TabCleanup, "IconClean", t.NavCleanup);
        NavHeader(TabStartup, "IconPower", t.NavStartup);
        NavHeader(TabRunning, "IconPulse", t.NavRunning);
        NavHeader(TabWindows, "IconSliders", t.NavWindows);
        NavHeader(TabStatus, "IconShield", t.NavStatus);
        NavHeader(TabReport, "IconReport", t.NavReport);
        NavHeader(TabAbout, "IconInfo", t.NavAbout);
        HelpButton.Content = t.HelpButton;
        Overview.ScanRequested += OpenSpaceAndScan;
        Overview.CleanRequested += OpenCleanupAndLook;
        Space.CleanRequested += OpenCleanupAndLook;
        Overview.OpenRequested += target => Nav.SelectedItem = target switch
        {
            Cetox.Core.Overview.FindingTarget.Startup => TabStartup,
            Cetox.Core.Overview.FindingTarget.Running => TabRunning,
            Cetox.Core.Overview.FindingTarget.Status => TabStatus,
            Cetox.Core.Overview.FindingTarget.Cleanup => TabCleanup,
            _ => TabSpace,
        };
        Nav.SelectionChanged += OnTabChanged;
        App.State.StartNotice += ShowStartNotice;
        PreviewKeyDown += OnAgainKey;
        KeyDown += (_, e) => // not handled by anything that has the focus (inbox 157)
        {
            if (e.Key == System.Windows.Input.Key.Escape && !e.IsRepeat && !HelpPopup.IsOpen && Nav.SelectedItem == TabCleanup) Cleanup.OnEscape(e);
        };
        Loaded += (_, _) => LiveRegions.Watch(this); // results are read out by screen readers (inbox 67)
        Loaded += async (_, _) => await OnLoadedAsync();
    }

    /// <summary>Menu entry: an outline icon and the page name. The icon follows the entry's text colour, so it
    /// takes the accent colour on the selected entry. The name is also given to screen readers.</summary>
    private void NavHeader(TabItem tab, string iconKey, string text)
    {
        var icon = new Path { Style = (Style)FindResource("IconStyle"), Data = (Geometry)FindResource(iconKey), Margin = new Thickness(0, 0, 12, 0) };
        icon.SetBinding(Shape.StrokeProperty, new Binding(nameof(TabItem.Foreground)) { Source = tab });
        var label = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
        tab.Header = new StackPanel { Orientation = Orientation.Horizontal, Children = { icon, label } };
        AutomationProperties.SetName(tab, text);
    }

    /// <summary>The button of the open page that looks, scans or refreshes; null on pages without one.</summary>
    private Button? AgainButton =>
        Nav.SelectedItem == TabOverview ? Overview.LookAgainButton
        : Nav.SelectedItem == TabSpace ? Space.ScanButton
        : Nav.SelectedItem == TabCleanup ? Cleanup.LookButton
        : Nav.SelectedItem == TabRunning ? Running.RefreshButton
        : Nav.SelectedItem == TabStatus ? Status.RefreshButton
        : null;

    /// <summary>F5 presses that button (WND-11), only while the user could: it is on screen and on.</summary>
    private void OnAgainKey(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.F5) return;
        e.Handled = true;
        if (e.IsRepeat || HelpPopup.IsOpen || AgainButton is not { IsVisible: true, IsEnabled: true } button) return;
        ((System.Windows.Automation.Provider.IInvokeProvider)new System.Windows.Automation.Peers.ButtonAutomationPeer(button)).Invoke();
    }

    public void OpenSpaceAndScan(string folder)
    {
        Nav.SelectedItem = TabSpace;
        Space.StartScan(folder);
    }

    private void OnTabChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.Source != Nav) return;
        if (Nav.SelectedItem == TabStartup) Startup.LoadOnce();
        else if (Nav.SelectedItem == TabRunning) Running.LoadOnce();
        else if (Nav.SelectedItem == TabWindows) WindowsSettings.LoadOnce();
        else if (Nav.SelectedItem == TabStatus) Status.LoadOnce();
        else if (Nav.SelectedItem == TabReport) Report.Refresh();
    }

    /// <summary>Lines the start found worth saying, one under the other; they stay until the user read them.</summary>
    private void ShowStartNotice(IReadOnlyList<string> lines, bool aboutCleaning)
    {
        var t = Texts.Current;
        StartNotice.Text = string.Join(Environment.NewLine, lines.Prepend(StartNotice.Text).Where(l => l.Length > 0));
        StartNoticeClean.Content = t.StartNoticeClean;
        StartNoticeClose.Content = t.StartNoticeClose;
        if (aboutCleaning) StartNoticeClean.Visibility = Visibility.Visible;
        StartNoticeBanner.Visibility = Visibility.Visible;
    }

    private void OnStartNoticeClean(object sender, RoutedEventArgs e)
    {
        Nav.SelectedItem = TabCleanup;
        CloseStartNotice();
    }

    private void OnStartNoticeClose(object sender, RoutedEventArgs e) => CloseStartNotice();

    private void CloseStartNotice()
    {
        StartNoticeBanner.Visibility = StartNoticeClean.Visibility = Visibility.Collapsed;
        StartNotice.Text = "";
    }

    private string _crashDetails = "";
    private DateTimeOffset _crashWhen;

    private void ShowUnseenCrash()
    {
        if (CrashLog.ForCurrentUser().TakeUnseen() is not { } crash) return;
        var t = Texts.Current;
        _crashDetails = crash.Details;
        _crashWhen = crash.When;
        CrashText.Text = t.CrashNotice(crash.When) + " " + t.GitHubPublic;
        CrashCopy.Content = t.CrashCopy;
        CrashReport.Content = t.ReportOnGitHub;
        CrashDismiss.Content = t.CrashDismiss;
        CrashBanner.Visibility = Visibility.Visible;
    }

    private void OnCrashCopy(object sender, RoutedEventArgs e)
    {
        try
        {
            // Hidden the same way as the diagnostic copy (D-063; review X-05).
            Clipboard.SetText(AppState.Hidden(_crashDetails.Length > 0 ? _crashDetails : CrashText.Text));
            // Set, not appended again; the "GitHub is public" line stays, since pasting comes next (item 60).
            CrashText.Text = Texts.Current.CrashNotice(_crashWhen) + " " + Texts.Current.CrashCopied + " " + Texts.Current.GitHubPublic;
        }
        catch (System.Runtime.InteropServices.ExternalException) { } // the clipboard is busy: the button can be pressed again
    }

    /// <summary>Review F-05: a full drive leads to Clean up, with Look started (it only measures).</summary>
    private async void OpenCleanupAndLook()
    {
        Nav.SelectedItem = TabCleanup;
        // A review or a cleaning in progress is left as it is: only the page is shown (helper review 0.13, 8).
        if (Cleanup.InReview || App.State.Busy > 0) return;
        await Cleanup.LookAsync();
    }

    /// <summary>Q61 A: opened by the sign-in check, Cetox says why and offers to keep quiet for 7 days.</summary>
    private void ShowSignInNotice()
    {
        if (App.State.SignInDrive is not { FreeBytes: { } free, TotalBytes: { } total } drive) return;
        var t = Texts.Current;
        SignInText.Text = t.SignInOpened(drive.Name, SizeFormat.Bytes(free), SizeFormat.Bytes(total));
        SignInClean.Content = t.SeeWhatCanBeCleaned;
        SignInLater.Content = t.RemindLater;
        SignInClose.Content = t.HelpClose;
        SignInBanner.Visibility = Visibility.Visible;
    }

    private void OnSignInClean(object sender, RoutedEventArgs e)
    {
        SignInBanner.Visibility = Visibility.Collapsed;
        OpenCleanupAndLook();
    }

    private void OnSignInLater(object sender, RoutedEventArgs e)
    {
        var until = DateTimeOffset.Now.AddDays(Cetox.Core.Watch.SpaceWarning.QuietDays);
        var settings = App.State.Settings.Load();
        settings.SignInQuietUntil = until;
        if (!App.State.Settings.Save(settings))
        {
            SignInText.Text = Texts.Current.SettingsNotSaved; // never fail silently
            return;
        }
        SignInText.Text = Texts.Current.RemindLaterDone(until);
        SignInClose.Focus();
        SignInLater.Visibility = Visibility.Collapsed;
    }

    private void OnSignInClose(object sender, RoutedEventArgs e) => SignInBanner.Visibility = Visibility.Collapsed;

    private void OnCrashDismiss(object sender, RoutedEventArgs e) => CrashBanner.Visibility = Visibility.Collapsed;

    /// <summary>Review F-09: the short help of the page in view (Texts.HelpFor, keyed by the tab's name).</summary>
    private void OnHelp(object sender, RoutedEventArgs e)
    {
        var t = Texts.Current;
        var page = Nav.SelectedItem is TabItem tab ? tab.Name.Replace("Tab", "", StringComparison.Ordinal) : "Overview";
        HelpHeading.Text = Nav.SelectedItem is TabItem shown ? AutomationProperties.GetName(shown) : t.HelpButton;
        HelpText.Text = t.HelpFor(page) + (AgainButton?.Content is string again ? " " + t.HelpAgainKey(again) : "");
        HelpClose.Content = t.HelpClose;
        HelpPopup.IsOpen = true;
        HelpClose.Focus();
    }

    private void OnHelpKey(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Escape) return;
        e.Handled = true;
        OnHelpClose(sender, e);
    }

    private void OnHelpClose(object sender, RoutedEventArgs e)
    {
        HelpPopup.IsOpen = false;
        HelpButton.Focus();
    }

    private void OnCrashReport(object sender, RoutedEventArgs e)
    {
        if (!Links.Open(Cetox.Core.Updates.ProjectLinks.NewIssue(Updater.Repository)))
            CrashText.Text = Texts.Current.CrashNotice(_crashWhen) + " " + Texts.Current.NoProjectLink;
    }

    private async Task OnLoadedAsync()
    {
        if (TestOffer is { } offer)
        {
            ShowOffer(offer);
            return;
        }
        if (ExamplePc.Active)
        {
            // Website pictures: a small "Example PC" label, no question at start; F12 saves the window as a picture.
            ExampleLabel.Text = Texts.Current.ExamplePcLabel;
            ExampleLabel.Visibility = Visibility.Visible;
            PreviewKeyDown += (_, e) =>
            {
                if (e.Key != System.Windows.Input.Key.F12) return;
                e.Handled = true;
                SaveExampleShot();
            };
            return;
        }
        ShowUnseenCrash();
        ShowSignInNotice();
        var settings = App.State.Settings.Load();
        if (App.State.Settings.PutAside)
        {
            App.State.Settings.PutAside = false; // said once
            ShowStartNotice([Texts.Current.SettingsPutAside], aboutCleaning: false);
        }
        if (Updater.Repository is null) return;
        if (settings.CheckForUpdatesAtStart is null)
        {
            ShowBanner(Texts.Current.FirstRunQuestion, Texts.Current.Yes, Texts.Current.No, firstRun: true);
            return;
        }
        if (settings.CheckForUpdatesAtStart == true) await CheckForUpdateAsync(quietWhenNone: true);
    }

    /// <summary>
    /// The window as a 1280 × 800 picture (website pictures, D-055): the window's content laid out at that size and
    /// drawn into a picture, whatever the screen size (the CI runner's screen is smaller). Only for the Example PC, only
    /// into the folder named by CETOX_EXAMPLE_SHOTS, named after the page: website-&lt;page&gt;.png.
    /// </summary>
    private void SaveExampleShot()
    {
        if (!ExamplePc.Active || Environment.GetEnvironmentVariable("CETOX_EXAMPLE_SHOTS") is not { Length: > 0 } folder) return;
        if (Content is not FrameworkElement root) return;
        System.IO.Directory.CreateDirectory(folder); // before anything is written into it
        System.IO.File.WriteAllText(System.IO.Path.Join(folder, "website-key.txt"), DateTime.Now.ToString("O")); // F12 arrived (screen test)
        System.Windows.Input.Keyboard.ClearFocus(); // no focus ring in a website picture (it is drawn for the window's own size)
        var page = Nav.SelectedItem == TabCleanup ? (Cleanup.InReview ? "review" : "cleanup") : Nav.SelectedItem == TabAbout ? "about"
            : Nav.SelectedItem == TabStartup ? "startup" : "overview";
        const int width = 1280, height = 800;
        var (oldWidth, oldHeight) = (root.Width, root.Height);
        try
        {
            root.Width = width;
            root.Height = height;
            // Laid out here at the picture's size and drawn at once, before the window lays it out again at its own size
            // (a full layout pass would clip it to the smaller screen).
            root.Measure(new Size(width, height));
            root.Arrange(new Rect(0, 0, width, height));
            if (page == "cleanup") // the side panel follows the page's size, which this layout does not tell it either
            {
                Cleanup.FitSide(Cleanup.ActualWidth);
                foreach (var part in Descendants(Cleanup).OfType<UIElement>()) { part.InvalidateMeasure(); part.InvalidateArrange(); }
                for (DependencyObject? up = Cleanup; up is not null; up = up == root ? null : VisualTreeHelper.GetParent(up))
                    if (up is UIElement e) { e.InvalidateMeasure(); e.InvalidateArrange(); }
                root.Measure(new Size(width, height));
                root.Arrange(new Rect(0, 0, width, height));
            }
            // A bar sets its filled part when its track changes size, which a layout outside the window does not tell it
            // (inbox 68: 12 GB free of 237 GB was drawn half full). Each bar is told again, then laid out once more.
            // The fill is set the way the bar itself sets it (share of the track's width); its value is never touched.
            var bars = Descendants(root).OfType<System.Windows.Controls.ProgressBar>().ToList();
            foreach (var bar in bars)
                if (!bar.IsIndeterminate && bar.Template?.FindName("PART_Track", bar) is FrameworkElement track
                    && bar.Template.FindName("PART_Indicator", bar) is FrameworkElement fill && bar.Maximum > bar.Minimum)
                {
                    fill.Width = Math.Max(0, (bar.Value - bar.Minimum) / (bar.Maximum - bar.Minimum)) * track.ActualWidth;
                    // Mark the way up to the root, so the layout below (outside the window's own pass) reaches the fill.
                    for (DependencyObject? up = fill; up is not null && up != root; up = VisualTreeHelper.GetParent(up))
                        if (up is UIElement e) { e.InvalidateMeasure(); e.InvalidateArrange(); }
                    root.InvalidateMeasure();
                    root.InvalidateArrange();
                }
            root.Measure(new Size(width, height));
            root.Arrange(new Rect(0, 0, width, height));
            var wrong = bars.Where(b => b.IsVisible && BarOff(b)).Select(b => System.Windows.Automation.AutomationProperties.GetName(b)).ToList();
            if (wrong.Count > 0) // checked by the screen test: a picture with a wrong bar never goes to the website unseen
                System.IO.File.WriteAllLines(System.IO.Path.Join(folder, $"website-{page}.bars-wrong.txt"), wrong.Select(n => n.Length > 0 ? n : "(bar)"));
            var drawing = new DrawingVisual();
            using (var dc = drawing.RenderOpen())
            {
                dc.DrawRectangle(TryFindResource("BackdropBase") as Brush ?? Background, null, new Rect(0, 0, width, height));
                dc.DrawRectangle(new VisualBrush(root) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top },
                    null, new Rect(0, 0, width, height));
            }
            var picture = new System.Windows.Media.Imaging.RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            picture.Render(drawing);
            var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
            png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(picture));
            System.IO.Directory.CreateDirectory(folder);
            using var file = System.IO.File.Create(System.IO.Path.Join(folder, $"website-{page}.png"));
            png.Save(file);
        }
        catch (Exception ex) // a picture that failed says why, for the screen test (never silently)
        {
            Cetox.Core.Diagnostics.Diag.Problem("pictures", "website picture failed", ex);
            System.IO.File.WriteAllText(System.IO.Path.Join(folder, $"website-{page}.error.txt"), ex.ToString());
        }
        finally
        {
            root.Width = oldWidth;
            root.Height = oldHeight;
            root.InvalidateMeasure();
            root.UpdateLayout();
            Cleanup.FitSide(Cleanup.ActualWidth);
        }
    }

    /// <summary>The filled part of a bar differs from its value by more than 2 pixels.</summary>
    private static bool BarOff(System.Windows.Controls.ProgressBar bar)
    {
        if (bar.Template?.FindName("PART_Track", bar) is not FrameworkElement track
            || bar.Template.FindName("PART_Indicator", bar) is not FrameworkElement fill || track.ActualWidth <= 0) return false;
        var share = bar.Maximum > bar.Minimum ? (bar.Value - bar.Minimum) / (bar.Maximum - bar.Minimum) : 0;
        return Math.Abs(fill.ActualWidth - track.ActualWidth * share) > 2;
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var d in Descendants(child)) yield return d;
        }
    }

    /// <param name="inBanner">After the first start's "Yes": the banner says that it is checking, and the answer.</param>
    public async Task CheckForUpdateAsync(bool quietWhenNone, bool inBanner = false)
    {
        if (inBanner)
        {
            ShowBanner(Texts.Current.Checking, "", Texts.Current.HelpClose, firstRun: false);
            BannerYes.Visibility = Visibility.Collapsed;
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var check = await App.State.Updater.CheckAsync();
        Cetox.Core.Diagnostics.Diag.Info("update", $"the check took {watch.Elapsed.TotalSeconds:0.0} s");
        if (inBanner && check.State != UpdateState.Available) BannerText.Text = Pages.AboutPage.Said(check); // closed meanwhile: stays closed
        Cetox.Core.Diagnostics.Diag.Info("update", $"check: {check.State}" + (check.Version is { } v ? " " + v : ""));
        if (!quietWhenNone || check.State == UpdateState.Available) About.ShowCheckResult(check);
        ShowOffer(check);
    }

    /// <summary>Screen tests only (CETOX_UI_TEST=1 with "--test-update version notes-file"): a made-up offer, so the
    /// banner can be measured and photographed. Nothing is downloaded; "Update and restart" only closes the banner.</summary>
    public static UpdateCheck? TestOffer { get; set; }

    private void ShowOffer(UpdateCheck check)
    {
        if (check.State != UpdateState.Available) return;
        var t = Texts.Current;
        var notes = t.UpdateNotesHeading(check.Version!) + Environment.NewLine + (check.Notes ?? t.UpdateNoNotes);
        _offer = check;
        _offerNotes = notes;
        if (check.NotNewer) // an older (or the same) version: its own question, never the highlighted button (D-048)
            ShowBanner(t.UpdateOlder(check.Version!, AppState.AppVersion), t.UpdateInstallOlder, t.Later, firstRun: false, notes, older: true);
        else
            ShowBanner(t.UpdateAvailable(check.Version!), t.UpdateNow, t.Later, firstRun: false, notes);
    }

    private bool _bannerOffersOlder;
    private UpdateCheck? _offer;
    private string? _offerNotes;

    private void ShowBanner(string text, string yes, string no, bool firstRun, string? notes = null, bool older = false)
    {
        _bannerAsksFirstRun = firstRun;
        _bannerOffersOlder = older;
        BannerText.Text = text;
        BannerYes.Content = yes;
        BannerYes.Visibility = Visibility.Visible;
        BannerNo.Content = no;
        BannerYes.Style = (Style)FindResource(older ? "SecondaryButton" : "PrimaryButton");
        BannerNotes.Text = notes ?? "";
        BannerNotesFrame.Visibility = Visibility.Collapsed; // opened by "What's new"
        BannerWhatsNew.Content = Texts.Current.WhatsNew;
        // The box is named, not read out whole as its name (Axe: at most 512 characters); the text inside is read.
        System.Windows.Automation.AutomationProperties.SetName(BannerNotesBox, Texts.Current.WhatsNew);
        BannerWhatsNew.Visibility = notes is null ? Visibility.Collapsed : Visibility.Visible;
        UpdateBanner.Visibility = Visibility.Visible;
    }

    /// <summary>"What's new": the notes in their small box, or closed again.</summary>
    private void OnBannerWhatsNew(object sender, RoutedEventArgs e)
    {
        var open = BannerNotesFrame.Visibility != Visibility.Visible;
        BannerNotesFrame.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        BannerWhatsNew.Content = open ? Texts.Current.HideWhatsNew : Texts.Current.WhatsNew;
    }

    private async void OnBannerYes(object sender, RoutedEventArgs e)
    {
        UpdateBanner.Visibility = Visibility.Collapsed;
        if (_bannerAsksFirstRun)
        {
            var saved = SaveChoice(true); // "could not be saved" stays in the banner
            await CheckForUpdateAsync(quietWhenNone: true, inBanner: saved);
            return;
        }
        var t = Texts.Current;
        // Never while files are being worked on, in this window or another (review D-01, R-03, F-11): the offer stays.
        if (App.State.Busy > 0 || !ActionLockFree())
        {
            Cetox.Core.Diagnostics.Diag.Info("update", "refused: a cleaning, restore or removal is running");
            ShowBanner(t.UpdateBusy, t.UpdateNow, t.Later, firstRun: false, _offerNotes, _bannerOffersOlder);
            return;
        }
        // The banner stays up while the package downloads, with its progress (review F-11).
        var version = _offer?.Version ?? "";
        UpdateBanner.Visibility = Visibility.Visible;
        BannerWhatsNew.Visibility = Visibility.Collapsed;
        BannerNotesFrame.Visibility = Visibility.Collapsed;
        BannerYes.IsEnabled = BannerNo.IsEnabled = false;
        BannerText.Text = t.UpdateDownloading(version, 0);
        var progress = new Progress<int>(p => BannerText.Text = t.UpdateDownloading(version, p));
        string? error;
        App.State.UpdateDownloading = true;
        try { error = await App.State.Updater.DownloadAndRestartAsync(olderConfirmed: _bannerOffersOlder, progress); }
        finally
        {
            App.State.UpdateDownloading = false;
            BannerYes.IsEnabled = BannerNo.IsEnabled = true;
        }
        if (error == t.UpdateBusy)
            ShowBanner(t.UpdateBusy, t.UpdateNow, t.Later, firstRun: false, _offerNotes, _bannerOffersOlder);
        else if (error is not null)
        {
            Cetox.Core.Diagnostics.Diag.Problem("update", "download or restart: " + error);
            // Said as what it is, with the button doing what it says (review F-07): "Try again" downloads again.
            ShowBanner(t.UpdateDownloadFailed(error), t.TryAgain, t.Later, firstRun: false, _offerNotes, _bannerOffersOlder);
        }
        else UpdateBanner.Visibility = Visibility.Collapsed; // a test offer: nothing to install
    }

    private static bool ActionLockFree()
    {
        using var probe = Cetox.Windows.ActionLock.TryTake();
        return probe is not null;
    }

    private void OnBannerNo(object sender, RoutedEventArgs e)
    {
        UpdateBanner.Visibility = Visibility.Collapsed;
        if (_bannerAsksFirstRun) SaveChoice(false);
    }

    private bool SaveChoice(bool check)
    {
        var store = App.State.Settings;
        var settings = store.Load();
        settings.CheckForUpdatesAtStart = check;
        if (store.Save(settings)) return true;
        ShowBanner(Texts.Current.SettingsNotSaved, Texts.Current.Yes, Texts.Current.No, firstRun: true); // never fail silently
        return false;
    }

    /// <summary>While Cetox works on files, the window stays open: the user presses Stop and waits for the result
    /// (review 0.5, finding 10). Windows itself can still end Cetox (shutdown); the next start sets things right.</summary>
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (App.State.Busy > 0 && !App.SessionEnds)
        {
            e.Cancel = true;
            MessageBox.Show(this, Texts.Current.CloseWhileWorking, Texts.Current.AppTitle, MessageBoxButton.OK, MessageBoxImage.Information);
        }
        base.OnClosing(e);
    }
}
