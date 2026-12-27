using System.Globalization;
using System.Runtime.CompilerServices;

namespace Cetox.Core.Tests;

/// <summary>CETOX_CULTURE (CI): all tests run with that region's numbers, dates and calendar (second review R-12).</summary>
internal static class Culture
{
    [ModuleInitializer]
    internal static void Use()
    {
        if (Environment.GetEnvironmentVariable("CETOX_CULTURE") is not { Length: > 0 } name) return;
        var culture = CultureInfo.GetCultureInfo(name);
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = culture;
    }
}
