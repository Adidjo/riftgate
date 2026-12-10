using System.Globalization;

namespace Riftgate.Services;

/// <summary>
/// Sprache der Oberfläche: Deutsch oder Englisch, standardmässig wie Windows.
/// </summary>
/// <remarks>
/// Die Texte stehen in Resources/Strings.resx (Englisch) und Strings.de.resx (Deutsch).
/// .NET wählt die Datei anhand von <see cref="CultureInfo.CurrentUICulture"/>. Die Sprache wird
/// einmal beim Start gesetzt; ein Wechsel wirkt nach einem Neustart.
/// </remarks>
public static class LanguageService
{
    /// <summary>Kürzel für Deutsch in settings.json.</summary>
    public const string German = "de";

    /// <summary>Kürzel für Englisch in settings.json.</summary>
    public const string English = "en";

    /// <summary>
    /// Normalisiert eine gespeicherte Sprache: "de", "en" oder null (= wie Windows).
    /// Unbekannte Werte (z. B. von Hand eingetragen) gelten als "wie Windows".
    /// </summary>
    public static string? Normalize(string? language) => language switch
    {
        German or English => language,
        _ => null,
    };

    /// <summary>
    /// Setzt die Sprache für die ganze App. Muss vor dem ersten Fenster aufgerufen werden.
    /// Bei null bleibt die Sprache von Windows (Deutsch, sonst Englisch als Rückfall).
    /// </summary>
    public static void Apply(string? language)
    {
        language = Normalize(language);
        if (language is null)
        {
            Log.Info($"Sprache: wie Windows ({CultureInfo.CurrentUICulture.Name})");
            return;
        }

        // Nur die Sprache der Texte (UICulture) umstellen. Datums- und Zahlenformate bleiben wie in Windows.
        var culture = CultureInfo.GetCultureInfo(language);
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Log.Info($"Sprache: {language}");
    }
}
