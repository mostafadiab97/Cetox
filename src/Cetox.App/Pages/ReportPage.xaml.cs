using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Cetox.Core;
using Cetox.Windows;

namespace Cetox.App.Pages;

public partial class ReportPage : UserControl
{
    public ReportPage()
    {
        InitializeComponent();
        var t = Texts.Current;
        Heading.Text = t.ReportHeading;
        Intro.Text = t.ReportIntro;
        CopyButton.Content = t.CopyReport;
        HideNames.Content = t.HideFileNames;
        SelfTestHeading.Text = t.SelfTestHeading;
        SelfTestButton.Content = t.RunSelfTest;
        CopySelfTestButton.Content = t.CopySelfTest;
        AutomationProperties.SetName(Text, t.ReportHeading);
        AutomationProperties.SetName(SelfTestText, t.SelfTestHeading);
    }

    public void Refresh()
    {
        Text.Text = App.State.BuildReport(HideNames.IsChecked == true);
        Notice.Text = "";
    }

    private void OnHideNames(object sender, RoutedEventArgs e) => Refresh();

    private void OnCopy(object sender, RoutedEventArgs e) => Notice.Text = Copy(Text.Text);

    private void OnCopySelfTest(object sender, RoutedEventArgs e) => SelfTestNotice.Text = Copy(SelfTestText.Text);

    private async void OnSelfTest(object sender, RoutedEventArgs e)
    {
        SelfTestButton.IsEnabled = false;
        SelfTestNotice.Text = "";
        try
        {
            var results = await SelfTest.RunAsync(App.State.Settings.Folder);
            SelfTestText.Text = SelfTest.Format(Texts.Current, AppState.AppVersion, results);
            SelfTestText.Visibility = Visibility.Visible;
            CopySelfTestButton.IsEnabled = true;
        }
        finally
        {
            SelfTestButton.IsEnabled = true;
        }
    }

    /// <summary>Puts the text on the clipboard and returns the notice to show next to the button.</summary>
    private static string Copy(string text)
    {
        try
        {
            Clipboard.SetText(text);
            return Texts.Current.CopiedNotice;
        }
        catch (COMException)
        {
            return Texts.Current.ClipboardBusy; // never fail silently
        }
    }
}
