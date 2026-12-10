# Fortschritt Riftgate

Stand: 10.12.2026

## Phasen

| Phase | Inhalt | Status |
|---|---|---|
| 1 | Grundgerüst: Projekt, Git, Theme, Hauptfenster (Dummy-Daten) | ✅ committet – Test auf dem privaten Laptop ausstehend |
| 2 | Daten und Sicherheit: Datenmodell, Dialoge, JSON, DPAPI, Backups | offen |
| 3 | RDP: Einbettung, Status, Resize, Fehlerbehandlung, Logging | offen |
| 4 | Komfort: Drag & Drop, Suche, Kontextmenüs, Tastenkürzel, Startseite, SSH | offen |
| 5 | Feinschliff: Logo/Icon, Light/Dark, DE/EN, Willkommen, Einstellungen | offen |
| 6 | Import/Export: mRemoteNG, verschlüsselter Export, portable Version | offen |
| 7 | Verteilung: Velopack, GitHub Actions, Releases, README, Lizenz, Webseite | offen |

## Erledigt (Phase 1)
- Git-Repository, `global.json` (SDK 10.0.405, Test-Runner Microsoft.Testing.Platform), `.gitignore`, `.gitattributes`
- `nuget.config` im Repo (nuget.org als Quelle, unabhängig vom PC)
- `Directory.Build.props` (Nullable, Warnungen = Fehler, Version 0.1.0), `Directory.Packages.props` (zentrale Paketversionen)
- Solution `Riftgate.slnx` mit `src/Riftgate` (WPF + Windows Forms) und `tests/Riftgate.Tests` (xUnit v3)
- Eigene `Program.Main` (Platz für den Velopack-Bootstrap)
- Dark Theme mit WPF-UI und eigenen Farben (`Themes/Riftgate.xaml`), Akzent #7C6CFF, Segoe UI Variable, Segoe Fluent Icons (Fallback MDL2 unter Windows 10)
- Hauptfenster (FluentWindow) mit Titelleiste (Logo, Name, Slogan)
- Seitenleiste: Baum mit Ordnern (Zähler) und Verbindungen (Protokoll-Icon, Host, grüner Punkt bei offenem Tab), Suchfeld (noch ohne Funktion), Fusszeile
- Einklappen per Hamburger und Ctrl+B, schmale Icon-Leiste; Ordner-Icon klappt auf und zeigt den Ordner
- Splitter für die Breite (220–520 px)
- Tab-Leiste als ListBox, Sitzungen übereinander im Grid (RDP-tauglich). Doppelklick/Enter öffnet, × und Mittelklick schliessen
- Startseite mit Logo, Slogan, Buttons, „Zuletzt verwendet“
- Statusleiste (Status, offene Sitzungen, Anzahl Verbindungen/Ordner, Version)
- Vorläufiges Logo als XAML-Vektorgrafik
- 6 Unit-Tests für MainViewModel

## Offen / als Nächstes
- **Phase 1 auf dem privaten Laptop testen**: `git clone`, `dotnet build`, `dotnet test --solution Riftgate.slnx`,
  `dotnet run --project src/Riftgate`. Prüfen: Ctrl+B, Splitter, Doppelklick öffnet Tab, Tab-Wechsel,
  × und Mittelklick schliessen, Startseite erscheint ohne offene Tabs
- Phase 2: echtes Datenmodell mit Passwort (DPAPI), JSON-Speicherung, Dialoge, Ordner/Verbindungen verwalten
- Breite und Zustand der Seitenleiste speichern (kommt mit SettingsService in Phase 2)
- Buttons „Neuer Ordner“, „Neue Verbindung“, „Import“, Hell/Dunkel zeigen vorerst nur einen Hinweis in der Statusleiste
- Globale Fehlerbehandlung und Logging (Phase 3)

## Bekannte Probleme
- **Arbeitslaptop:** Eine Defender-Richtlinie der IT blockiert dort das Starten selbst gebauter `.exe`-Dateien
  (deshalb scheitern auch `dotnet run` und `dotnet test`). Die Richtlinie wird nicht umgangen. Auf dem Arbeitslaptop
  wird nur gebaut (`dotnet build`). App und Tests werden auf dem **privaten Laptop** geprüft.
- Textlängen sind fest auf Deutsch (resx folgt in Phase 5).
