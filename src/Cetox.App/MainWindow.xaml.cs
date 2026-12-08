using System.Windows;
using System.Windows.Controls;
using Cetox.Core;

namespace Cetox.App;

public partial class MainWindow : Window
{
    private bool _bannerAsksFirstRun;

    public MainWindow()
    {
        InitializeComponent();
        // Small screens (a laptop at 125 %, the 1024x768 CI runner): never open larger than the free screen area.
        var area = SystemParameters.WorkArea;
        MinWidth = Math.Min(MinWidth, area.Width);
        MinHeight = Math.Min(MinHeight, area.Height);
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        var t = Texts.Current;
        Title = $"{t.AppTitle} {AppState.AppVersion}";
        TabOverview.Header = t.NavOverview;
        TabSpace.Header = t.NavSpace;
        TabStartup.Header = t.NavStartup;
        TabRunning.Header = t.NavRunning;
        TabReport.Header = t.NavReport;
        TabAbout.Header = t.NavAbout;
        Overview.ScanRequested += OpenSpaceAndScan;
        Nav.SelectionChanged += OnTabChanged;
        Loaded += async (_, _) => await OnLoadedAsync();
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
        else if (Nav.SelectedItem == TabReport) Report.Refresh();
    }

    private async Task OnLoadedAsync()
    {
        var settings = App.State.Settings.Load();
        if (Updater.Repository is null) return;
        if (settings.CheckForUpdatesAtStart is null)
        {
            ShowBanner(Texts.Current.FirstRunQuestion, Texts.Current.Yes, Texts.Current.No, firstRun: true);
            return;
        }
        if (settings.CheckForUpdatesAtStart == true) await CheckForUpdateAsync(quietWhenNone: true);
    }

    public async Task CheckForUpdateAsync(bool quietWhenNone)
    {
        var check = await App.State.Updater.CheckAsync();
        if (!quietWhenNone || check.State == UpdateState.Available) About.ShowCheckResult(check);
        if (check.State == UpdateState.Available)
            ShowBanner(Texts.Current.UpdateAvailable(check.Version!), Texts.Current.UpdateNow, Texts.Current.Later, firstRun: false);
    }

    private void ShowBanner(string text, string yes, string no, bool firstRun)
    {
        _bannerAsksFirstRun = firstRun;
        BannerText.Text = text;
        BannerYes.Content = yes;
        BannerNo.Content = no;
        UpdateBanner.Visibility = Visibility.Visible;
    }

    private async void OnBannerYes(object sender, RoutedEventArgs e)
    {
        UpdateBanner.Visibility = Visibility.Collapsed;
        if (_bannerAsksFirstRun)
        {
            SaveChoice(true);
            await CheckForUpdateAsync(quietWhenNone: true);
            return;
        }
        if (await App.State.Updater.DownloadAndRestartAsync() is { } error)
            ShowBanner(Texts.Current.UpdateFailed(error), Texts.Current.CheckForUpdates, Texts.Current.Later, firstRun: false);
    }

    private void OnBannerNo(object sender, RoutedEventArgs e)
    {
        UpdateBanner.Visibility = Visibility.Collapsed;
        if (_bannerAsksFirstRun) SaveChoice(false);
    }

    private void SaveChoice(bool check)
    {
        var store = App.State.Settings;
        var settings = store.Load();
        settings.CheckForUpdatesAtStart = check;
        if (!store.Save(settings)) // never fail silently
            ShowBanner(Texts.Current.SettingsNotSaved, Texts.Current.Yes, Texts.Current.No, firstRun: true);
    }
}
