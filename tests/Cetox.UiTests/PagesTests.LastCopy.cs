using System.Text.RegularExpressions;
using Cetox.Core.Cleanup;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Xunit;

namespace Cetox.UiTests;

/// <summary>DUP-11 on screen: the warning before the last copy goes. Written before the code (D-079).</summary>
public sealed partial class PagesTests
{
    /// <summary>The third file has the same size and differs only in its last byte.</summary>
    // Requirement: DUP-11, NEV-02, WND-06
    [ScreenFact]
    public void DUP_11_ticking_every_copy_of_an_old_download_warns_and_leaves_the_button_on()
    {
        var (sandbox, _) = OldTempFiles(1, 100);
        var one = Aged(Path.Join(sandbox, @"Downloads\qzv-twin-a.bin"), 3 << 20, 200);
        var two = Aged(Path.Join(sandbox, @"Downloads\qzv-twin-b.bin"), 3 << 20, 200);
        var other = Aged(Path.Join(sandbox, @"Downloads\qzv-other.bin"), 3 << 20, 200);
        var data = File.ReadAllBytes(other);
        data[^1] ^= 1;
        File.WriteAllBytes(other, data);
        File.SetLastWriteTimeUtc(other, DateTime.UtcNow.AddDays(-200));
        try
        {
            var window = CleanupIn("light", sandbox);
            Look(window);
            Tick(window, "Tick-" + CleanupCatalog.OldDownloads);
            Find(window, "CleanupReview").AsButton().Invoke();
            var list = Find(window, "ReviewList");
            CheckBox? Box(string path) => list.FindAllDescendants(cf => cf.ByControlType(ControlType.CheckBox))
                .SingleOrDefault(c => (c.Name ?? "").Contains(path, StringComparison.OrdinalIgnoreCase))?.AsCheckBox();
            WaitUntil(() => Box(one) is not null && Box(two) is not null && Box(other) is not null, 120);

            void Toggle(string path, int ticked)
            {
                Box(path)!.Toggle();
                WaitUntil(() => Regex.IsMatch(TextOf(Find(window, "ReviewSummary")), $@"^{ticked} files?\b"), 10);
            }
            string Warning() => Seen(window, "LastCopyWarning") is { } card
                ? string.Join(" ", card.FindAllDescendants().Select(e => e.Properties.Name.ValueOrDefault ?? "").Prepend(TextOf(card))) : "";
            bool Warned() => Regex.IsMatch(Warning(), @"(?i)\bno (other )?copy\b.*\bstays\b") && Warning().Contains("qzv-twin-a.bin", StringComparison.OrdinalIgnoreCase)
                && Warning().Contains("qzv-twin-b.bin", StringComparison.OrdinalIgnoreCase);
            void NoWarning(string when) // a moment for it to come, and for "still comparing" to go
            {
                Thread.Sleep(1500);
                WaitUntil(() => Seen(window, "LastCopyWarning") is null, 30);
                Thread.Sleep(500);
                Assert.True(Seen(window, "LastCopyWarning") is null, $"warning {when}: {Warning()}");
            }

            Toggle(one, 1);
            NoWarning("with one file ticked");
            Toggle(other, 2);
            NoWarning("with two files of other content ticked");

            Toggle(two, 3);
            WaitUntil(Warned, 30);
            output.WriteLine("warning: " + Warning());
            Assert.DoesNotContain("qzv-other.bin", Warning(), StringComparison.OrdinalIgnoreCase);
            var problems = Scan(_app!.ProcessId, "last copy warning").ToList();
            foreach (var way in new[] { "WayPermanent", "WayRecycle", "WayHolding" })
            {
                Find(window, way).AsRadioButton().IsChecked = true;
                WaitUntil(() => Find(window, way).AsRadioButton().IsChecked == true && Find(window, "CleanupAct").IsEnabled && Warned(), 10);
            }

            Toggle(two, 2);
            NoWarning("after one of the copies was unticked");
            Assert.True(Find(window, "CleanupAct").IsEnabled);
            Assert.True(File.Exists(one) && File.Exists(two) && File.Exists(other), "nothing goes before the button");
            NoProblems(problems);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }
}
