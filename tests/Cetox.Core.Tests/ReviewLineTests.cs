using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Review F-06, U-04: the file name is always shown first and whole; the folder shortened after it.</summary>
public sealed class ReviewLineTests
{
    [Theory]
    [InlineData(@"C:\Users\Alex\AppData\Local\Temp\sub\deeper\old file.tmp", @"C:\Users\Alex\AppData\Local\Temp", "old file.tmp", @"Temp\sub\deeper")]
    [InlineData(@"C:\Users\Alex\AppData\Local\Temp\a.log", @"C:\Users\Alex\AppData\Local\Temp", "a.log", "Temp")]
    [InlineData(@"C:\Users\Alex\Downloads\setup.exe", null, "setup.exe", @"C:\Users\Alex\Downloads")]
    [InlineData(@"C:\Users\Alex\AppData\Local\Google\Chrome\User Data\Default\Service Worker\CacheStorage\abc\index", null, "index",
        @"C:\Users\…\Service Worker\CacheStorage\abc")]
    public void Name_first_then_the_folder_shortened(string path, string? root, string name, string folder)
    {
        Assert.Equal($"    1.0 MB   {name}", ReviewLine.Shown("1.0 MB", path));
        Assert.Equal(folder, ReviewLine.Where(path, root));
        Assert.True(ReviewLine.Where(path, root).Length <= ReviewLine.FolderWidth);
    }
}
