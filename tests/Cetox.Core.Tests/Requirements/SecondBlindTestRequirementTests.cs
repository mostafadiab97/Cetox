using System.Text.Json;
using System.Text.RegularExpressions;
using Cetox.Core.Cleanup;
using Cetox.Core.Reports;
using Cetox.Core.Space;
using Cetox.Core.Watch;
using Xunit;

namespace Cetox.Core.Tests.Requirements;

/// <summary>What the second blind test found: own data in leftovers, what grew between two scans, names Windows cannot
/// handle on Space, and two lines of words. Written from the requirements, before the code (D-079).</summary>
public sealed class SecondBlindTestRequirementTests : IDisposable
{
    private const long Mb = 1L << 20;
    private const string AppData = @"C:\Users\Alex\AppData\Local\";
    private const string Gone = AppData + "GoneTool";
    private static readonly TextSet T = Texts.English;
    private readonly string _root = Directory.CreateTempSubdirectory("cetox-second-").FullName;

    public void Dispose() => Directory.Delete(Exact(_root), recursive: true);

    // ---- DUP-08: own data ----

    // Requirement: DUP-08
    [Theory]
    [InlineData(@"User Data\Default\Login Data")]
    [InlineData(@"User Data\Profile 1\Login Data")]
    [InlineData(@"User Data\Default\Login Data For Account")]
    [InlineData(@"USER DATA\DEFAULT\LOGIN DATA")]
    [InlineData(@"Opera Stable\Login Data")]
    [InlineData(@"Login Data")]
    [InlineData(@"logins.json")]
    [InlineData(@"Profiles\x1y2.default-release\logins.json")]
    [InlineData(@"Profiles\x1y2.default-release\Logins.JSON")]
    [InlineData(@"Profiles\x1y2.default-release\key4.db")]
    [InlineData(@"Profiles\x1y2.default\key3.db")]
    [InlineData(@"Profiles\x1y2.default\signons.sqlite")]
    [InlineData(@"Opera\wand.dat")]
    public void DUP_08_passwords_saved_by_a_browser_are_own_data(string file) => Own(file);

    // Requirement: DUP-08
    [Theory]
    [InlineData(@"Example.kdbx")]
    [InlineData(@"backup\2019\EXAMPLE.KDBX")]
    [InlineData(@"old.kdb")]
    [InlineData(@"safe.psafe3")]
    [InlineData(@"Vaults\primary\vault.enpassdb")]
    [InlineData(@"Example.opvault\default\band_0.js")]
    [InlineData(@"Example.agilekeychain\data\default\contents.js")]
    [InlineData(@"data\1password.sqlite")]
    [InlineData(@"wallet.dat")]
    [InlineData(@"passwords.txt")]
    [InlineData(@"Passwords\list.txt")]
    [InlineData(@"Passwörter\liste.txt")]
    [InlineData(@"Kennwörter.txt")]
    public void DUP_08_a_password_safe_is_own_data(string file) => Own(file);

    // Requirement: DUP-08
    [Theory]
    [InlineData(@"archive.mbox")]
    [InlineData(@"Archive\2015\ALL.MBOX")]
    [InlineData(@"Profiles\x.default\Mail\Local Folders\Inbox")]
    [InlineData(@"Profiles\x.default\Mail\pop.example.com\Sent")]
    [InlineData(@"Profiles\x.default\ImapMail\imap.example.com\INBOX")]
    [InlineData(@"Profiles\x.default\ImapMail\imap.example.com\Archives.sbd\2019")]
    [InlineData(@"profiles\x.default\mail\local folders\drafts")]
    [InlineData(@"Profiles\x.default\abook.sqlite")]
    [InlineData(@"Profiles\x.default\abook.mab")]
    [InlineData(@"Outlook\alex@example.com.ost")]
    [InlineData(@"Outlook\Archive.PST")]
    [InlineData(@"Identities\{0A1B}\Outlook Express\Inbox.dbx")]
    [InlineData(@"Example 1a2\Inbox\5A3B.eml")]
    [InlineData(@"message.msg")]
    [InlineData(@"store\account1\2010\05\12.mbs")]
    [InlineData(@"00000000\11111111\mail_data.dat")]
    [InlineData(@"E-Mail\nachricht1")]
    [InlineData(@"Posteingang\0001")]
    public void DUP_08_mail_is_own_data_also_in_files_without_an_ending(string file) => Own(file);

    // Requirement: DUP-08
    [Theory]
    [InlineData(@"LocalState\plum.sqlite")]
    [InlineData(@"StickyNotes.snt")]
    [InlineData(@"Databases\alex.exb")]
    [InlineData(@"Backup\My Notebook\Quick Notes.one")]
    [InlineData(@"notes.json")]
    [InlineData(@"Notes\0001")]
    [InlineData(@"Notizen\einkauf.txt")]
    [InlineData(@"example.ctb")]
    [InlineData(@"vault\Ideas.md")]
    [InlineData(@"database.sqlite")]
    [InlineData(@"sql\db.sqlite")]
    [InlineData(@"customers.accdb")]
    [InlineData(@"old\CUSTOMERS.MDB")]
    [InlineData(@"data\app.sqlite3")]
    [InlineData(@"data\app.db3")]
    [InlineData(@"data\app.db")]
    public void DUP_08_notes_and_databases_are_own_data(string file) => Own(file);

    // Requirement: DUP-08
    [Theory]
    [InlineData(@"savegame\save01.dat")]
    [InlineData(@"SAVEGAME\SAVE01.DAT")]
    [InlineData(@"SaveGames\auto.save")]
    [InlineData(@"Saved\SaveGames\Slot1.sav")]
    [InlineData(@"Saved Games\slot1")]
    [InlineData(@"Save Games\slot1.bin")]
    [InlineData(@"saved_games\slot1.bin")]
    [InlineData(@"saves\Example World\level.dat")]
    [InlineData(@"saves\Example World\region\r.0.0.mca")]
    [InlineData(@"Saves\Alex_123456789\Alex_123456789")]
    [InlineData(@"data\profile1\Saves\factory.zip")]
    [InlineData(@"save\1")]
    [InlineData(@"save01.dat")]
    [InlineData(@"autosave.dat")]
    [InlineData(@"quicksave.bin")]
    [InlineData(@"ExampleGame-1234\1-1-LT1.save")]
    [InlineData(@"0110000100000000\DS30000.sl2")]
    [InlineData(@"Quicksave0.ess")]
    [InlineData(@"www\save\file1.rpgsave")]
    [InlineData(@"battery\example.srm")]
    [InlineData(@"Spielstände\eins.bin")]
    [InlineData(@"Spielstand\eins.bin")]
    [InlineData(@"Speicherstände\1.bin")]
    public void DUP_08_saved_games_are_own_data(string file) => Own(file);

    /// <summary>The name of the folder itself is enough, whatever the files in it are called.</summary>
    // Requirement: DUP-08
    [Theory]
    [InlineData("SaveGames")]
    [InlineData("Example Saved Games")]
    [InlineData("KeePass")]
    [InlineData("Bitwarden")]
    [InlineData("Thunderbird")]
    [InlineData("Spielstände")]
    public void DUP_08_the_name_of_the_folder_itself_counts(string folder)
    {
        Assert.True(OwnData.Holds(AppData + folder, AppData + folder + @"\data_0"));
        Assert.True(OwnData.Holds(AppData + folder.ToUpperInvariant(), AppData + folder.ToUpperInvariant() + @"\data_0"));
    }

    /// <summary>Otherwise nothing is ever offered and the feature is dead.</summary>
    // Requirement: DUP-08
    [Theory]
    [InlineData(@"cache.bin")]
    [InlineData(@"settings.ini")]
    [InlineData(@"app.dll")]
    [InlineData(@"data_0")]
    [InlineData(@"install.log")]
    [InlineData(@"a1b2.tmp")]
    [InlineData(@"data.bin")]
    [InlineData(@"Cache\Cache_Data\data_1")]
    [InlineData(@"Cache\Cache_Data\f_00001a")]
    [InlineData(@"Code Cache\js\index")]
    [InlineData(@"GPUCache\data_3")]
    [InlineData(@"Logs\2024\main.log")]
    [InlineData(@"app-1.2.3\resources\app.asar")]
    [InlineData(@"app-1.2.3\locales\de.pak")]
    [InlineData(@"app-1.2.3\Example.exe")]
    [InlineData(@"packages\Example-1.2.3-full.nupkg")]
    [InlineData(@"Crashpad\reports\1a2b.dmp")]
    public void DUP_08_an_ordinary_program_folder_is_not_own_data(string file) =>
        Assert.False(OwnData.Holds(Gone, Gone + @"\" + file), file);

    /// <summary>Only what is inside counts: a PC whose user is called "Notes" still gets leftovers offered.</summary>
    // Requirement: DUP-08
    [Theory]
    [InlineData(@"C:\Users\Notes\AppData\Local\GoneTool")]
    [InlineData(@"D:\SaveGames\Alex\AppData\Roaming\GoneTool")]
    [InlineData(@"C:\Users\mail\AppData\Local\GoneTool")]
    public void DUP_08_folders_above_the_leftover_do_not_count(string folder)
    {
        Assert.False(OwnData.Holds(folder, folder + @"\cache.bin"));
        Assert.True(OwnData.Holds(folder, folder + @"\Login Data"));
    }

    private static void Own(string file)
    {
        Assert.True(OwnData.Holds(Gone, Gone + @"\" + file), file);
        Assert.True(OwnData.Holds(Gone, Gone + @"\one\two\three\" + file), "deeper: " + file);
    }

    // ---- SPC-03: what grew ----

    /// <summary>Sizes before and after in MB; nothing before means the folder is new.</summary>
    // Requirement: SPC-03
    [Theory]
    [InlineData(0, 300)]
    [InlineData(0, 102)]
    [InlineData(30, 130)]
    [InlineData(5, 120)]
    [InlineData(49, 150)]
    [InlineData(50, 150)]
    [InlineData(200, 600)]
    public void SPC_03_a_folder_that_grew_is_named_with_the_true_number(int before, int after)
    {
        Make("Other/o.bin", 70);
        if (before > 0) Make("Media/Example/a.bin", before);
        var first = Scan();
        Make("Media/Example/a.bin", after);
        var g = Assert.Single(SpaceHistory.Grew(first, Scan()));
        Assert.Equal("Media/Example", Slashes(g.Path));
        True(g, (after - before) * Mb);
    }

    // Requirement: SPC-03
    [Theory]
    [InlineData(0, 99)]
    [InlineData(30, 129)]
    [InlineData(60, 159)]
    [InlineData(300, 300)]
    [InlineData(300, 100)]
    public void SPC_03_less_than_100_MB_is_never_named_with_an_exact_number(int before, int after)
    {
        if (before > 0) Make("Example/a.bin", before);
        var first = Scan();
        Make("Example/a.bin", after);
        Assert.All(SpaceHistory.Grew(first, Scan()), g => Assert.True(g.AtLeast && g.Delta <= (after - before) * Mb, $"{g.Path} {g.Delta}"));
    }

    /// <summary>No single folder grew enough, but together they did: the folder above them is named.</summary>
    // Requirement: SPC-03
    [Fact]
    public void SPC_03_many_small_folders_are_named_by_the_folder_above_them()
    {
        Make("Photos/keep/a.bin", 5);
        var first = Scan();
        for (var i = 0; i < 40; i++) Make($"Photos/day{i}/a.bin", 10);
        var g = Assert.Single(SpaceHistory.Grew(first, Scan()));
        Assert.Equal("Photos", Slashes(g.Path));
        True(g, 400 * Mb);
    }

    /// <summary>However deep: named there or at a folder above it, with the true number.</summary>
    // Requirement: SPC-03
    [Fact]
    public void SPC_03_a_folder_deep_down_is_not_missed()
    {
        const string deep = "a/b/c/d/e/f/g/h/i/j";
        Make(deep + "/old.bin", 20);
        var first = Scan();
        Make(deep + "/new.bin", 250);
        var g = Assert.Single(SpaceHistory.Grew(first, Scan()));
        Assert.StartsWith(Slashes(g.Path) + "/", deep + "/", StringComparison.Ordinal);
        True(g, 250 * Mb);
    }

    // Requirement: SPC-03
    [Fact]
    public void SPC_03_the_number_is_true_among_thousands_of_folders()
    {
        for (var i = 0; i < 1500; i++) Make($"Many/f{i}/a.bin", 1);
        var first = Scan();
        Make("Many/f1234/a.bin", 150);
        var g = Assert.Single(SpaceHistory.Grew(first, Scan()));
        Assert.Equal("Many/f1234", Slashes(g.Path));
        True(g, 149 * Mb);
    }

    /// <summary>Cetox is closed between two scans: what was saved and read again gives the same numbers.</summary>
    // Requirement: SPC-03
    [Fact]
    public void SPC_03_saving_and_reading_a_scan_keeps_the_numbers_true()
    {
        Make("Grown/a.bin", 30);
        var first = JsonSerializer.Deserialize<ScanSnapshot>(JsonSerializer.Serialize(Scan()))!;
        Make("Grown/a.bin", 130);
        Make("New/a.bin", 300);
        var grew = SpaceHistory.Grew(first, Scan());
        Assert.Equal(["Grown", "New"], grew.Select(g => g.Path).Order());
        True(grew.Single(g => g.Path == "Grown"), 100 * Mb);
        True(grew.Single(g => g.Path == "New"), 300 * Mb);
    }

    /// <summary>A scan saved by 0.17.0 left out folders under 50 MB without a word: what is missing there had any size up to
    /// that, so the number is a lower bound and says so.</summary>
    // Requirement: SPC-03
    [Fact]
    public void SPC_03_against_a_scan_of_an_older_version_never_a_wrong_exact_number()
    {
        Make("Known/a.bin", 500);
        Make("Hidden/a.bin", 30);
        Make("Hidden2/a.bin", 45);
        var old = AsSavedBy0170(Scan());
        Assert.DoesNotContain("Hidden", old.Folders.Keys);
        Make("Known/a.bin", 700);
        Make("Hidden/a.bin", 300);
        Make("Hidden2/a.bin", 130); // 85 more: not known, so never exact
        Make("New/a.bin", 400);
        var grew = SpaceHistory.Grew(old, Scan());
        var known = Assert.Single(grew, g => g.Path == "Known");
        Assert.Equal((200 * Mb, false), (known.Delta, known.AtLeast));
        foreach (var (name, after) in new[] { ("Hidden", 300), ("New", 400) })
        {
            var g = Assert.Single(grew, g => g.Path == name);
            Assert.True(g.AtLeast, name);
            Assert.InRange(g.Delta, (after - 51) * Mb, (after - 50) * Mb);
        }
        Assert.All(grew.Where(g => g.Path == "Hidden2"), g => Assert.True(g.AtLeast && g.Delta <= 80 * Mb));
        Assert.Subset(new HashSet<string> { "Known", "Hidden", "Hidden2", "New" }, grew.Select(g => g.Path).ToHashSet());
    }

    // Requirement: SPC-03
    [Fact]
    public void SPC_03_the_line_says_at_least_where_the_size_before_is_not_known()
    {
        var line = T.GrewAtLeast(@"Videos\Example", "250 MB");
        Assert.Contains("at least", line, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(@"Videos\Example", line, StringComparison.Ordinal);
        Assert.Contains("250 MB", line, StringComparison.Ordinal);
    }

    /// <summary>Exact and right, or "at least" and no more than 1 MB under the true growth, never over it.</summary>
    private static void True(Growth g, long growth)
    {
        if (g.AtLeast) Assert.InRange(g.Delta, growth - Mb, growth);
        else Assert.Equal(growth, g.Delta);
    }

    private static string Slashes(string path) => path.Replace('\\', '/');

    private static ScanSnapshot AsSavedBy0170(ScanSnapshot s) => JsonSerializer.Deserialize<ScanSnapshot>(JsonSerializer.Serialize(
        new { s.Root, s.Time, Folders = s.Folders.Where(f => f.Value >= 50 * Mb).ToDictionary(f => f.Key, f => f.Value) }))!;

    /// <summary>A real scan, kept the way Cetox keeps it.</summary>
    private ScanSnapshot Scan()
    {
        var h = new SpaceHistory();
        h.Record(SpaceScanner.Scan(_root));
        h.Record(SpaceScanner.Scan(_root)); // LastTwo needs two
        return h.LastTwo(_root)!.Value.After;
    }

    private void Make(string relative, long megabytes)
    {
        var path = Path.Join(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var f = new FileStream(path, FileMode.Create);
        f.SetLength(megabytes * Mb); // nothing is written: sizes are what count
    }

    // ---- ACT-08 on Space ----

    // Requirement: ACT-08
    [Theory]
    [InlineData("foo.")]
    [InlineData("foo ")]
    [InlineData("foo...")]
    [InlineData("foo. ")]
    [InlineData("with.dot inside.")]
    public void ACT_08_Space_counts_a_name_Windows_cannot_handle_as_that_and_not_as_unreadable(string name)
    {
        File.WriteAllBytes(Path.Join(Odd(name), "a.bin"), new byte[500]);
        Directory.CreateDirectory(Path.Join(_root, "deep", "er"));
        Odd(Path.Join("deep", "er", name));
        var r = SpaceScanner.Scan(_root);
        Assert.Equal((2, 0), (r.OddNames, r.UnreadableFolders));
        Assert.DoesNotContain(r.BiggestFiles, f => f.Name == "a.bin"); // left out of every list
    }

    // Requirement: ACT-08
    [Theory]
    [InlineData("foo.bar")]
    [InlineData(".foo")]
    [InlineData("foo..bar")]
    [InlineData("foo bar")]
    public void ACT_08_Space_counts_ordinary_names_as_ordinary(string name)
    {
        File.WriteAllBytes(Path.Join(Directory.CreateDirectory(Path.Join(_root, name)).FullName, "a.bin"), new byte[500]);
        var r = SpaceScanner.Scan(_root);
        Assert.Equal((0, 0, 500L), (r.OddNames, r.UnreadableFolders, r.Root.Size));
    }

    /// <summary>Windows cuts the dot and would read the real "foo" a second time.</summary>
    // Requirement: ACT-08
    [Theory]
    [InlineData("foo.")]
    [InlineData("foo ")]
    public void ACT_08_a_real_folder_beside_the_odd_one_is_counted_once(string odd)
    {
        Directory.CreateDirectory(Path.Join(_root, "foo"));
        File.WriteAllBytes(Path.Join(_root, "foo", "real.bin"), new byte[2000]);
        Odd(odd);
        var r = SpaceScanner.Scan(_root);
        Assert.Equal((2000L, 1, 0), (r.Root.Size, r.OddNames, r.UnreadableFolders));
        Assert.Equal(2000, Assert.Single(r.Root.Children, c => c.Name == "foo").Size);
        Assert.Single(r.BiggestFiles);
    }

    // Requirement: ACT-08
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void ACT_08_the_words_on_Space_give_the_reason_as_on_Clean_up(int count)
    {
        foreach (var line in new[] { T.OddNamesNote(count), T.NamesLeftOut(count) })
        {
            Assert.Contains(count.ToString(System.Globalization.CultureInfo.InvariantCulture), line, StringComparison.Ordinal);
            Assert.Matches(new Regex(@"\bdot\b", RegexOptions.IgnoreCase), line);
            Assert.Matches(new Regex(@"\bspace\b", RegexOptions.IgnoreCase), line);
            Assert.DoesNotMatch(new Regex(@"(could not|couldn't|cannot|can't) be read|unreadable", RegexOptions.IgnoreCase), line);
        }
    }

    // Requirement: ACT-08
    [Fact]
    public void ACT_08_the_report_does_not_call_an_odd_name_unreadable_either()
    {
        int Unread() => Regex.Matches(HealthReport.Build(T, new ReportInput("0.0.0", DateTimeOffset.Now, new WindowsFacts(null, null, null, null), [],
            SpaceScanner.Scan(_root), null, null, _root)), "could not be read", RegexOptions.IgnoreCase).Count;
        File.WriteAllBytes(Path.Join(_root, "a.bin"), new byte[500]);
        var without = Unread();
        Odd("foo.");
        Assert.Equal(without, Unread());
    }

    /// <summary>A folder made under exactly this name (Windows cuts a dot or a space at the end otherwise).</summary>
    private string Odd(string relative)
    {
        var path = Exact(Path.Combine(_root, relative));
        Directory.CreateDirectory(path);
        return path;
    }

    private static string Exact(string path) => OperatingSystem.IsWindows() ? @"\\?\" + path : path;

    // ---- CHK-02 and APP-01: words ----

    // Requirement: CHK-02
    [Theory]
    [InlineData(@"\bsettings\b")]
    [InlineData(@"\bsaved?\b|\bstored?\b")]
    [InlineData(@"\b(put|bring|brought|get|move)\b[^.]*\bback\b|\brestored?\b")]
    public void CHK_02_the_words_for_leftovers_say_what_is_lost_and_that_it_can_come_back(string said) =>
        Assert.Matches(new Regex(said, RegexOptions.IgnoreCase), T.CleanupPlaces[CleanupCatalog.Leftovers].Loss);

    // Requirement: APP-01
    [Fact]
    public void APP_01_an_entry_that_is_gone_is_said_to_be_gone()
    {
        var line = T.StartupNotChanged("Example", "gone");
        Assert.Contains("Example", line, StringComparison.Ordinal);
        Assert.Matches(new Regex(@"\b(not there any ?more|no longer (there|exists?|in)|not (exist|found)|is gone)\b", RegexOptions.IgnoreCase), line);
        Assert.NotEqual(T.StartupNotChanged("Example", "some other reason"), line);
    }
}
