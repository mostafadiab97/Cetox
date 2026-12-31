using Cetox.Core.Processes;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Closing heavy apps (FR-14, Q44 A): only apps with a window, never Windows' own shell, never by force.</summary>
public sealed class AppCloseTests
{
    [Theory]
    [InlineData("explorer")]
    [InlineData("Explorer")]
    [InlineData("dwm")]
    [InlineData("StartMenuExperienceHost")]
    [InlineData("Cetox")]
    public void Windows_own_shell_and_Cetox_are_never_offered(string name)
    {
        Assert.True(AppCloseRules.NeverClose(name));
        Assert.False(new AppUsage(name, null, 1, 1, 0, false, HasWindow: true).Closable);
    }

    // Requirement: APP-02
    [Fact]
    public void Only_an_app_with_a_window_is_offered_and_its_program_is_kept_for_Start_again()
    {
        var after = new[]
        {
            new ProcessSample(1, "notepad", 100, TimeSpan.Zero, "Notepad", HasWindow: true, ProgramPath: @"C:\Windows\System32\notepad.exe"),
            new ProcessSample(2, "helper", 100, TimeSpan.Zero, null),
            new ProcessSample(3, "notepad", 100, TimeSpan.Zero, "Notepad"),
        };
        var apps = AppUsageCalculator.Calculate(after, after, TimeSpan.FromSeconds(1), 4);
        var notepad = apps.Single(a => a.Name == "notepad");
        Assert.True(notepad.Closable);
        Assert.Equal(@"C:\Windows\System32\notepad.exe", notepad.ProgramPath);
        Assert.Equal(2, notepad.ProcessCount);
        Assert.False(apps.Single(a => a.Name == "helper").Closable);
    }

    [Theory]
    [InlineData(@"C:\Windows\System32\cmd.exe", true)]
    [InlineData(@"C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe", true)]
    [InlineData(@"C:\Program Files\PowerShell\7\pwsh.exe", true)]
    [InlineData(@"C:\Windows\System32\mshta.exe", true)]
    [InlineData(@"C:\Tools\script.bat", true)]
    [InlineData(@"C:\Windows\System32\notepad.exe", false)]
    [InlineData(@"C:\Program Files\App\App.EXE", false)]
    public void Start_again_never_starts_a_shell_or_script_host(string path, bool refused) =>
        Assert.Equal(refused, AppCloseRules.NeverStart(path));
}
