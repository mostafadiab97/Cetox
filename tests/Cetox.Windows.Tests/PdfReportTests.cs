using Cetox.Core;
using Cetox.Core.Reports;
using Cetox.Windows.Reports;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>The PDF report (inbox 42): it opens, has a page per area, a contents with links to every chapter, the
/// chapters in the bookmarks panel, and nothing in its properties but "Cetox". Its text is checked for privacy in
/// Core (ReportOutline), where it is built.</summary>
public sealed class PdfReportTests
{
    private static ReportDocument Sample()
    {
        var input = new ReportInput("0.10.0", DateTimeOffset.Now, WindowsProbe.ReadWindows(), WindowsProbe.ReadDrives(), null,
            StartupProbe.Read(), null, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), HideFileNames: true);
        return ReportOutline.Build(Texts.English, input, ["2026-12-19 10:00  Holding area: 3 files, 3 ✓ · 0 —"]);
    }

    [Fact]
    public void The_PDF_opens_with_contents_links_and_bookmarks_to_every_chapter()
    {
        var report = Sample();
        using var stream = new MemoryStream();
        PdfReport.Write(Texts.English, report, stream);
        var bytes = stream.ToArray();
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));

        stream.Position = 0;
        using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Modify); // read fully (never saved)
        Assert.True(pdf.PageCount >= report.Sections.Count + 1, $"{pdf.PageCount} pages for {report.Sections.Count} chapters and the cover");
        var links = pdf.Pages.Cast<PdfPage>().SelectMany(p => Enumerable.Range(0, p.Annotations.Count).Select(i => p.Annotations[i]))
            .Count(a => a.Elements.GetName("/Subtype") == "/Link");
        Assert.True(links >= report.Sections.Count, $"{links} links in the contents");
        Assert.Equal(report.Sections.Count, pdf.Outlines.Count);
        Assert.Equal("Cetox", pdf.Info.Author);
        Assert.DoesNotContain(Environment.UserName, pdf.Info.Author + pdf.Info.Title + pdf.Info.Subject + pdf.Info.Creator, StringComparison.OrdinalIgnoreCase);
    }
}
