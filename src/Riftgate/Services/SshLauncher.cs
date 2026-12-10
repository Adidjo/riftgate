using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using Riftgate.Models;

namespace Riftgate.Services;

/// <summary>Ergebnis beim Öffnen einer SSH-Verbindung.</summary>
public enum SshLaunchResult
{
    /// <summary>In Windows Terminal geöffnet.</summary>
    WindowsTerminal,

    /// <summary>Windows Terminal fehlt: in einem Konsolenfenster mit ssh.exe geöffnet.</summary>
    Console,

    /// <summary>Weder Windows Terminal noch der OpenSSH-Client sind vorhanden.</summary>
    NotInstalled,

    /// <summary>Host oder Benutzer enthalten Zeichen, die nicht sicher übergeben werden können.</summary>
    InvalidData,
}

/// <summary>Öffnet SSH-Verbindungen ausserhalb von Riftgate (in Tests ein Ersatz).</summary>
public interface ISshLauncher
{
    SshLaunchResult Launch(ConnectionNode connection);
}

/// <summary>
/// Öffnet SSH in Windows Terminal (<c>wt.exe ssh …</c>), sonst mit ssh.exe in einem Konsolenfenster.
/// </summary>
/// <remarks>
/// Das gespeicherte Passwort wird nicht übergeben: ssh.exe kennt dafür keinen sicheren Weg.
/// Der Benutzer gibt es im Terminal ein (oder verwendet einen SSH-Schlüssel).
/// Host und Benutzer werden vorher streng geprüft, damit sich darüber keine zusätzlichen
/// Optionen (z. B. "-oProxyCommand=…") oder Windows-Terminal-Befehle (";") einschleusen lassen.
/// </remarks>
public sealed partial class SshLauncher : ISshLauncher
{
    public SshLaunchResult Launch(ConnectionNode connection)
    {
        if (!IsValid(connection))
        {
            Log.Warn($"SSH: „{connection.Name}“ – Host oder Benutzer enthält ungültige Zeichen, nicht geöffnet");
            return SshLaunchResult.InvalidData;
        }

        var sshArguments = BuildSshArguments(connection);
        Log.Info($"SSH: Öffne „{connection.Name}“ – {string.Join(' ', sshArguments)}");

        // 1. Versuch: Windows Terminal (neuer Tab mit dem Namen der Verbindung als Titel)
        if (TryStart("wt.exe", ["new-tab", "--title", SafeTitle(connection.Name), "ssh", .. sshArguments]))
        {
            return SshLaunchResult.WindowsTerminal;
        }

        // 2. Versuch: ssh.exe direkt; Windows öffnet dafür ein Konsolenfenster
        var systemSsh = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "OpenSSH", "ssh.exe");
        if (TryStart(File.Exists(systemSsh) ? systemSsh : "ssh.exe", sshArguments))
        {
            return SshLaunchResult.Console;
        }

        Log.Warn("SSH: Weder Windows Terminal noch der OpenSSH-Client wurden gefunden");
        return SshLaunchResult.NotInstalled;
    }

    /// <summary>Argumente für ssh.exe, z. B. <c>-p 22 root@server</c>.</summary>
    public static IReadOnlyList<string> BuildSshArguments(ConnectionNode connection)
    {
        var target = string.IsNullOrWhiteSpace(connection.UserName)
            ? connection.Host.Trim()
            : $"{connection.UserName.Trim()}@{connection.Host.Trim()}";
        return ["-p", connection.Port.ToString(System.Globalization.CultureInfo.InvariantCulture), target];
    }

    /// <summary>
    /// Prüft Host, Benutzer und Port. Erlaubt sind nur übliche Zeichen; nichts darf mit "-" beginnen
    /// (sonst würde ssh es als Option lesen).
    /// </summary>
    public static bool IsValid(ConnectionNode connection)
    {
        var host = connection.Host.Trim();
        var user = connection.UserName.Trim();
        return HostPattern().IsMatch(host) &&
               (user.Length == 0 || UserPattern().IsMatch(user)) &&
               connection.Port is > 0 and <= 65535;
    }

    /// <summary>Hostname, IPv4 oder IPv6 (auch in eckigen Klammern); beginnt nicht mit "-".</summary>
    [GeneratedRegex(@"^[A-Za-z0-9_.:\[\]%][A-Za-z0-9_.:\[\]%-]*$")]
    private static partial Regex HostPattern();

    /// <summary>Benutzername, auch "DOMÄNE\name" oder "name@domäne"; beginnt nicht mit "-".</summary>
    [GeneratedRegex(@"^[\p{L}\p{N}_.$\\][\p{L}\p{N}_.$\\@-]*$")]
    private static partial Regex UserPattern();

    /// <summary>Titel für Windows Terminal: ";" trennt dort Befehle und wird deshalb ersetzt.</summary>
    private static string SafeTitle(string name) => name.Replace(';', ',');

    private static bool TryStart(string fileName, IEnumerable<string> arguments)
    {
        try
        {
            var startInfo = new ProcessStartInfo(fileName) { UseShellExecute = false };
            foreach (var argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using var process = Process.Start(startInfo);
            return process is not null;
        }
        catch (Win32Exception ex)
        {
            // Typisch: Programm nicht gefunden
            Log.Info($"SSH: {fileName} konnte nicht gestartet werden ({ex.Message})");
            return false;
        }
    }
}
