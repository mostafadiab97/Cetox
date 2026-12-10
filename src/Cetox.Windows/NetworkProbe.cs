using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using Cetox.Core.Status;

namespace Cetox.Windows;

/// <summary>
/// The network checks. Opt-in (FR-19): nothing here runs until the user presses "Check network". It looks up one name
/// and fetches Microsoft's connectivity test page, the same one Windows uses for its own "internet access" icon.
/// </summary>
public static class NetworkProbe
{
    public const string TestHost = "www.msftconnecttest.com";
    public const string TestUrl = "http://www.msftconnecttest.com/connecttest.txt";
    public const string TestAnswer = "Microsoft Connect Test";

    private static readonly string[] VpnWords = ["VPN", "WireGuard", "AnyConnect", "GlobalProtect", "Fortinet", "Pulse", "Zscaler", "OpenVPN", "TAP-Windows"];

    public static async Task<NetworkFacts> CheckAsync(CancellationToken cancel = default)
    {
        var up = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback
                && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
            .ToList();
        var vpn = up.FirstOrDefault(n => n.NetworkInterfaceType == NetworkInterfaceType.Ppp
            || VpnWords.Any(w => n.Description.Contains(w, StringComparison.OrdinalIgnoreCase)));
        var adapter = up.Where(n => n != vpn && n.GetIPProperties().GatewayAddresses.Count > 0)
            .Select(n => n.NetworkInterfaceType switch
            {
                NetworkInterfaceType.Wireless80211 => "Wi-Fi",
                NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet or NetworkInterfaceType.FastEthernetT => "Ethernet",
                _ => n.Name,
            }).FirstOrDefault();

        TimeSpan? dns = null;
        try
        {
            var watch = Stopwatch.StartNew();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            await Dns.GetHostAddressesAsync(TestHost, timeout.Token).ConfigureAwait(false);
            dns = watch.Elapsed;
        }
        catch (Exception ex) when (ex is System.Net.Sockets.SocketException or OperationCanceledException)
        {
        }

        bool? reached;
        string? error = null;
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) }; // uses the Windows proxy settings
            var text = await http.GetStringAsync(new Uri(TestUrl), cancel).ConfigureAwait(false);
            reached = text.StartsWith(TestAnswer, StringComparison.Ordinal);
            if (reached == false) error = "a login page or filter answered instead";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            reached = false;
            error = ex is TaskCanceledException ? "no answer within 8 seconds" : ex.Message;
        }

        return new NetworkFacts(adapter, vpn?.Description, UsesProxy(), dns, reached, error);
    }

    /// <summary>A proxy or automatic proxy script set in the Windows settings of this user.</summary>
    private static bool? UsesProxy()
    {
        var config = new ProxyConfig();
        try
        {
            if (!WinHttpGetIEProxyConfigForCurrentUser(ref config)) return null;
            return config.AutoDetect || config.AutoConfigUrl != IntPtr.Zero || config.Proxy != IntPtr.Zero;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
        finally
        {
            if (config.AutoConfigUrl != IntPtr.Zero) Marshal.FreeHGlobal(config.AutoConfigUrl);
            if (config.Proxy != IntPtr.Zero) Marshal.FreeHGlobal(config.Proxy);
            if (config.ProxyBypass != IntPtr.Zero) Marshal.FreeHGlobal(config.ProxyBypass);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProxyConfig
    {
        [MarshalAs(UnmanagedType.Bool)] public bool AutoDetect;
        public IntPtr AutoConfigUrl;
        public IntPtr Proxy;
        public IntPtr ProxyBypass;
    }

    [DllImport("winhttp.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WinHttpGetIEProxyConfigForCurrentUser(ref ProxyConfig config);
}
