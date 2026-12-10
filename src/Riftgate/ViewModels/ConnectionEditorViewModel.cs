using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Riftgate.Models;
using Riftgate.Services;

namespace Riftgate.ViewModels;

/// <summary>
/// Inhalt des Dialogs "Neue Verbindung" / "Verbindung bearbeiten".
/// Arbeitet auf einer Kopie der Werte; erst <see cref="ApplyTo"/> schreibt sie ins Model.
/// </summary>
/// <remarks>
/// Passwort: Das gespeicherte Passwort wird nie angezeigt. Der Dialog bietet nur
/// "Passwort ändern" und "Passwort entfernen". Ein neu eingegebenes Passwort wird über
/// <see cref="SetNewPassword"/> sofort verschlüsselt; hier liegt nie ein Klartext-Passwort.
/// </remarks>
public sealed partial class ConnectionEditorViewModel : ObservableObject
{
    private const int DefaultRdpPort = 3389;
    private const int DefaultSshPort = 22;

    private readonly byte[]? _storedPassword;
    private byte[]? _newEncryptedPassword;

    /// <summary>Dialog für eine neue Verbindung.</summary>
    public ConnectionEditorViewModel()
    {
        WindowTitle = "Neue Verbindung";
        PortText = DefaultRdpPort.ToString();
    }

    /// <summary>Dialog zum Bearbeiten einer bestehenden Verbindung.</summary>
    public ConnectionEditorViewModel(ConnectionNode existing)
    {
        WindowTitle = "Verbindung bearbeiten";
        Name = existing.Name;
        IsSsh = existing.Protocol == Protocol.Ssh;
        Host = existing.Host;
        PortText = existing.Port.ToString();
        UserName = existing.UserName;
        Domain = existing.Domain;
        Notes = existing.Notes;

        _storedPassword = existing.EncryptedPassword;
        IsPasswordUnreadable = existing.IsPasswordUnreadable;
    }

    public string WindowTitle { get; }

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    /// <summary>Protokoll als Schalter: false = RDP, true = SSH.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRdp))]
    public partial bool IsSsh { get; set; }

    /// <summary>Gegenstück zu <see cref="IsSsh"/> für den RDP-Auswahlknopf.</summary>
    public bool IsRdp
    {
        get => !IsSsh;
        set => IsSsh = !value;
    }

    [ObservableProperty]
    public partial string Host { get; set; } = string.Empty;

    /// <summary>Port als Text, damit auch eine ungültige Eingabe angezeigt und gemeldet werden kann.</summary>
    [ObservableProperty]
    public partial string PortText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string UserName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Domain { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Notes { get; set; } = string.Empty;

    /// <summary>Fehlermeldung unten im Dialog, z. B. "Bitte einen Host eingeben".</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; set; }

    /// <summary>Ob eine Fehlermeldung angezeigt werden soll.</summary>
    public bool HasError => ErrorMessage is not null;

    /// <summary>Gespeichertes Passwort kann auf diesem PC nicht entschlüsselt werden.</summary>
    public bool IsPasswordUnreadable { get; }

    /// <summary>Der Benutzer hat "Passwort entfernen" gewählt.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowStoredPasswordInfo), nameof(ShowPasswordInput))]
    public partial bool IsRemoveRequested { get; set; }

    /// <summary>Der Benutzer hat "Passwort ändern" gewählt.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowStoredPasswordInfo), nameof(ShowPasswordInput))]
    public partial bool IsChangeRequested { get; set; }

    /// <summary>Zeigt "Passwort gespeichert" mit den Knöpfen "Ändern" und "Entfernen".</summary>
    public bool ShowStoredPasswordInfo =>
        _storedPassword is { Length: > 0 } && !IsPasswordUnreadable && !IsChangeRequested && !IsRemoveRequested;

    /// <summary>Zeigt das Passwortfeld (neue Verbindung, kein Passwort, ändern oder unlesbar).</summary>
    public bool ShowPasswordInput => !ShowStoredPasswordInfo;

    [RelayCommand]
    private void ChangePassword() => IsChangeRequested = true;

    [RelayCommand]
    private void RemovePassword() => IsRemoveRequested = true;

    /// <summary>
    /// Übernimmt das Passwort aus der PasswordBox und verschlüsselt es sofort.
    /// Ein leerer Text bedeutet "kein neues Passwort eingegeben".
    /// </summary>
    public void SetNewPassword(string password)
    {
        _newEncryptedPassword = string.IsNullOrEmpty(password) ? null : CredentialProtector.Protect(password);
    }

    /// <summary>Beim Wechsel RDP/SSH den Standard-Port mitwechseln, wenn noch der alte Standard drinsteht.</summary>
    partial void OnIsSshChanged(bool value)
    {
        var (oldDefault, newDefault) = value ? (DefaultRdpPort, DefaultSshPort) : (DefaultSshPort, DefaultRdpPort);
        if (string.IsNullOrWhiteSpace(PortText) || PortText.Trim() == oldDefault.ToString())
        {
            PortText = newDefault.ToString();
        }
    }

    /// <summary>Prüft die Eingaben. Liefert true, wenn gespeichert werden darf, sonst steht der Grund in <see cref="ErrorMessage"/>.</summary>
    public bool Validate()
    {
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(Host))
        {
            ErrorMessage = "Bitte einen Host (Servername oder IP-Adresse) eingeben.";
        }
        else if (Host.Trim().Contains(' '))
        {
            ErrorMessage = "Der Host darf keine Leerzeichen enthalten.";
        }
        else if (!int.TryParse(PortText.Trim(), out var port) || port is < 1 or > 65535)
        {
            ErrorMessage = "Der Port muss eine Zahl zwischen 1 und 65535 sein.";
        }

        return ErrorMessage is null;
    }

    /// <summary>Schreibt die Eingaben ins Model. Vorher <see cref="Validate"/> aufrufen.</summary>
    public void ApplyTo(ConnectionNode target)
    {
        var host = Host.Trim();

        // Ohne Namen wird der Host als Name verwendet
        target.Name = string.IsNullOrWhiteSpace(Name) ? host : Name.Trim();
        target.Protocol = IsSsh ? Protocol.Ssh : Protocol.Rdp;
        target.Host = host;
        target.Port = int.Parse(PortText.Trim());
        target.UserName = UserName.Trim();
        target.Domain = IsSsh ? string.Empty : Domain.Trim();
        target.Notes = Notes;

        if (_newEncryptedPassword is not null)
        {
            target.EncryptedPassword = _newEncryptedPassword;
            target.IsPasswordUnreadable = false;
        }
        else if (IsRemoveRequested)
        {
            target.EncryptedPassword = null;
            target.IsPasswordUnreadable = false;
        }

        // Sonst bleibt das bisherige (verschlüsselte) Passwort im Model unverändert
    }
}
