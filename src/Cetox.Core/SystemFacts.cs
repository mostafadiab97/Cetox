using System.Globalization;
using System.Text;

namespace Cetox.Core;

/// <summary>What Windows says about itself. Any part may be missing (null) when it could not be read.</summary>
public sealed record WindowsFacts(string? ProductName, string? DisplayVersion, string? Build, int? UpdateRevision);

/// <summary>One drive. <see cref="Error"/> is set when the drive could not be read; sizes are then null.</summary>
public sealed record DriveFacts(string Name, long? TotalBytes, long? FreeBytes, string? Error = null)
{
    public double? PercentFree => TotalBytes is > 0 && FreeBytes is not null ? 100.0 * FreeBytes.Value / TotalBytes.Value : null;
}

public static class WindowsNaming
{
    /// <summary>
    /// Windows 11 still reports "Windows 10 …" as its product name in the registry; build 22000 and later is Windows 11.
    /// </summary>
    public static string? FriendlyName(string? productName, string? build)
    {
        if (productName is null) return null;
        if (int.TryParse(build, NumberStyles.Integer, CultureInfo.InvariantCulture, out var b) && b >= 22000
            && productName.StartsWith("Windows 10", StringComparison.Ordinal))
            return "Windows 11" + productName["Windows 10".Length..];
        return productName;
    }

    /// <summary>"26100.4000", or the build alone, or null.</summary>
    public static string? FullBuild(string? build, int? updateRevision) =>
        build is null ? null : updateRevision is null ? build : $"{build}.{updateRevision.Value.ToString(CultureInfo.InvariantCulture)}";
}

public static class SizeFormat
{
    private static readonly string[] Units = ["bytes", "KB", "MB", "GB", "TB", "PB"];

    /// <summary>Binary units (1 KB = 1024 bytes), as Windows Explorer shows them: "476.9 GB".</summary>
    public static string Bytes(long bytes)
    {
        if (bytes < 0) throw new ArgumentOutOfRangeException(nameof(bytes), "A size cannot be negative.");
        if (bytes < 1024) return $"{bytes.ToString(CultureInfo.InvariantCulture)} bytes";
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < Units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return $"{value.ToString("0.0", CultureInfo.InvariantCulture)} {Units[unit]}";
    }
}

/// <summary>
/// The text behind "Copy results". It holds only what it is given: no PC name, user name or path (P-002),
/// because the owner pastes it into chats and tickets.
/// </summary>
public static class SmokeReport
{
    public static string Build(TextSet t, string appVersion, DateTimeOffset time, WindowsFacts windows, IReadOnlyList<DriveFacts> drives)
    {
        var sb = new StringBuilder();
        sb.AppendLine(t.ReportHeading);
        sb.AppendLine($"{t.ReportVersion}: {appVersion}");
        sb.AppendLine($"{t.ReportTime}: {time.ToString("yyyy-MM-dd HH:mm zzz", CultureInfo.InvariantCulture)}");
        sb.AppendLine();
        sb.AppendLine(t.WindowsHeading);
        sb.AppendLine($"  {t.EditionLabel}: {WindowsNaming.FriendlyName(windows.ProductName, windows.Build) ?? t.Unknown}");
        sb.AppendLine($"  {t.VersionLabel}: {windows.DisplayVersion ?? t.Unknown}");
        sb.AppendLine($"  {t.BuildLabel}: {WindowsNaming.FullBuild(windows.Build, windows.UpdateRevision) ?? t.Unknown}");
        sb.AppendLine();
        sb.AppendLine(t.DrivesHeading);
        foreach (var d in drives) sb.AppendLine($"  {d.Name} {DriveLine(t, d)}");
        return sb.ToString();
    }

    public static string DriveLine(TextSet t, DriveFacts d) =>
        d.Error is not null || d.TotalBytes is null || d.FreeBytes is null || d.PercentFree is null
            ? t.DriveUnreadable
            : t.FreeOfTotal(SizeFormat.Bytes(d.FreeBytes.Value), SizeFormat.Bytes(d.TotalBytes.Value), d.PercentFree.Value);
}
