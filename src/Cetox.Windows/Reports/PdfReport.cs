using Cetox.Core;
using Cetox.Core.Reports;
using Cetox.Core.Status;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Cetox.Windows.Reports;

/// <summary>
/// "Save as PDF" (inbox 42): the report in Cetox's look — a cover with the coconut and the summary, a table of contents
/// with links and page numbers, then one chapter per area with cards and the status colours. Built with MigraDoc and
/// PDFsharp (MIT, D-010) from <see cref="ReportOutline"/>, so it holds exactly the text report's information with the
/// same privacy. Fonts come from Windows' own font folder; nothing is downloaded.
/// </summary>
public static class PdfReport
{
    // Cetox's light colours (Theme/Light.xaml).
    private static readonly Color Ink = new(0x0E, 0x27, 0x47), Muted = new(0x46, 0x60, 0x7F), Accent = new(0x1A, 0x6B, 0xC9);
    private static readonly Color Fine = new(0x17, 0x72, 0x3A), Attention = new(0xA8, 0x4B, 0x05), Problem = new(0xB4, 0x23, 0x18);
    private static readonly Color CardFill = new(0xF3, 0xF7, 0xFC), CardLine = new(0xD5, 0xE1, 0xF0);

    public static void Write(TextSet t, ReportDocument report, Stream output, byte[]? coconutPng = null)
    {
        WindowsFonts.Use();
        var doc = new Document();
        doc.Info.Title = report.Title;
        doc.Info.Author = "Cetox"; // never a user or PC name (P-002)
        doc.Info.Subject = report.Time;
        Styles(doc);

        var section = doc.AddSection();
        section.PageSetup = doc.DefaultPageSetup.Clone();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromCentimeter(2);
        section.PageSetup.TopMargin = Unit.FromCentimeter(2);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(2.2);
        var footer = section.Footers.Primary.AddParagraph();
        footer.Style = "Small";
        footer.Format.Alignment = ParagraphAlignment.Right;
        footer.AddText(t.ReportPageWord + " ");
        footer.AddPageField();
        footer.AddText(" " + t.ReportOfWord + " ");
        footer.AddNumPagesField();

        // Cover: coconut, title, version and time, the summary card, then the contents.
        if (coconutPng is { Length: > 0 })
        {
            var image = section.AddImage("base64:" + Convert.ToBase64String(coconutPng));
            image.Width = Unit.FromCentimeter(3);
            image.LockAspectRatio = true;
        }
        section.AddParagraph(report.Title, "Title");
        var sub = section.AddParagraph($"{report.Version}   ·   {report.Time}", "Small");
        sub.Format.SpaceAfter = Unit.FromPoint(14);
        Card(section, report.Summary);
        if (report.HasSignsThePdfCannotShow()) section.AddParagraph(t.PdfMissingSigns, "Small");

        section.AddParagraph(t.ReportContents, "Heading2");
        foreach (var s in report.Sections)
        {
            var entry = section.AddParagraph();
            entry.Style = "Contents";
            entry.Format.TabStops.AddTabStop(Unit.FromCentimeter(17), TabAlignment.Right, TabLeader.Dots);
            var link = entry.AddHyperlink(Bookmark(s));
            link.AddText(s.Title);
            entry.AddTab();
            entry.AddPageRefField(Bookmark(s));
        }

        // One chapter per area (the first on a new page), each with its own outline entry (the PDF's bookmarks panel).
        var first = true;
        foreach (var s in report.Sections)
        {
            var heading = section.AddParagraph(s.Title, StyleNames.Heading1);
            heading.Format.PageBreakBefore = first;
            heading.Format.KeepWithNext = true;
            heading.Format.SpaceBefore = first ? Unit.Zero : Unit.FromPoint(18);
            first = false;
            heading.AddBookmark(Bookmark(s));
            foreach (var card in s.Cards) Card(section, card);
        }

        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();
        renderer.PdfDocument.Info.Creator = "Cetox";
        renderer.PdfDocument.Save(output, false);
    }

    public static string Bookmark(ReportSection s) => "section-" + s.Id;

    /// <summary>Signs the PDF's font may not hold become words or simple signs (review 0.10, 12).</summary>
    private static string Printable(string text) => text.Replace("✓", "+", StringComparison.Ordinal);

    private static void Styles(Document doc)
    {
        var normal = doc.Styles[StyleNames.Normal]!;
        normal.Font.Name = WindowsFonts.Family;
        normal.Font.Size = 10;
        normal.Font.Color = Ink;
        normal.ParagraphFormat.SpaceAfter = Unit.FromPoint(2);

        var title = doc.Styles.AddStyle("Title", StyleNames.Normal);
        title.Font.Size = 26;
        title.Font.Bold = true;
        title.Font.Color = Ink;
        title.ParagraphFormat.SpaceBefore = Unit.FromPoint(12);

        var h1 = doc.Styles[StyleNames.Heading1]!;
        h1.Font.Name = WindowsFonts.Family;
        h1.Font.Size = 18;
        h1.Font.Bold = true;
        h1.Font.Color = Accent;
        h1.ParagraphFormat.SpaceAfter = Unit.FromPoint(10);
        h1.ParagraphFormat.OutlineLevel = OutlineLevel.Level1;

        var h2 = doc.Styles[StyleNames.Heading2]!;
        h2.Font.Name = WindowsFonts.Family;
        h2.Font.Size = 13;
        h2.Font.Bold = true;
        h2.Font.Color = Ink;
        h2.ParagraphFormat.SpaceBefore = Unit.FromPoint(16);
        h2.ParagraphFormat.SpaceAfter = Unit.FromPoint(6);
        h2.ParagraphFormat.OutlineLevel = OutlineLevel.BodyText; // the contents heading is no chapter

        var small = doc.Styles.AddStyle("Small", StyleNames.Normal);
        small.Font.Size = 8.5;
        small.Font.Color = Muted;

        var contents = doc.Styles.AddStyle("Contents", StyleNames.Normal);
        contents.Font.Size = 11;
        contents.ParagraphFormat.SpaceAfter = Unit.FromPoint(4);
    }

    /// <summary>A card: a rounded-look box (light fill, thin line) with its title, then one row per line: the status
    /// colour as a dot and the state word, the text, and a figure on the right.</summary>
    private static void Card(Section section, ReportCard card)
    {
        var table = section.AddTable();
        table.Borders.Visible = false; // only a line around the card (below)
        table.Shading.Color = CardFill;
        table.LeftPadding = table.RightPadding = Unit.FromPoint(8);
        table.TopPadding = table.BottomPadding = Unit.FromPoint(3);
        table.AddColumn(Unit.FromCentimeter(13));
        table.AddColumn(Unit.FromCentimeter(4)).Format.Alignment = ParagraphAlignment.Right;
        if (card.Title is { } title)
        {
            var row = table.AddRow();
            row.Cells[0].MergeRight = 1;
            var p = row.Cells[0].AddParagraph(title);
            p.Format.Font.Bold = true;
            p.Format.Font.Size = 11;
            row.TopPadding = Unit.FromPoint(6);
        }
        foreach (var line in card.Lines)
        {
            var row = table.AddRow();
            var text = row.Cells[0].AddParagraph();
            if (line.State is { } state)
            {
                var dot = text.AddFormattedText("● ");
                dot.Color = Colour(state);
            }
            text.AddText(Printable(line.Text));
            if (line.Figure is { } figure)
            {
                var f = row.Cells[1].AddParagraph(figure);
                if (line.State is { } s && line.Figure.Length < 24) f.Format.Font.Color = Colour(s);
            }
        }
        if (table.Rows.Count > 0)
            table.SetEdge(0, 0, table.Columns.Count, table.Rows.Count, Edge.Box, BorderStyle.Single, 0.75, CardLine);
        var gap = section.AddParagraph();
        gap.Format.SpaceAfter = Unit.FromPoint(8);
    }

    private static Color Colour(CheckState s) => s switch
    {
        CheckState.Fine => Fine,
        CheckState.Attention => Attention,
        CheckState.Problem => Problem,
        _ => Muted,
    };

    /// <summary>Segoe UI from Windows' own font folder (Arial if missing); set once for the whole program.</summary>
    private sealed class WindowsFonts : IFontResolver
    {
        public const string Family = "Segoe UI";
        private static readonly object Gate = new();
        private static bool _set;

        public static void Use()
        {
            lock (Gate)
            {
                if (_set) return;
                if (GlobalFontSettings.FontResolver is null) GlobalFontSettings.FontResolver = new WindowsFonts();
                _set = true;
            }
        }

        private static readonly string Folder = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
            new((isBold, isItalic) switch
            {
                (true, true) => "segoeuiz",
                (true, false) => "segoeuib",
                (false, true) => "segoeuii",
                _ => "segoeui",
            });

        public byte[]? GetFont(string faceName)
        {
            foreach (var file in new[] { faceName + ".ttf", faceName.StartsWith("segoeuib", StringComparison.Ordinal) ? "arialbd.ttf" : "arial.ttf" })
            {
                var path = Path.Join(Folder, file);
                if (File.Exists(path)) return File.ReadAllBytes(path);
            }
            return null;
        }
    }
}
