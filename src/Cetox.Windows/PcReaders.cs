using Cetox.Core;
using Cetox.Core.Cleanup;
using Cetox.Core.Hardware;
using Cetox.Core.Processes;
using Cetox.Core.Startup;
using Cetox.Core.Status;

namespace Cetox.Windows;

/// <summary>
/// Where the pages get their facts: this PC, or the invented Example PC of the website pictures (D-055). Chosen once at
/// start (second review S-06), so the readers themselves and the code that moves and deletes files never ask which it is.
/// </summary>
public sealed record PcReaders
{
    public required Func<WindowsFacts> Windows { get; init; }
    public required Func<(long Total, long Available)?> Memory { get; init; }
    public required Func<IReadOnlyList<DriveFacts>> Drives { get; init; }
    public required Func<IReadOnlyList<StartupItem>> Startup { get; init; }
    public required Func<TimeSpan, Task<IReadOnlyList<AppUsage>>> Running { get; init; }

    /// <summary>The look of the Clean up page; the last value is the smallest size of single duplicates (DUP-10).</summary>
    public required Func<IProgress<CleanupItem>?, CancellationToken, long, Task<IReadOnlyList<CleanupItem>>> Cleanup { get; init; }

    public required Func<IReadOnlyList<string>> AwayUserFolders { get; init; }

    /// <summary>Null: this PC has no Windows status of its own (the Example PC).</summary>
    public required Func<Task<StatusFacts>>? Status { get; init; }

    public required Func<Task<IReadOnlyList<DriveForAdvice>?>> DrivesForAdvice { get; init; }

    /// <summary>The action log. The Example PC's takes no line, so no action can run there (L-04: no log line, no action).</summary>
    public required Func<ActionLogFile> ActionLog { get; init; }

    public required Func<ActionLogFile, HoldingStore> Holding { get; init; }

    public static PcReaders ThisPc { get; } = new()
    {
        Windows = WindowsProbe.ReadWindows,
        Memory = WindowsProbe.ReadMemory,
        Drives = WindowsProbe.ReadDrives,
        Startup = StartupProbe.Read,
        Running = interval => ProcessProbe.MeasureAsync(interval),
        Cleanup = CleanupProbe.MeasureAllAsync,
        AwayUserFolders = CleanupProbe.AwayUserFolders,
        Status = StatusProbe.ReadAllAsync,
        DrivesForAdvice = StatusProbe.ReadDrivesForAdviceAsync,
        ActionLog = ActionLogFile.ForCurrentUser,
        Holding = HoldingStore.ForCurrentUser,
    };
}
