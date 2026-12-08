using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using Cetox.Core;

namespace Cetox.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Fill();
    }

    private void Fill()
    {
        var t = Texts.Current;
        Title = $"{t.AppTitle} {App.AppVersion}";
        Heading.Text = t.SmokeHeading;
        Intro.Text = t.SmokeIntro;
        WindowsHeading.Text = t.WindowsHeading;
        DrivesHeading.Text = t.DrivesHeading;
        CopyButton.Content = t.CopyResults;
        CloseButton.Content = t.Close;
        AutomationProperties.SetName(DriveList, t.DrivesHeading);

        var w = WindowsProbe.ReadWindows();
        EditionLine.Text = $"{t.EditionLabel}: {WindowsNaming.FriendlyName(w.ProductName, w.Build) ?? t.Unknown}";
        VersionLine.Text = $"{t.VersionLabel}: {w.DisplayVersion ?? t.Unknown}";
        BuildLine.Text = $"{t.BuildLabel}: {WindowsNaming.FullBuild(w.Build, w.UpdateRevision) ?? t.Unknown}";
        DriveList.ItemsSource = WindowsProbe.ReadDrives().Select(d => $"{d.Name} {SmokeReport.DriveLine(t, d)}").ToList();
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(App.BuildReport());
            Notice.Text = Texts.Current.CopiedNotice;
        }
        catch (COMException)
        {
            // Another program holds the clipboard; trying again is enough. Say so: never fail silently.
            Notice.Text = Texts.Current.ClipboardBusy;
        }
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
