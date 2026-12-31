using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Cetox.Core.Actions;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>The pipe the window opens for the administrator helper (D-056, review 0.10, 5): owned by this account,
/// open only to this account and administrators, one instance, and accepted by the helper's own owner check.</summary>
public sealed class AdminPipeTests
{
    [Fact]
    public async Task The_pipe_is_owned_by_this_account_and_open_only_to_it_and_administrators()
    {
        var name = "cetox-admin-" + Guid.NewGuid().ToString("N");
        using var server = AdminBridge.CreatePipe(name);
        using var me = WindowsIdentity.GetCurrent();
        var acl = server.GetAccessControl();
        Assert.Equal(me.User, acl.GetOwner(typeof(SecurityIdentifier)));
        var rules = acl.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<PipeAccessRule>().ToList();
        var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        Assert.All(rules, r => Assert.True(r.IdentityReference.Equals(me.User) || r.IdentityReference.Equals(administrators),
            $"unexpected entry for {r.IdentityReference}"));
        Assert.Contains(rules, r => r.IdentityReference.Equals(administrators) && r.AccessControlType == AccessControlType.Allow);

        var waiting = server.WaitForConnectionAsync();
        using var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.None, TokenImpersonationLevel.Identification);
        await client.ConnectAsync(5000);
        await waiting.WaitAsync(TimeSpan.FromSeconds(5));
        var owner = (SecurityIdentifier)client.GetAccessControl().GetOwner(typeof(SecurityIdentifier))!;
        Assert.True(AdminProtocol.PipeOwnerAccepted(owner.Value, me.User!.Value, me.Owner?.Value, me.User.Value));
        // Only the program that was started is talked to, not another one of this user that connected first (second review).
        using (var self = System.Diagnostics.Process.GetCurrentProcess()) Assert.True(AdminBridge.ClientIs(server, self));
        using (var other = System.Diagnostics.Process.GetProcessesByName("explorer").Concat(System.Diagnostics.Process.GetProcessesByName("svchost")).First())
            Assert.False(AdminBridge.ClientIs(server, other));
        Assert.Throws<IOException>(() => AdminBridge.CreatePipe(name).Dispose()); // never a second pipe of that name
    }
}
