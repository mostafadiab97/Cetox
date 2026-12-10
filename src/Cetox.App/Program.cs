using Velopack;

namespace Cetox.App;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Must run first: Velopack's installer and updater call the app with their own arguments (install, update,
        // uninstall hooks) and expect it to handle them and exit at once.
        // Uninstalling removes the opt-in sign-in check too, so no broken startup entry is left behind (review 0.3, 8).
        VelopackApp.Build()
            .OnBeforeUninstallFastCallback(_ => Cetox.Windows.SignInCheck.Set(false, ""))
            .Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
