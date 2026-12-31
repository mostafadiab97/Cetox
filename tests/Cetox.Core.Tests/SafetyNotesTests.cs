using Cetox.Core.Actions;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Review 0.11 group 3 rules that live in Core: the encryption warning (D-04, D-060), the drivers' closing log
/// line (D-07) and the notes the in-app log shows (D-06).</summary>
public sealed class SafetyNotesTests
{
    private static PlannedFile File(string path, bool yours) => new(path, 1000, DateTime.UtcNow, "x", path[..3], UserChose: yours);

    private static DriveSpace Drive(string name, bool? encrypted) => new(name, true, true, 500L << 30, name != "C:", encrypted);

    public static IEnumerable<object?[]> Cases() =>
        from c in new bool?[] { true, false, null }
        from d in new bool?[] { true, false, null }
        from yours in new[] { true, false }
        select new object?[] { c, d, yours };

    /// <summary>Every combination: only your own files from a drive known to be encrypted, held on a drive known not to
    /// be, raise the warning and pre-select the Recycle Bin; anything unknown or a cache never does.</summary>
    // Requirement: WAY-06
    [Theory]
    [MemberData(nameof(Cases))]
    public void Encrypted_files_bound_for_an_unencrypted_holding_drive_warn_and_preselect_the_Recycle_Bin(bool? c, bool? d, bool yours)
    {
        IReadOnlyList<DriveSpace> drives = [Drive("C:", c), Drive("D:", d)];
        IReadOnlyList<PlannedFile> files = [File(@"C:\Users\Alex\Downloads\old.iso", yours), File(@"C:\Users\Alex\AppData\Local\Temp\x.tmp", false)];
        var expected = yours && c == true && d == false;
        Assert.Equal(expected, WayChooser.LeavesEncryption(drives, files, "D:"));
        var pick = WayChooser.Preselect(drives, "C:", 1000, recycleBinFits: true, files);
        Assert.Equal(expected ? RemoveWay.RecycleBin : RemoveWay.HoldingArea, pick.Way);
        Assert.Equal(expected ? PreselectWhy.EncryptedSource : PreselectWhy.HoldingArea, pick.Why);
        Assert.Equal("D:", pick.HoldingDrive); // the holding area can still be chosen
        Assert.NotEqual(RemoveWay.Permanent, pick.Way);
    }

    [Fact]
    public void Without_room_in_the_Recycle_Bin_the_holding_area_stays_and_the_review_still_warns()
    {
        IReadOnlyList<DriveSpace> drives = [Drive("C:", true), Drive("D:", false)];
        IReadOnlyList<PlannedFile> files = [File(@"C:\Users\Alex\Videos\a.mp4", true)];
        Assert.Equal(RemoveWay.HoldingArea, WayChooser.Preselect(drives, "C:", 1000, recycleBinFits: false, files).Way);
        Assert.True(WayChooser.LeavesEncryption(drives, files, "D:"));
        Assert.Contains("not encrypted", Texts.English.HoldingNotEncrypted("D:"), StringComparison.Ordinal);
    }

    /// <summary>D-068 (Q63 A): temporary files from an encrypted drive warn too, but the holding area stays selected.</summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Temporary_files_warn_too_and_the_holding_area_stays(bool? c, bool? d, bool yours)
    {
        IReadOnlyList<DriveSpace> drives = [Drive("C:", c), Drive("D:", d)];
        IReadOnlyList<PlannedFile> files = [File(@"C:\Users\Alex\AppData\Local\Temp\x.tmp", yours)];
        var leaves = c == true && d == false;
        var t = Texts.English;
        Assert.Equal(!leaves ? EncryptionNotice.None : yours ? EncryptionNotice.YourFiles : EncryptionNotice.TemporaryFiles, WayChooser.Encryption(drives, files, "D:"));
        var pick = WayChooser.Preselect(drives, "C:", 1000, recycleBinFits: true, files);
        Assert.Equal(leaves && yours ? RemoveWay.RecycleBin : RemoveWay.HoldingArea, pick.Way);
        var held = ReviewWords.Warning(t, drives, files, RemoveWay.HoldingArea, "D:", pick, true, false);
        Assert.Equal(!leaves ? "" : (yours ? t.HoldingNotEncrypted("D:") : t.HoldingTempNotEncrypted("D:")) + " " + t.RecycleKeepsThem, held);
        Assert.DoesNotContain("Recycle Bin", ReviewWords.Warning(t, drives, files, RemoveWay.HoldingArea, "D:", pick, false, false), StringComparison.Ordinal); // no room there: not advised
        Assert.Equal(leaves && yours ? t.WhyEncryptedSource("D:") : "", ReviewWords.Warning(t, drives, files, RemoveWay.RecycleBin, "D:", pick, true, false));
        Assert.DoesNotContain("E:", ReviewWords.Warning(t, drives, files, RemoveWay.RecycleBin, "E:", pick, true, false), StringComparison.Ordinal); // another drive picked since
        Assert.Equal("", ReviewWords.Warning(t, drives, files, RemoveWay.Permanent, "D:", pick, true, false)); // nothing is held then
        Assert.Equal("", ReviewWords.Warning(t, drives, [], RemoveWay.HoldingArea, "D:", pick, true, false));
        Assert.Equal(t.KeptCopyTicked, ReviewWords.Warning(t, drives, files, RemoveWay.HoldingArea, "D:", pick, true, true)); // it stops the action
    }

    /// <summary>Inbox 77: "frees no space" was said with nothing ticked.</summary>
    [Fact]
    public void The_holding_line_speaks_of_space_only_for_what_is_ticked()
    {
        var c = File(@"C:\Users\Alex\Videos\a.mp4", true);
        var d = File(@"D:\Films\b.mp4", true);
        string Line(params PlannedFile[] files) => ReviewWords.Holding(Texts.English, "D:", files, 7);
        Assert.DoesNotContain("space", Line(), StringComparison.Ordinal);
        Assert.Contains("7 days", Line(), StringComparison.Ordinal);
        Assert.Contains("the space on C: comes free now", Line(c), StringComparison.Ordinal);
        Assert.Contains("frees no space", Line(d), StringComparison.Ordinal);
        Assert.Contains("the space on C: comes free now", Line(c, d), StringComparison.Ordinal);
    }

    /// <summary>D-07: the closing line names each package's outcome, under the intention's batch.</summary>
    [Fact]
    public void Old_drivers_get_a_closing_line_with_each_outcome()
    {
        var line = OldDrivers.Closing("drivers-20261221-130000",
            [new OldDrivers.Outcome("oem12.inf", true, null, false), new OldDrivers.Outcome("oem40.inf", false, "in use", false)], DateTimeOffset.Now);
        var parsed = Assert.Single(ActionLogFormat.Parse([line]));
        Assert.Equal("reconciled", parsed.Type);
        Assert.Equal("drivers-20261221-130000", parsed.Batch);
        Assert.Equal(OldDrivers.ClosingNote, parsed.Note);
        Assert.Equal([Outcome.Done, Outcome.Failed], parsed.Results!.Select(r => r.Outcome));
        Assert.Equal("in use", parsed.Results![1].Reason);
    }

    /// <summary>D-06: notes that matter are shown in words; each shown type has its own sentence.</summary>
    [Fact]
    public void Every_note_the_log_shows_has_its_own_sentence()
    {
        foreach (var type in ActionLogFormat.ShownNotes)
        {
            var text = Texts.English.NoteLogLine(DateTimeOffset.Now, type, ["one"]);
            Assert.False(text.EndsWith(" · " + type, StringComparison.Ordinal), type + " has no sentence");
        }
    }
}
