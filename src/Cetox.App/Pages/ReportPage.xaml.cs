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
        SelfTestButton.Content = t.RunSelfTest;
        AutomationProperties.SetName(Text, t.ReportHeading);
    }

    public void Refresh()
    {
        Text.Text = App.State.BuildReport();
        Notice.Text = "";
    }

    private void OnCopy(object sender, RoutedEventArgs e) => Copy(Text.Text);

    private async void OnSelfTest(object sender, RoutedEventArgs e)
    {
        SelfTestButton.IsEnabled = false;
        try
        {
            var results = await SelfTest.RunAsync(App.State.Settings.Folder);
            Text.Text = SelfTest.Format(Texts.Current, AppState.AppVersion, results);
            Copy(Text.Text);
        }
        finally
        {
            SelfTestButton.IsEnabled = true;
        }
    }

    private void Copy(string text)
    {
        try
        {
            Clipboard.SetText(text);
            Notice.Text = Texts.Current.CopiedNotice;
        }
        catch (COMException)
        {
            Notice.Text = Texts.Current.ClipboardBusy; // never fail silently
        }
    }
}
