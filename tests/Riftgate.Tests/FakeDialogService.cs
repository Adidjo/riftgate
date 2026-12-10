using Riftgate.Models;
using Riftgate.Services;
using Riftgate.ViewModels;

namespace Riftgate.Tests;

/// <summary>
/// Ersatz für die echten Dialoge: Die Tests legen vorher fest, was "der Benutzer" antwortet.
/// </summary>
internal sealed class FakeDialogService : IDialogService
{
    /// <summary>Was im Verbindungsdialog passiert. Rückgabe true = "Speichern".</summary>
    public Func<ConnectionEditorViewModel, bool> OnEditConnection { get; set; } = _ => false;

    /// <summary>Antwort auf die Namensabfrage (null = Abbrechen).</summary>
    public string? NameAnswer { get; set; }

    /// <summary>Antwort auf Rückfragen wie "Löschen?".</summary>
    public bool ConfirmAnswer { get; set; } = true;

    /// <summary>Alle angezeigten Hinweise (Titel).</summary>
    public List<string> ShownMessages { get; } = [];

    public bool EditConnection(ConnectionEditorViewModel editor) => OnEditConnection(editor);

    public string? AskForName(string title, string label, string initialValue) => NameAnswer;

    public bool Confirm(string title, string message, string confirmText) => ConfirmAnswer;

    public void ShowMessage(string title, string message) => ShownMessages.Add(title);

    /// <summary>Das zuletzt "geöffnete" Einstellungsfenster.</summary>
    public SettingsViewModel? ShownSettings { get; private set; }

    public void ShowSettings(SettingsViewModel settings) => ShownSettings = settings;
}

/// <summary>Merkt sich, was zuletzt gespeichert wurde, statt eine Datei zu schreiben.</summary>
internal sealed class FakeSaver
{
    public int SaveCount { get; private set; }

    public IReadOnlyList<TreeNode>? LastSaved { get; private set; }

    public void Save(IReadOnlyList<TreeNode> items)
    {
        SaveCount++;
        LastSaved = items;
    }
}
