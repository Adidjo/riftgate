using System.Globalization;
using System.Runtime.CompilerServices;

namespace Riftgate.Tests;

/// <summary>
/// Stellt die Tests fest auf Deutsch, damit die erwarteten Texte auf jedem PC stimmen
/// (unabhängig von der Windows-Sprache des Rechners, auf dem die Tests laufen).
/// </summary>
internal static class TestCulture
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        var german = CultureInfo.GetCultureInfo("de-CH");
        CultureInfo.DefaultThreadCurrentCulture = german;
        CultureInfo.DefaultThreadCurrentUICulture = german;
        CultureInfo.CurrentCulture = german;
        CultureInfo.CurrentUICulture = german;
    }
}
