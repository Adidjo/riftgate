# CLAUDE.md – Regeln für Riftgate

Riftgate ist ein Verbindungsmanager für RDP und SSH unter Windows (Ersatz für mRemoteNG).
Die vollständige Spezifikation steht in **PROJEKT.md**, der aktuelle Stand in **FORTSCHRITT.md**.

## Zu Beginn jeder Sitzung
1. `git pull`
2. FORTSCHRITT.md lesen

## Sprache
- Mit dem Benutzer Deutsch sprechen. Er ist kein C#-Profi: kurz erklären, was gemacht wird.
- Code-Kommentare und XML-Doku auf **Deutsch**, Bezeichner (Klassen, Methoden, Variablen) auf **Englisch**.
- Code sauber, einfach und gut kommentiert halten.

## Tech-Stack (fest)
- .NET 10, C#, WPF, MVVM mit CommunityToolkit.Mvvm, UI mit WPF-UI (lepoco/wpfui)
- JSON mit System.Text.Json in `%AppData%\Riftgate\`, DPAPI für Passwörter, Velopack, xUnit v3
- SSH im Tab: SSH.NET (Verbindung), Microsoft.Web.WebView2 + xterm.js (Terminal-Anzeige, Dateien in `src/Riftgate/Terminal/vendor`) – vom Benutzer genehmigt
- NuGet-Versionen zentral in `Directory.Packages.props`
- **Keine weiteren Abhängigkeiten ohne Rückfrage.**
- Version vorerst `0.1.0` (Directory.Build.props), ab Phase 7 aus dem Git-Tag

## Passwortsicherheit (sehr wichtig)
- Passwörter **nie** im Klartext speichern: nicht in JSON, nicht in Logs, nicht in Fehlermeldungen.
- Verschlüsseln mit `ProtectedData.Protect(..., DataProtectionScope.CurrentUser)` plus app-spezifischer Entropy; im JSON nur Base64-Blob.
- Im Speicher nur verschlüsselt (`byte[]`). Erst direkt vor dem Verbindungsaufbau entschlüsseln, danach Klartext mit `CryptographicOperations.ZeroMemory` überschreiben.
- Bearbeiten-Dialog: `PasswordBox`; gespeichertes Passwort nie anzeigen, nur „Passwort ändern“ / „Passwort entfernen“.
- **Kein `SecureString`.**
- Ausnahme RDP: `ClearTextPassword` verlangt einen String. So kurz wie möglich leben lassen und im Code dokumentieren.
- SSH: Passwort als `byte[]` an SSH.NET (`PasswordAuthenticationMethod(user, byte[])`), nach der Anmeldung nullen.
- Export/Import: AES-GCM, Schlüssel per PBKDF2-SHA256 (≥ 600 000 Iterationen) oder Argon2id, zufälliger Salt und Nonce; Option „Export ohne Passwörter“.
- Nicht entschlüsselbare Passwörter (PC-Wechsel): nicht abstürzen, Verbindungen markieren, einmal verständlich erklären, „Passwort neu eingeben“ anbieten.
- Portable Version: Passwörter nur mit Master-Passwort verschlüsselt.

## RDP-Vorgaben
- Kein COMReference/AxImp. Eigene Klasse, abgeleitet von `System.Windows.Forms.AxHost`, CLSID `8B918B82-7985-4C24-89DF-C33AD2BBFBCD` (MsRdpClient9NotSafeForScripting).
- Zugriff über `GetOcx()` mit `dynamic`. `AdvancedSettings9.EnableCredSspSupport = true` (NLA).
- Disconnect-Codes in verständliche Meldungen (DE/EN) übersetzen.
- Resize: `UpdateSessionDisplaySettings` in try/catch, Fallback SmartSizing.
- **WindowsFormsHost wird zerstört, wenn er aus dem Visual Tree fällt.** Darum kein TabControl mit ItemsSource. Stattdessen eigene Tab-Leiste (ListBox) und alle Sitzungen übereinander in einem Grid, nur die aktive sichtbar. So ist es in `Views/MainWindow.xaml` bereits umgesetzt.
- Gutes Logging, **ohne Passwörter**. Die App darf bei Verbindungsfehlern nie abstürzen.

## Sonstige Regeln
- Atomar speichern (temp-Datei, dann ersetzen), 5 Backups, `schemaVersion` im JSON.
- Keine Telemetrie. Ausser der Update-Prüfung werden keine Daten übertragen.
- Deutsch/Englisch über resx, vollständig per Tastatur bedienbar, `AutomationProperties.Name` setzen.
- Kein Import aus mRemoteNG (vom Benutzer gestrichen). Kein Code aus mRemoteNG übernehmen (GPL).
- Alles, was für Build und Release nötig ist, gehört ins Repository oder in die GitHub Secrets.

## Arbeitsweise
- In Phasen arbeiten (siehe PROJEKT.md §14). Nach jeder Phase:
  1. `dotnet build` und Tests ausführen, Fehler beheben
  2. kurz zeigen, was neu ist und wie man es testet
  3. **nach OK des Benutzers** committen (und pushen)
  4. erst dann die nächste Phase beginnen
- FORTSCHRITT.md am Ende jeder Phase aktualisieren.
- Am Ende jeder Sitzung committen und pushen.
- Kleine, funktionierende Schritte statt grosser Umbauten. Bei Unklarheiten fragen statt raten.

## Befehle
```powershell
dotnet build Riftgate.slnx
dotnet test --solution Riftgate.slnx
dotnet run --project src/Riftgate
```

**Hinweis Arbeitslaptop:** Dort blockiert eine Defender-Richtlinie der IT selbst gebaute `.exe`-Dateien
(„Zugriff verweigert“). Auf diesem Gerät die App und die Tests **nicht starten** und die Richtlinie
**nicht umgehen** (auch nicht über `dotnet <name>.dll`). Dort nur `dotnet build`.
App und Tests prüft der Benutzer auf seinem privaten Laptop.
