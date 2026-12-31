using System.Windows;
using System.Windows.Controls;
using Cetox.Core;
using Cetox.Core.Updates;

namespace Cetox.App.Pages;

public partial class AboutPage : UserControl
{
    private bool _filling;

    public AboutPage()
    {
        InitializeComponent();
        var t = Texts.Current;
        ProductName.Text = t.AppTitle;
        Tagline.Text = t.AboutTagline;
        // The page's level-1 heading: screen readers hear the page name, like on every other page (review 0.4, finding 7).
        System.Windows.Automation.AutomationProperties.SetName(ProductName, t.AboutHeading);
        AboutText.Text = t.AboutText;
        LooksOnly.Text = t.LooksOnly;
        DiagnosticsHeading.Text = t.DiagnosticsHeading;
        DiagnosticsNote.Text = t.DiagnosticsNote;
        CopyDiagnosticsButton.Content = t.CopyDiagnostics;
        ReportButton.Content = t.ReportOnGitHub;
        GitHubPublic.Text = t.GitHubPublic;
        WebsiteButton.Content = t.Website;
        ReleaseNotesButton.Content = t.ReleaseNotes;
        LicencesButton.Content = t.Licences;
        Version.Text = t.VersionLine(AppState.AppVersion);
        IntroTitle.Text = t.IntroTitle;
        IntroSteps.Text = t.IntroSteps;
        UpdatesHeading.Text = t.UpdatesHeading;
        AutoCheck.Content = t.AutoCheck;
        CheckButton.Content = t.CheckForUpdates;
        WarningsHeading.Text = t.WarningsHeading;
        WarnLevelLabel.Text = t.WarnLevelLabel;
        SignInCheckBox.Content = t.CheckAtSignIn;
        SignInNote.Text = t.CheckAtSignInNote;
        System.Windows.Automation.AutomationProperties.SetName(WarnLevel, t.WarnLevelLabel);
        _filling = true;
        AutoCheck.IsChecked = App.State.Settings.Load().CheckForUpdatesAtStart == true;
        foreach (var p in Cetox.Core.Watch.SpaceWarning.Choices) WarnLevel.Items.Add(new ComboBoxItem { Content = t.WarnLevelChoice(p), Tag = p });
        WarnLevel.SelectedIndex = Array.IndexOf(Cetox.Core.Watch.SpaceWarning.Choices, App.State.WarnPercent);
        SignInCheckBox.IsChecked = Cetox.Windows.SignInCheck.IsOn();
        HoldingHeading.Text = t.HoldingHeading;
        HoldingDaysLabel.Text = t.HoldingDaysLabel;
        System.Windows.Automation.AutomationProperties.SetName(HoldingDays, t.HoldingDaysLabel);
        foreach (var d in DayChoices) HoldingDays.Items.Add(new ComboBoxItem { Content = t.HoldingDaysChoice(d), Tag = d });
        HoldingDays.SelectedIndex = Math.Max(0, Array.IndexOf(DayChoices, App.State.HoldingDays));
        _filling = false;
        // Read again when the page opens and when the window comes to the front.
        IsVisibleChanged += (_, _) => { if (IsVisible) ReadSignInCheck(); };
        Loaded += (_, _) =>
        {
            if (_window is not null || Window.GetWindow(this) is not { } window) return;
            _window = window;
            window.Activated += (_, _) => { if (IsVisible) ReadSignInCheck(); };
        };
        if (Updater.Repository is null)
        {
            AutoCheck.IsEnabled = false;
            CheckButton.IsEnabled = false;
            Result.Text = t.NoUpdateSource;
        }
    }

    /// <summary>The box as Windows has the check now: it can be turned off in Task Manager while Cetox is open (SPC-06).</summary>
    private void ReadSignInCheck()
    {
        _filling = true;
        SignInCheckBox.IsChecked = Cetox.Windows.SignInCheck.IsOn();
        _filling = false;
    }

    private static readonly int[] DayChoices = [1, 3, 7, 14, 30, 90];

    private Window? _window;

    private void OnReportOnGitHub(object sender, RoutedEventArgs e) =>
        DiagnosticsResult.Text = Links.Open(ProjectLinks.NewIssue(Updater.Repository)) ? Texts.Current.GitHubOpened : Texts.Current.NoProjectLink;

    private void OnWebsite(object sender, RoutedEventArgs e)
    {
        if (!Links.Open(ProjectLinks.Website(Updater.Repository))) Result.Text = Texts.Current.NoProjectLink;
    }

    private void OnReleaseNotes(object sender, RoutedEventArgs e)
    {
        if (!Links.Open(ProjectLinks.Releases(Updater.Repository))) Result.Text = Texts.Current.NoProjectLink;
    }

    /// <summary>The licences of the free libraries inside Cetox (review X-11): the text file made by the build.</summary>
    private void OnLicences(object sender, RoutedEventArgs e)
    {
        if (!Links.OpenOwnText("THIRD-PARTY-NOTICES.txt")) Result.Text = Texts.Current.LicencesMissing;
    }

    /// <summary>Copies the diagnostic log with paths, the user and the PC hidden (inbox 50). Nothing leaves the PC
    /// without this click; the user pastes it where they choose.</summary>
    private void OnCopyDiagnostics(object sender, RoutedEventArgs e)
    {
        var t = Texts.Current;
        var text = AppState.DiagnosticCopy();
        if (text.Length == 0)
        {
            DiagnosticsResult.Text = t.DiagnosticsEmpty;
            return;
        }
        try
        {
            Clipboard.SetText(t.DiagnosticsCopyTitle(AppState.AppVersion) + Environment.NewLine + text);
            DiagnosticsResult.Text = t.DiagnosticsCopied(text.Split('\n').Length - 1);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            DiagnosticsResult.Text = t.ClipboardBusy; // never fail silently
        }
    }

    private void OnHoldingDays(object sender, SelectionChangedEventArgs e)
    {
        if (_filling || HoldingDays.SelectedItem is not ComboBoxItem { Tag: int days }) return;
        var store = App.State.Settings;
        var settings = store.Load();
        settings.HoldingDays = days;
        HoldingResult.Text = store.Save(settings) ? "" : Texts.Current.SettingsNotSaved; // never fail silently
        App.State.NotifyHolding();
    }

    private void OnAutoChanged(object sender, RoutedEventArgs e)
    {
        if (_filling) return;
        var store = App.State.Settings;
        var settings = store.Load();
        settings.CheckForUpdatesAtStart = AutoCheck.IsChecked == true;
        if (!store.Save(settings)) Result.Text = Texts.Current.SettingsNotSaved; // never fail silently
    }

    private void OnWarnLevel(object sender, SelectionChangedEventArgs e)
    {
        if (_filling || WarnLevel.SelectedItem is not ComboBoxItem { Tag: int percent }) return;
        var store = App.State.Settings;
        var settings = store.Load();
        settings.WarnBelowPercent = percent;
        WarningsResult.Text = store.Save(settings) ? "" : Texts.Current.SettingsNotSaved;
        App.State.NotifyWarnLevel();
    }

    /// <summary>Adds or removes the sign-in check (one value in this user's startup list).</summary>
    private void OnSignInCheck(object sender, RoutedEventArgs e)
    {
        if (_filling) return;
        var on = SignInCheckBox.IsChecked == true;
        if (Environment.ProcessPath is not { } exe || !Cetox.Windows.SignInCheck.Set(on, exe))
        {
            WarningsResult.Text = Texts.Current.SettingsNotSaved;
            ReadSignInCheck();
            return;
        }
        WarningsResult.Text = "";
        if (on) // turned on again: an earlier "Remind me in 7 days" no longer keeps it quiet
        {
            var settings = App.State.Settings.Load();
            if (settings.SignInQuietUntil is not null)
            {
                settings.SignInQuietUntil = null;
                if (!App.State.Settings.Save(settings)) WarningsResult.Text = Texts.Current.SettingsNotSaved;
            }
        }
        App.State.StartupRead = null; // the startup list shows the new entry next time
    }

    private async void OnCheck(object sender, RoutedEventArgs e)
    {
        CheckButton.IsEnabled = false;
        Result.Text = Texts.Current.Checking;
        try
        {
            if (Window.GetWindow(this) is MainWindow main) await main.CheckForUpdateAsync(quietWhenNone: false);
        }
        finally
        {
            CheckButton.IsEnabled = true;
        }
    }

    public void ShowCheckResult(UpdateCheck check)
    {
        Result.Text = Said(check);
    }

    /// <summary>The answer in words, for this page and for the banner after the first start's "Yes".</summary>
    public static string Said(UpdateCheck check)
    {
        var t = Texts.Current;
        return check.State switch
        {
            UpdateState.UpToDate => t.UpToDate,
            UpdateState.Available => t.UpdateAvailable(check.Version ?? t.Unknown),
            UpdateState.NotInstalled => t.NotInstalled,
            UpdateState.NoSource => t.NoUpdateSource,
            UpdateState.Failed => t.UpdateFailed(check.Error ?? t.Unknown),
            _ => "",
        };
    }
}
