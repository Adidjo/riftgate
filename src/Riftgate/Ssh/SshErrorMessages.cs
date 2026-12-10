using System.Globalization;
using System.Net.Sockets;
using Renci.SshNet.Common;
using Renci.SshNet.Messages.Transport;
using Riftgate.Resources;

namespace Riftgate.Ssh;

/// <summary>
/// Übersetzt Fehler beim SSH-Verbindungsaufbau in verständliche Meldungen (Deutsch/Englisch).
/// </summary>
public static class SshErrorMessages
{
    /// <summary>Verständliche Meldung zu einem Fehler beim Verbinden oder während der Sitzung.</summary>
    /// <param name="error">Der Fehler von SSH.NET oder vom Netzwerk.</param>
    /// <param name="host">Hostname, wie er in der Verbindung steht.</param>
    /// <param name="port">Port der Verbindung.</param>
    public static string Describe(Exception error, string host, int port)
    {
        // SSH.NET verpackt Netzwerkfehler manchmal: den eigentlichen Grund suchen
        var socketError = FindSocketError(error);
        if (socketError is not null)
        {
            return socketError.SocketErrorCode switch
            {
                SocketError.HostNotFound or SocketError.NoData or SocketError.TryAgain =>
                    Format(Strings.Ssh_HostNotFound, host),
                SocketError.ConnectionRefused =>
                    Format(Strings.Ssh_ConnectionRefused, host, port),
                SocketError.TimedOut or SocketError.HostUnreachable or SocketError.NetworkUnreachable or SocketError.HostDown =>
                    Format(Strings.Ssh_NoResponse, host),
                SocketError.ConnectionReset or SocketError.ConnectionAborted or SocketError.Shutdown =>
                    Strings.Ssh_ConnectionLost,
                _ => Format(Strings.Ssh_Failed, $"{socketError.SocketErrorCode} ({(int)socketError.SocketErrorCode})"),
            };
        }

        return error switch
        {
            SshAuthenticationException => Strings.Ssh_AuthFailed,
            SshOperationTimeoutException or TimeoutException => Format(Strings.Ssh_NoResponse, host),
            SshConnectionException { DisconnectReason: DisconnectReason.KeyExchangeFailed } => Strings.Ssh_KeyExchangeFailed,
            SshConnectionException { DisconnectReason: DisconnectReason.ConnectionLost or DisconnectReason.ByApplication } =>
                Strings.Ssh_ConnectionLost,
            SshConnectionException connectionError =>
                Format(Strings.Ssh_Failed, $"{connectionError.Message} ({connectionError.DisconnectReason})"),
            _ => Format(Strings.Ssh_Failed, error.Message),
        };
    }

    /// <summary>Sucht in einem Fehler und seinen inneren Fehlern nach einem Netzwerkfehler.</summary>
    private static SocketException? FindSocketError(Exception? error)
    {
        while (error is not null)
        {
            if (error is SocketException socketError)
            {
                return socketError;
            }

            error = error.InnerException;
        }

        return null;
    }

    private static string Format(string text, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, text, args);
}
