using System.Windows;
using System.Windows.Controls;
using Cetox.Core;

namespace Cetox.App.Pages;

public partial class AboutPage : UserControl
{
    private bool _filling;

    public AboutPage()
    {
        InitializeComponent();
        var t = Texts.Current;
        Heading.Text = t.AboutHeading;
        AboutText.Text = t.AboutText;
        Version.Text = t.VersionLine(AppState.AppVersion);
        UpdatesHeading.Text = t.UpdatesHeading;
        AutoCheck.Content = t.AutoCheck;
        CheckButton.Content = t.CheckForUpdates;
        _filling = true;
        AutoCheck.IsChecked = App.State.Settings.Load().CheckForUpdatesAtStart == true;
        _filling = false;
        if (Updater.Repository is null)
        {
            AutoCheck.IsEnabled = false;
            CheckButton.IsEnabled = false;
            Result.Text = t.NoUpdateSource;
        }
    }

    private void OnAutoChanged(object sender, RoutedEventArgs e)
    {
        if (_filling) return;
        var store = App.State.Settings;
        var settings = store.Load();
        settings.CheckForUpdatesAtStart = AutoCheck.IsChecked == true;
        if (!store.Save(settings)) Result.Text = Texts.Current.SettingsNotSaved; // never fail silently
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
        var t = Texts.Current;
        Result.Text = check.State switch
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
