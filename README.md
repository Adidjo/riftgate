<p align="center">
  <img src="docs/assets/logo.svg" width="96" height="96" alt="Riftgate logo">
</p>

<h1 align="center">Riftgate</h1>

<p align="center"><b>All servers. One gate.</b> · <i>Alle Server. Ein Tor.</i></p>

<p align="center">
  <a href="https://github.com/Adidjo/riftgate/releases/latest"><b>Download</b></a> ·
  <a href="https://adidjo.github.io/riftgate/">Website</a> ·
  <a href="#deutsch">Deutsch</a>
</p>

<p align="center">
  <img src="docs/assets/screenshot.png" alt="Riftgate main window with connection tree and an open RDP session">
</p>

Riftgate is a modern connection manager for **RDP and SSH** on Windows. Keep all your servers in one
tidy tree and open them in tabs – remote desktops and terminals side by side.

## Architektur

<img width="3000" height="1620" alt="Riftgate-Software-Architektur" src="https://github.com/user-attachments/assets/be49c159-b46b-4801-9bcd-f13ecf2aeafe" />



## Features

- **RDP in tabs** – with Network Level Authentication, automatic resolution when you resize the window and
  understandable error messages instead of cryptic codes
- **SSH in tabs** – built-in terminal, server keys are checked and remembered
- **Connection tree** – folders, drag & drop, search (Ctrl+F), "recently used" on the start page
- **Secure passwords** – encrypted with Windows DPAPI, never stored in plain text
- **Moving to a new PC** – export/import encrypted with a master password (AES-256-GCM)
- **Dark and light design**, German and English, fully usable with the keyboard
- **Automatic updates** – a quiet hint when a new version is available, installed only when you click
- **No telemetry** – the only network access besides your connections is the update check

## Download and installation

1. Download the setup from the [latest release](https://github.com/Adidjo/riftgate/releases/latest):
   - `Riftgate-win-x64-Setup.exe` for most PCs (Intel/AMD)
   - `Riftgate-win-arm64-Setup.exe` for ARM PCs (e.g. Snapdragon)
2. Run it. Riftgate installs for your user only – **no admin rights needed** – and starts right away.

Windows SmartScreen may warn about an unknown publisher on the first start ("More info" → "Run anyway").

**Requirements:** Windows 10 or 11, x64 or ARM64. Nothing else to install (.NET is included).
The SSH terminal uses Microsoft Edge WebView2, which is part of Windows 11 and current Windows 10.

Your connections and settings are stored in `%AppData%\Riftgate` (Settings → "Open data folder").
They stay when you uninstall Riftgate.

## Keyboard shortcuts

| Keys | Action |
|---|---|
| Ctrl+N | New connection |
| Ctrl+F | Search |
| Enter | Connect to the selected connection |
| F2 / Del | Rename / delete |
| Ctrl+Tab / Ctrl+Shift+Tab | Next / previous tab |
| Ctrl+W | Close tab |
| Ctrl+B | Show/hide sidebar |
| Ctrl+, | Settings |

## Development

Everything needed to build and release is in this repository (plus optional GitHub secrets for code signing).
To continue on a new PC:

1. Install [Git](https://git-scm.com/) and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
   (the exact version is in `global.json`; newer feature bands work too).
2. Clone and build:
   ```powershell
   git clone https://github.com/Adidjo/riftgate.git
   cd riftgate
   dotnet tool restore          # installs vpk (Velopack) for packaging
   dotnet build Riftgate.slnx
   dotnet test --solution Riftgate.slnx
   dotnet run --project src/Riftgate
   ```
3. Optional: Visual Studio 2026 or Rider; just open `Riftgate.slnx`.

Project rules and status (in German): [CLAUDE.md](CLAUDE.md), [PROJEKT.md](PROJEKT.md), [FORTSCHRITT.md](FORTSCHRITT.md).

**Tech stack:** .NET 10, WPF, MVVM (CommunityToolkit.Mvvm), [WPF-UI](https://github.com/lepoco/wpfui),
[SSH.NET](https://github.com/sshnet/SSH.NET), WebView2 + [xterm.js](https://xtermjs.org/),
[Velopack](https://velopack.io/), xUnit v3.

### Releases

GitHub Actions builds and tests every push. To publish a new version, add a line to the
[CHANGELOG](CHANGELOG.md) and push a version tag:

```powershell
git tag v1.0.0
git push origin v1.0.0
```

The [release workflow](.github/workflows/release.yml) then builds x64 and ARM64, packs them with Velopack and
publishes a GitHub Release – installed copies of Riftgate find the update automatically.
To try the packaging locally: `pwsh tools/Build-Release.ps1 -Version 0.1.0 -Runtimes win-x64`.

**Code signing (optional):** add the repository secrets `SIGN_CERT_BASE64` (PFX file as Base64) and
`SIGN_CERT_PASSWORD`. Without them, releases work the same but are unsigned.

## Security

Please report vulnerabilities privately – see [SECURITY.md](SECURITY.md).

## License

[MIT](LICENSE). Riftgate does not contain code from other connection managers.
Third-party components keep their own licenses (e.g. xterm.js: `src/Riftgate/Terminal/vendor/LICENSE-xterm.txt`).

---

## Deutsch

Riftgate ist ein moderner Verbindungsmanager für **RDP und SSH** unter Windows. Alle Server in einem
übersichtlichen Baum, geöffnet in Tabs – Remote-Desktops und Terminals nebeneinander.

### Funktionen

- **RDP in Tabs** – mit Netzwerkebenen-Authentifizierung (NLA), automatischer Auflösung bei Grössenänderung
  und verständlichen Fehlermeldungen statt kryptischer Codes
- **SSH in Tabs** – eingebautes Terminal, Serverschlüssel werden geprüft und gespeichert
- **Verbindungsbaum** – Ordner, Drag & Drop, Suche (Ctrl+F), „Zuletzt verwendet“ auf der Startseite
- **Sichere Passwörter** – mit Windows DPAPI verschlüsselt, nie im Klartext gespeichert
- **Umzug auf einen neuen PC** – Export/Import, verschlüsselt mit Master-Passwort (AES-256-GCM)
- **Dunkles und helles Design**, Deutsch und Englisch, vollständig per Tastatur bedienbar
- **Automatische Updates** – dezenter Hinweis bei einer neuen Version, installiert wird erst nach Klick
- **Keine Telemetrie** – ausser den eigenen Verbindungen geht Riftgate nur für die Update-Prüfung ins Internet

### Download und Installation

1. Das Setup aus dem [neuesten Release](https://github.com/Adidjo/riftgate/releases/latest) herunterladen:
   - `Riftgate-win-x64-Setup.exe` für die meisten PCs (Intel/AMD)
   - `Riftgate-win-arm64-Setup.exe` für ARM-PCs (z. B. Snapdragon)
2. Starten. Riftgate wird nur für dein Benutzerkonto installiert – **keine Adminrechte nötig** – und startet sofort.

Beim ersten Start warnt Windows SmartScreen eventuell vor einem unbekannten Herausgeber
(„Weitere Informationen“ → „Trotzdem ausführen“).

**Voraussetzungen:** Windows 10 oder 11, x64 oder ARM64. Sonst muss nichts installiert werden (.NET ist dabei).
Das SSH-Terminal nutzt Microsoft Edge WebView2, das in Windows 11 und aktuellem Windows 10 enthalten ist.

Verbindungen und Einstellungen liegen in `%AppData%\Riftgate` (Einstellungen → „Datenordner öffnen“).
Sie bleiben bei einer Deinstallation erhalten.

### Tastenkürzel

| Tasten | Aktion |
|---|---|
| Ctrl+N | Neue Verbindung |
| Ctrl+F | Suchen |
| Enter | Ausgewählte Verbindung öffnen |
| F2 / Entf | Umbenennen / löschen |
| Ctrl+Tab / Ctrl+Shift+Tab | Nächster / vorheriger Tab |
| Ctrl+W | Tab schliessen |
| Ctrl+B | Seitenleiste ein-/ausblenden |
| Ctrl+, | Einstellungen |

### Entwicklung

Alles, was für Build und Release nötig ist, liegt in diesem Repository (dazu optional GitHub Secrets für die
Code-Signierung). So geht es auf einem neuen PC weiter:

1. [Git](https://git-scm.com/) und das [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
   installieren (genaue Version in `global.json`; neuere Feature-Bänder gehen auch).
2. Klonen und bauen:
   ```powershell
   git clone https://github.com/Adidjo/riftgate.git
   cd riftgate
   dotnet tool restore          # installiert vpk (Velopack) zum Packen
   dotnet build Riftgate.slnx
   dotnet test --solution Riftgate.slnx
   dotnet run --project src/Riftgate
   ```
3. Optional: Visual Studio 2026 oder Rider; einfach `Riftgate.slnx` öffnen.

Regeln und Stand des Projekts: [CLAUDE.md](CLAUDE.md), [PROJEKT.md](PROJEKT.md), [FORTSCHRITT.md](FORTSCHRITT.md).

**Neue Version veröffentlichen:** Eintrag im [CHANGELOG](CHANGELOG.md) ergänzen, dann
`git tag v1.0.0` und `git push origin v1.0.0`. GitHub baut x64 und ARM64, packt mit Velopack und veröffentlicht
das Release; installierte Riftgate-Versionen finden das Update von selbst. Lokal ausprobieren:
`pwsh tools/Build-Release.ps1 -Version 0.1.0 -Runtimes win-x64`.

**Code-Signierung (optional):** Repository-Secrets `SIGN_CERT_BASE64` (PFX-Datei als Base64) und
`SIGN_CERT_PASSWORD` anlegen. Ohne sie funktionieren Releases genauso, sind aber nicht signiert.

### Sicherheit

Sicherheitslücken bitte vertraulich melden – siehe [SECURITY.md](SECURITY.md).

### Lizenz

[MIT](LICENSE). Riftgate enthält keinen Code aus anderen Verbindungsmanagern.
Fremde Bestandteile behalten ihre eigene Lizenz (z. B. xterm.js: `src/Riftgate/Terminal/vendor/LICENSE-xterm.txt`).
