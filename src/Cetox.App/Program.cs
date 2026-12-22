using Velopack;

namespace Cetox.App;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // The administrator helper (FR-16) first, before Velopack: started by Cetox itself with Windows' prompt; one job,
        // no window, then it ends. Velopack must never apply an update or write its log while elevated (review 0.9, 7).
        if (Cetox.Windows.AdminHelper.Wants(args))
        {
            Environment.Exit(Cetox.Windows.AdminHelper.Run(args));
            return;
        }

        // Must run first: Velopack's installer and updater call the app with their own arguments (install, update,
        // uninstall hooks) and expect it to handle them and exit at once.
        // Uninstalling removes the opt-in sign-in check too, so no broken startup entry is left behind (review 0.3, 8).
        // An update is installed only after the user said yes (D-048): Velopack would otherwise apply a downloaded but
        // not yet applied update at the next start without asking (its default; inbox 66).
        VelopackApp.Build()
            .SetAutoApplyOnStartup(false)
            .OnBeforeUninstallFastCallback(_ => Cetox.Windows.SignInCheck.Set(false, ""))
            .Run();


        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
