using Riftgate.ViewModels;

namespace Riftgate.Services;

/// <summary>
/// Öffnet Dialoge. Als Schnittstelle, damit die ViewModels keine Fenster kennen müssen
/// und in den Tests ein Ersatz ohne echte Fenster verwendet werden kann.
/// </summary>
public interface IDialogService
{
    /// <summary>Zeigt den Verbindungsdialog. True, wenn der Benutzer "Speichern" gewählt hat.</summary>
    bool EditConnection(ConnectionEditorViewModel editor);

    /// <summary>Fragt nach einem Namen (neuer Ordner, Umbenennen). Null bei Abbrechen.</summary>
    string? AskForName(string title, string label, string initialValue);

    /// <summary>Sicherheitsabfrage, z. B. vor dem Löschen. True bei Bestätigung.</summary>
    bool Confirm(string title, string message, string confirmText);

    /// <summary>Zeigt einen Hinweis mit nur einem OK-Knopf.</summary>
    void ShowMessage(string title, string message);

    /// <summary>Zeigt das Einstellungsfenster (Änderungen wirken sofort).</summary>
    void ShowSettings(SettingsViewModel settings);
}
