using System.Globalization;
using System.IO;
using Riftgate.Resources;
using Riftgate.Services;

namespace Riftgate.Ssh;

/// <summary>
/// Entscheidet beim Verbinden, ob dem Schlüssel des Servers vertraut wird – mit Rückfrage beim
/// Benutzer, wenn der Server neu ist oder sich sein Schlüssel geändert hat.
/// </summary>
public static class HostKeyVerifier
{
    /// <summary>
    /// True, wenn verbunden werden darf. Muss im UI-Thread aufgerufen werden (zeigt ggf. einen Dialog).
    /// </summary>
    public static bool Verify(ServerKey key, KnownHostsStore store, IDialogService dialogs)
    {
        var status = store.Check(key.Host, key.Port, key.KeyType, key.Fingerprint);
        var target = $"{key.Host}:{key.Port}";
        Log.Info($"SSH: Server-Schlüssel von {target}: {key.KeyType} SHA256:{key.Fingerprint} – {status}");

        bool accepted;
        switch (status)
        {
            case HostKeyStatus.Trusted:
                return true;

            case HostKeyStatus.Unknown:
                // Erstes Verbinden: Fingerabdruck zeigen, Bestätigung ist vorausgewählt
                accepted = dialogs.Confirm(
                    Strings.Ssh_HostKeyUnknownTitle,
                    Format(Strings.Ssh_HostKeyUnknownMessage, target, key.KeyType, key.Fingerprint),
                    Strings.Ssh_HostKeyTrust);
                break;

            default:
                // Schlüssel geändert: deutlich warnen, "Abbrechen" ist vorausgewählt
                Log.Warn($"SSH: Der Schlüssel von {target} hat sich geändert!");
                accepted = dialogs.Confirm(
                    Strings.Ssh_HostKeyChangedTitle,
                    Format(Strings.Ssh_HostKeyChangedMessage, target, key.KeyType, key.Fingerprint),
                    Strings.Ssh_HostKeyReplace,
                    cancelIsDefault: true);
                break;
        }

        if (!accepted)
        {
            Log.Info($"SSH: Schlüssel von {target} nicht bestätigt – Verbindung abgebrochen");
            return false;
        }

        try
        {
            store.Trust(key.Host, key.Port, key.KeyType, key.Fingerprint);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Der Benutzer hat zugestimmt: diesmal trotzdem verbinden, nächstes Mal wird wieder gefragt
            Log.Warn("SSH: Bestätigter Schlüssel konnte nicht gespeichert werden", ex);
        }

        return true;
    }

    private static string Format(string text, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, text, args);
}
