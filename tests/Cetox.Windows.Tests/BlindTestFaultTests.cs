using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Cetox.Core.Startup;
using Microsoft.Win32;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>The faults the blind test of 0.16.0 found (D-087, inbox 153 and 155): each test was written from its requirement
/// and seen failing before the fix.</summary>
public sealed class BlindTestFaultTests : IDisposable
{
    private readonly string _root = Path.Join(Path.GetTempPath(), "cetox blind " + Guid.NewGuid().ToString("N")[..8]); // with a space
    private readonly string _hivePath = @"Software\CetoxTests\" + Guid.NewGuid().ToString("N");
    private readonly List<string> _closed = [];
    private static readonly SecurityIdentifier Everyone = new(WellKnownSidType.WorldSid, null);

    public BlindTestFaultTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        foreach (var f in _closed) Access(f, deny: false);
        try { Directory.Delete(_root, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        Registry.CurrentUser.DeleteSubKeyTree(_hivePath, throwOnMissingSubKey: false);
    }

    private void Access(string folder, bool deny)
    {
        var info = new DirectoryInfo(folder);
        var acl = info.GetAccessControl();
        var rule = new FileSystemAccessRule(Everyone, FileSystemRights.ListDirectory, AccessControlType.Deny);
        if (deny) { acl.AddAccessRule(rule); _closed.Add(folder); }
        else acl.RemoveAccessRule(rule);
        info.SetAccessControl(acl);
    }

    private string Old(string name)
    {
        var path = Path.Join(_root, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "old");
        var old = DateTime.UtcNow.AddDays(-5);
        File.SetCreationTimeUtc(path, old);
        File.SetLastWriteTimeUtc(path, old);
        return path;
    }

    private void Quiet()
    {
        var old = DateTime.UtcNow.AddDays(-5);
        foreach (var d in Directory.GetDirectories(_root, "*", SearchOption.AllDirectories)) { Directory.SetCreationTimeUtc(d, old); Directory.SetLastWriteTimeUtc(d, old); }
    }

    // ----- 153 -----

    // Requirement: LOK-05, LOK-07
    [Fact]
    public void A_folder_deep_in_a_temporary_folder_that_cannot_be_read_is_counted()
    {
        var quiet = Old(@"quiet\a.tmp");
        Old(@"closed\b.tmp");
        Old(@"closed\deep\inside\c.tmp");
        Quiet();
        Access(Path.Join(_root, @"closed\deep"), deny: true);
        var place = new CleanupLocation("t", CleanupGroup.Temporary, CleanupRisk.Safe, ["{Temp}"], OlderThan: TimeSpan.FromDays(1), QuietSubfolders: true);
        var tokens = new Dictionary<string, string> { ["Temp"] = _root };
        var look = CleanupMeasurer.Measure(place, tokens, DateTimeOffset.Now);
        Assert.Equal(1, look.FoldersNotRead); // said in words...
        Assert.Equal(0, look.FoldersInUse);   // ...and not as "a program may still use it"
        // Whether something in it is in use cannot be known: the whole sub-folder stays, as with one in use (LOK-07).
        Assert.Equal([quiet], PlanBuilder.Files([place], tokens, DateTimeOffset.Now).Select(f => f.Path));
        Assert.Equal(1, look.Files);
    }

    // Requirement: LOK-05
    [Fact]
    public void A_folder_inside_any_place_that_cannot_be_read_is_counted()
    {
        Old(@"cache\a.tmp");
        Old(@"cache\closed\b.tmp");
        Access(Path.Join(_root, @"cache\closed"), deny: true);
        var place = new CleanupLocation("t", CleanupGroup.Apps, CleanupRisk.Safe, ["{Temp}"]);
        var look = CleanupMeasurer.Measure(place, new Dictionary<string, string> { ["Temp"] = _root }, DateTimeOffset.Now);
        Assert.Equal((1, 1, false), (look.Files, look.FoldersNotRead, look.NotReadable));
    }

    // ----- 155 -----

    private List<StartupItem> InStartupFolder()
    {
        using var hive = Registry.CurrentUser.CreateSubKey(_hivePath, writable: true);
        var items = new List<StartupItem>();
        Assert.True(StartupProbe.ReadFolder(items, _root, hive, StartupScope.ThisUser));
        return items;
    }

    // Requirement: FR-03, NEV-06
    [Fact]
    public void A_shortcut_in_the_Startup_folder_shows_the_program_it_opens()
    {
        var program = Path.Join(Environment.SystemDirectory, "notepad.exe");
        Shortcut(Path.Join(_root, "My notes.lnk"), program);
        var item = Assert.Single(InStartupFolder());
        Assert.Equal("My notes", item.Name);
        Assert.True(item.FileExists, "the program is there");
        Assert.Equal(program, item.ExecutablePath, ignoreCase: true);
        Assert.NotNull(item.Publisher);
    }

    // Requirement: FR-03, NEV-06
    [Fact]
    public void A_shortcut_whose_program_is_gone_says_so_and_one_that_cannot_be_read_does_not()
    {
        Shortcut(Path.Join(_root, "Old tool.lnk"), Path.Join(_root, "not there", "old tool.exe"));
        File.WriteAllText(Path.Join(_root, "Broken one.lnk"), "no shortcut at all");
        File.WriteAllText(Path.Join(_root, "My script.cmd"), "rem");
        var items = InStartupFolder().ToDictionary(i => i.Name);
        Assert.False(items["Old tool"].FileExists);
        Assert.True(items["Broken one"].FileExists, "not known is not \"not found\"");
        Assert.Null(items["Broken one"].ExecutablePath);
        Assert.True(items["My script"].FileExists, "the file itself is what Windows opens");
    }

    private static void Shortcut(string file, string program)
    {
        var link = (IShellLinkW)(object)new ShellLink();
        link.SetPath(program);
        ((System.Runtime.InteropServices.ComTypes.IPersistFile)(object)link).Save(file, true);
        Marshal.FinalReleaseComObject(link);
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private sealed class ShellLink;

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        void GetPath(IntPtr file, int length, IntPtr data, uint flags);
        void GetIDList(out IntPtr list);
        void SetIDList(IntPtr list);
        void GetDescription(IntPtr name, int length);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetWorkingDirectory(IntPtr folder, int length);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string folder);
        void GetArguments(IntPtr arguments, int length);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string arguments);
        void GetHotkey(out short key);
        void SetHotkey(short key);
        void GetShowCmd(out int show);
        void SetShowCmd(int show);
        void GetIconLocation(IntPtr file, int length, out int icon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string file, int icon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
        void Resolve(IntPtr window, uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }
}
