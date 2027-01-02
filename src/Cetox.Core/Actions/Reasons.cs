namespace Cetox.Core.Actions;

/// <summary>
/// Why a file, a batch or a step was left alone, as short keys (0.16.0, review S-01). The words stand in <see cref="Texts"/>
/// (<c>ReasonWords</c>), so they can be translated; the action log keeps the key. What is no key is shown as it is: a
/// message of Windows itself, or a sentence written to the log by Cetox 0.15 or older.
/// </summary>
public static class Reasons
{
    /// <summary>The log line could not be written first, so nothing was done.</summary>
    public const string Log = "log";

    public const string NotPlainPath = "not-plain-path";
    public const string PlaceNotPlain = "place-not-plain";
    public const string PlaceIsDrive = "place-is-drive";
    public const string PlaceTooGeneral = "place-too-general";
    public const string OutsidePlace = "outside-place";
    public const string ProtectedFolder = "protected-folder";
    public const string PlaceHoldsProtected = "place-holds-protected";
    public const string PersonalFolder = "personal-folder";
    public const string PlaceHoldsPersonal = "place-holds-personal";
    public const string MainFolder = "main-folder";
    public const string NotAdminPlace = "not-admin-place";
    public const string NotWindowsPlace = "not-windows-place";
    public const string OutsideAdminPlace = "outside-admin-place";
    public const string TooRecent = "too-recent";
    public const string PlanUnread = "plan-unread";
    public const string PlanNotConfirmed = "plan-not-confirmed";
    public const string PlanEmpty = "plan-empty";
    public const string PlanNotListed = "plan-not-listed";
    public const string PlanTwice = "plan-twice";
    public const string PlanWrongFields = "plan-wrong-fields";
    public const string LeftoversOnlyBin = "leftovers-only-bin";
    public const string NotLeftover = "not-leftover";
    public const string FolderNowInUse = "folder-now-in-use";
    public const string PlanChanged = "plan-changed";
    public const string LeftoversOtherBin = "leftovers-other-bin";
    public const string BinTooSmall = "bin-too-small";
    public const string NotStartupEntry = "not-startup-entry";
    public const string HelperNotStarted = "helper-not-started";
    public const string HelperNotStartedByWindows = "helper-not-started-by-windows";
    public const string HelperStopped = "helper-stopped";
    public const string HelperSilent = "helper-silent";
    public const string HelperIdle = "helper-idle";
    public const string HelperStranger = "helper-stranger";
    public const string HelperNoRights = "helper-no-rights";
    public const string HelperBadCommand = "helper-bad-command";
    public const string HelperStoppedUnknown = "helper-stopped-unknown";
    public const string NoAnswerFor = "no-answer-for";
    public const string ListUnread = "list-unread";
    public const string ResultUnread = "result-unread";
    public const string NoProgramFile = "no-program-file";
    public const string RunsFromTemp = "runs-from-temp";
    public const string NotDriverName = "not-driver-name";
    public const string BatchBroken = "batch-broken";
    public const string NoCopyNamed = "no-copy-named";
    public const string HoldingFull = "holding-full";
    /// <summary>Whether a reason is one of Cetox's own (a key), not a message of Windows.</summary>
    public static bool IsKey(string? reason) => reason is { Length: > 0 } && Split(reason).Key is { Length: > 0 } key && key.All(c => c is (>= 'a' and <= 'z') or '-');

    /// <summary>Reasons after which the file may be gone, or its state is not known: never "left alone" (review part 2, 1).</summary>
    public static bool MayBeGone(string? reason) => reason is not null && Split(reason).Key is BinLost or HelperStoppedUnknown or NoAnswerFor or ResultUnread
        or StoppedNotSeen or HeldMissing or GoneFromHolding or CopyKeptAs;

    public const string KeeperGone = "keeper-gone";
    public const string KeeperChanged = "keeper-changed";
    public const string KeeperUnread = "keeper-unread";
    public const string KeeperDiffers = "keeper-differs";
    public const string HeldNameTaken = "held-name-taken";
    public const string StoppedBeforeFile = "stopped-before-file";
    public const string RemovedBeforeStop = "removed-before-stop";
    public const string StoppedNotSeen = "stopped-not-seen";
    public const string PathTooLong = "path-too-long";
    public const string TargetElsewhere = "target-elsewhere";
    public const string CopyLength = "copy-length";
    public const string HeldNotOurs = "held-not-ours";
    public const string CopyDiffers = "copy-differs";
    public const string StopWhileCopying = "stop-while-copying";
    public const string Changed = "changed";
    public const string HardLinks = "hard-links";
    public const string OnlineOnly = "online-only";
    public const string Elsewhere = "elsewhere";
    public const string BinLost = "bin-lost";
    public const string BinWouldDelete = "bin-would-delete";
    public const string BatchNotFound = "batch-not-found";
    public const string NewerFile = "newer-file";
    public const string NoFingerprint = "no-fingerprint";
    public const string HeldMissing = "held-missing";
    public const string StopBeforeBatch = "stop-before-batch";
    public const string RemovedFromHolding = "removed-from-holding";
    public const string GoneFromHolding = "gone-from-holding";
    public const string HeldChanged = "held-changed";
    public const string NotMoved = "not-moved";
    public const string NotInHolding = "not-in-holding";
    public const string RestoredBeforeStop = "restored-before-stop";
    public const string NoteBatch = "note-batch";
    public const string NoteListSetRight = "note-list-set-right";
    public const string NoteRestore = "note-restore";
    public const string NoteRemoval = "note-removal";

    public const string NoteHelperStopped = "admin-helper-stopped";
    public const string NoteRestored = "restored";

    // With a value after the bar: a name, a drive or a code.
    public const string RestoredAs = "restored-as";
    public const string CopyKeptAs = "copy-kept-as";
    public const string DriveFull = "drive-full";
    public const string BinCode = "bin-code";
    public const string NotOldDriver = "not-old-driver";
    public const string DevicesUnread = "devices-unread";

    /// <summary>A key with its value: "restored-as|name.txt".</summary>
    public static string With(string key, string value) => key + "|" + value;

    /// <summary>The key and its value ("" without one).</summary>
    public static (string Key, string Value) Split(string reason) =>
        reason.IndexOf('|') is var bar and >= 0 ? (reason[..bar], reason[(bar + 1)..]) : (reason, "");
}
