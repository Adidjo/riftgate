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

    /// <summary>Alle gestellten Rückfragen (Titel und ob "Abbrechen" vorausgewählt war).</summary>
    public List<(string Title, bool CancelIsDefault)> AskedConfirmations { get; } = [];

    /// <summary>Texte aller Sicherheitsabfragen.</summary>
    public List<string> ConfirmMessages { get; } = [];

    public bool Confirm(string title, string message, string confirmText, bool cancelIsDefault = false)
    {
        AskedConfirmations.Add((title, cancelIsDefault));
        ConfirmMessages.Add(message);
        return ConfirmAnswer;
    }

    /// <summary>Antwort auf die Passwortabfrage (null = Abbrechen).</summary>
    public byte[]? PasswordAnswer { get; set; }

    public byte[]? AskForPassword(string title, string label) => PasswordAnswer;

    public void ShowMessage(string title, string message)
    {
        ShownMessages.Add(title);
        ShownMessageTexts.Add(message);
    }

    /// <summary>Alle angezeigten Hinweise (Text).</summary>
    public List<string> ShownMessageTexts { get; } = [];

    /// <summary>Antwort auf Rückfragen mit drei Möglichkeiten (z. B. Ersetzen/Hinzufügen).</summary>
    public DialogChoice ChoiceAnswer { get; set; } = DialogChoice.Primary;

    /// <summary>Wie oft eine Rückfrage mit drei Möglichkeiten kam.</summary>
    public int ChoiceCount { get; private set; }

    public DialogChoice Choose(string title, string message, string primaryText, string secondaryText)
    {
        ChoiceCount++;
        return ChoiceAnswer;
    }

    /// <summary>Antwort auf die Export-Optionen (null = Abbrechen). Das Passwort wird bei jedem Aufruf neu kopiert.</summary>
    public string? ExportMasterPassword { get; set; } = "Umzug-2026!";

    public bool ExportCanceled { get; set; }

    public ExportOptions? AskExportOptions() =>
        ExportCanceled ? null : new ExportOptions(ExportMasterPassword is null ? null : System.Text.Encoding.UTF8.GetBytes(ExportMasterPassword));

    /// <summary>Antworten auf die Master-Passwort-Abfrage beim Import, der Reihe nach (null = Abbrechen).</summary>
    public Queue<string?> ImportMasterPasswords { get; } = new();

    /// <summary>Bei jeder Abfrage: ob der Hinweis "falsches Passwort" gezeigt wurde.</summary>
    public List<bool> MasterPasswordWrongHints { get; } = [];

    public byte[]? AskMasterPassword(bool wasWrong)
    {
        MasterPasswordWrongHints.Add(wasWrong);
        var answer = ImportMasterPasswords.Count > 0 ? ImportMasterPasswords.Dequeue() : null;
        return answer is null ? null : System.Text.Encoding.UTF8.GetBytes(answer);
    }

    /// <summary>Antwort auf "Speichern unter" / "Öffnen" (null = Abbrechen).</summary>
    public string? FilePathAnswer { get; set; }

    public string? AskExportFilePath(string suggestedFileName) => FilePathAnswer;

    public string? AskImportFilePath() => FilePathAnswer;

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
