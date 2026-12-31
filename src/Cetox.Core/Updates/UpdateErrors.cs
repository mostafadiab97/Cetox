using System.Net;
using System.Net.Http;
using System.Net.Sockets;

namespace Cetox.Core.Updates;

public enum UpdateProblem
{
    /// <summary>GitHub was not reached: no connection, or something on the way does not let Cetox through.</summary>
    NoConnection,

    /// <summary>The company's proxy asks for a sign-in Cetox does not have.</summary>
    Proxy,

    TimedOut,

    /// <summary>GitHub answers only so many questions an hour from one address.</summary>
    TooManyRequests,

    /// <summary>GitHub answered with an error of its own.</summary>
    ServerProblem,

    DiskFull,

    /// <summary>Anything else; the details are in the diagnostic log on this PC.</summary>
    Other,
}

/// <summary>
/// Why checking for or downloading an update failed, as one of a few fixed reasons (review X-09). Windows' own message
/// can name a company's proxy server, so it is never shown or put into the banner; it goes to the diagnostic log only,
/// whose copy hides server names.
/// </summary>
public static class UpdateErrors
{
    private const int DiskFullCode = unchecked((int)0x80070070), HandleDiskFullCode = unchecked((int)0x80070027);

    public static UpdateProblem Classify(Exception error)
    {
        for (var e = error; e is not null; e = e is AggregateException { InnerExceptions.Count: > 0 } many ? many.InnerExceptions[0] : e.InnerException)
        {
            switch (e)
            {
                case HttpRequestException { StatusCode: HttpStatusCode.ProxyAuthenticationRequired }:
                case HttpRequestException { HttpRequestError: HttpRequestError.ProxyTunnelError }:
                    return UpdateProblem.Proxy;
                case HttpRequestException { StatusCode: HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests }:
                    return UpdateProblem.TooManyRequests;
                case HttpRequestException { StatusCode: not null }:
                    return UpdateProblem.ServerProblem;
                case TimeoutException or OperationCanceledException:
                    return UpdateProblem.TimedOut;
                case IOException when e.HResult is DiskFullCode or HandleDiskFullCode:
                    return UpdateProblem.DiskFull;
                case SocketException { SocketErrorCode: SocketError.TimedOut }:
                    return UpdateProblem.TimedOut;
                case SocketException:
                    return UpdateProblem.NoConnection;
                case HttpRequestException when e.InnerException is null:
                    return UpdateProblem.NoConnection;
            }
        }
        // An HTTP error whose cause said nothing more (a refused certificate, for example) is still a failed connection.
        return error is HttpRequestException ? UpdateProblem.NoConnection : UpdateProblem.Other;
    }

    public static string Reason(TextSet t, Exception error) => t.UpdateProblem(Classify(error));
}
