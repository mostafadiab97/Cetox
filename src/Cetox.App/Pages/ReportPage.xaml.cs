using System.IO;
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
        PdfButton.Content = t.SavePdf;
        HideNames.Content = t.HideFileNames;
        PcName.Content = t.IncludePcName; // off by default, every time (Q60 A)
        SelfTestHeading.Text = t.SelfTestHeading;
        SelfTestButton.Content = t.RunSelfTest;
        CopySelfTestButton.Content = t.CopySelfTest;
        AutomationProperties.SetName(Text, t.ReportHeading);
        AutomationProperties.SetName(SelfTestText, t.SelfTestHeading);
    }

    private Task? _collecting;

    /// <summary>Shows the report at once with what is known, reads what is missing (review F-10) and shows it again.</summary>
    public void Refresh()
    {
        Text.Text = App.State.BuildReport(HideNames.IsChecked == true, PcName.IsChecked == true);
        Notice.Text = "";
        if (_collecting is { IsCompleted: false }) return;
        _collecting = CollectAsync(); // reads only what is missing, and the action log again
    }

    private async Task CollectAsync()
    {
        CopyButton.IsEnabled = PdfButton.IsEnabled = false;
        Notice.Text = Texts.Current.ReportCollecting;
        try
        {
            await App.State.CollectForReportAsync();
            Text.Text = App.State.BuildReport(HideNames.IsChecked == true, PcName.IsChecked == true);
        }
        finally
        {
            CopyButton.IsEnabled = PdfButton.IsEnabled = true;
            if (Notice.Text == Texts.Current.ReportCollecting) Notice.Text = "";
        }
    }

    private void OnHideNames(object sender, RoutedEventArgs e)
    {
        Text.Text = App.State.BuildReport(HideNames.IsChecked == true, PcName.IsChecked == true);
        Notice.Text = "";
    }

    private void OnCopy(object sender, RoutedEventArgs e) => Notice.Text = Copy(Text.Text);

    /// <summary>"Save as PDF" (inbox 42): the same report in Cetox's look, with contents and links; "hide file
    /// names" applies as for the text.</summary>
    private async void OnSavePdf(object sender, RoutedEventArgs e)
    {
        var t = Texts.Current;
        var dialog = new Microsoft.Win32.SaveFileDialog { InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), FileName = "cetox-report.pdf", DefaultExt = ".pdf", Filter = Texts.Current.PdfFiles + "|*.pdf" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        var hide = HideNames.IsChecked == true;
        var pc = PcName.IsChecked == true;
        var path = dialog.FileName;
        PdfButton.IsEnabled = false;
        try
        {
            await Task.Run(() =>
            {
                using var file = File.Create(path);
                App.State.WritePdfReport(file, hide, pc);
            });
            Notice.Text = t.PdfSaved(path);
        }
        catch (Exception ex) // any failure: said in words, and no half-written file left behind (review 0.10, 12)
        {
            try { File.Delete(path); } catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            Cetox.Core.Diagnostics.Diag.Problem("report", "shown to the user", ex);
            Notice.Text = t.PdfSaveFailed(ex.Message); // never fail silently, in words that fit (review F-07)
        }
        finally
        {
            PdfButton.IsEnabled = true;
        }
    }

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
