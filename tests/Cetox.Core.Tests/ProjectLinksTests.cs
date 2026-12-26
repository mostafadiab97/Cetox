using Cetox.Core.Updates;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>D-063: the public pages come only from a plain "owner/repo" update source.</summary>
public sealed class ProjectLinksTests
{
    [Fact]
    public void A_plain_source_makes_the_three_links()
    {
        Assert.Equal("https://github.com/Some-Owner/cetox/issues/new", ProjectLinks.NewIssue("Some-Owner/cetox"));
        Assert.Equal("https://github.com/Some-Owner/cetox/releases", ProjectLinks.Releases("Some-Owner/cetox"));
        Assert.Equal("https://some-owner.github.io/cetox/", ProjectLinks.Website("Some-Owner/cetox"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("cetox")]
    [InlineData("a/b/c")]
    [InlineData("owner/../x")]
    [InlineData("owner/.")]
    [InlineData("owner/..")]
    [InlineData("owner/repo?x=1")]
    [InlineData("https://evil.example/owner/repo")]
    [InlineData("-owner/repo")]
    [InlineData("owner/repo#x")]
    public void Anything_else_makes_no_link(string? source)
    {
        Assert.Null(ProjectLinks.NewIssue(source));
        Assert.Null(ProjectLinks.Releases(source));
        Assert.Null(ProjectLinks.Website(source));
    }
}
