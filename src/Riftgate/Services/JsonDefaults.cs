using System.Text.Json;
using System.Text.Json.Serialization;

namespace Riftgate.Services;

/// <summary>
/// Gemeinsame JSON-Einstellungen für alle Dateien der App.
/// </summary>
internal static class JsonDefaults
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        // camelCase wie in JSON üblich, eingerückt damit die Datei lesbar bleibt
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,

        // Leere Felder (z. B. kein Passwort) gar nicht erst schreiben
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,

        // Das Feld "type" darf beim Laden auch weiter hinten stehen (z. B. nach Handbearbeitung)
        AllowOutOfOrderMetadataProperties = true,
    };
}
