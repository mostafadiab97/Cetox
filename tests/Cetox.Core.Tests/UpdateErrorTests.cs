using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using Cetox.Core.Updates;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Update errors in a few fixed words (review X-09): Windows' own message can name a company's proxy.</summary>
public sealed class UpdateErrorTests
{
    private const string Secret = "proxy.contoso.example";

    public static TheoryData<Exception, UpdateProblem> Errors() => new()
    {
        { new HttpRequestException($"No such host is known. ({Secret}:8080)", new SocketException((int)SocketError.HostNotFound)), UpdateProblem.NoConnection },
        { new HttpRequestException(HttpRequestError.ProxyTunnelError, $"The proxy tunnel request to proxy 'http://{Secret}:8080/' failed"), UpdateProblem.Proxy },
        { new HttpRequestException($"{Secret}", null, HttpStatusCode.ProxyAuthenticationRequired), UpdateProblem.Proxy },
        { new HttpRequestException($"{Secret}", null, HttpStatusCode.Forbidden), UpdateProblem.TooManyRequests },
        { new HttpRequestException($"{Secret}", null, HttpStatusCode.BadGateway), UpdateProblem.ServerProblem },
        { new TaskCanceledException($"{Secret}"), UpdateProblem.TimedOut },
        { new AggregateException(new HttpRequestException($"{Secret}", new SocketException((int)SocketError.ConnectionRefused))), UpdateProblem.NoConnection },
        { new HttpRequestException($"SSL {Secret}", new InvalidOperationException(Secret)), UpdateProblem.NoConnection },
        { new IOException($"There is not enough space on the disk. {Secret}", unchecked((int)0x80070070)), UpdateProblem.DiskFull },
        { new InvalidOperationException($"{Secret}"), UpdateProblem.Other },
    };

    [Theory]
    [MemberData(nameof(Errors))]
    public void Each_error_has_plain_words_without_the_raw_message(Exception error, UpdateProblem expected)
    {
        ArgumentNullException.ThrowIfNull(error);
        Assert.Equal(expected, UpdateErrors.Classify(error));
        var said = Texts.English.UpdateFailed(UpdateErrors.Reason(Texts.English, error));
        Assert.DoesNotContain(Secret, said, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("..", said, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_reason_has_words_of_its_own() =>
        Assert.Equal(Enum.GetValues<UpdateProblem>().Length, Enum.GetValues<UpdateProblem>().Select(p => Texts.English.UpdateProblem(p)).Distinct().Count());
}
