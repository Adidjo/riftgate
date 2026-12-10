# Fortschritt Riftgate

Stand: 10.12.2026

## Phasen

| Phase | Inhalt | Status |
|---|---|---|
| 1 | Grundgerüst: Projekt, Git, Theme, Hauptfenster (Dummy-Daten) | ✅ fertig, auf dem privaten Laptop getestet |
| 2 | Daten und Sicherheit: Datenmodell, Dialoge, JSON, DPAPI, Backups | ✅ fertig, auf dem privaten Laptop getestet (inkl. Drag & Drop) |
| 3 | RDP: Einbettung, Status, Resize, Fehlerbehandlung, Logging | offen |
| 4 | Komfort: Drag & Drop (Grundfunktion schon in Phase 2), Suche, Kontextmenüs, Tastenkürzel, Startseite, SSH | offen |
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
- Seitenleiste: Baum mit Ordnern (Zähler) und Verbindungen (Protokoll-Icon, Name, grüner Punkt bei offenem Tab), Suchfeld (noch ohne Funktion), Fusszeile
- Einklappen per Hamburger und Ctrl+B, schmale Icon-Leiste; Ordner-Icon klappt auf und zeigt den Ordner
- Splitter für die Breite (220–520 px)
- Tab-Leiste als ListBox, Sitzungen übereinander im Grid (RDP-tauglich). Doppelklick/Enter öffnet, × und Mittelklick schliessen
- Startseite mit Logo, Slogan, Buttons, „Zuletzt verwendet“
- Statusleiste (Status, offene Sitzungen, Anzahl Verbindungen/Ordner, Version)
- Vorläufiges Logo als XAML-Vektorgrafik
- 6 Unit-Tests für MainViewModel
- Nach Test-Feedback: Host/IP wird in der Verbindungsliste der Seitenleiste nicht mehr angezeigt

## Phase 2 – Schritt 1 erledigt (Grundlage, noch ohne neue Oberfläche)
- `CredentialProtector`: DPAPI (CurrentUser) mit app-spezifischer Entropy, Klartext-Bytes werden sofort genullt
- `ConnectionNode.EncryptedPassword` (byte[], im JSON Base64), `IsPasswordUnreadable` wird beim Laden ermittelt
- `ConnectionStore`: `%AppData%\Riftgate\connections.json` mit `schemaVersion`, atomar gespeichert (temp + ersetzen),
  Backups `backups\connections.1.json` (neuestes) bis `.5.json`. Kaputte Datei wird beiseitegelegt
  (`connections.broken-<Zeit>.json`) und das neueste lesbare Backup wiederhergestellt
- `SettingsService`: `settings.json` mit Breite/Zustand der Seitenleiste und aufgeklappten Ordnern
  (Auf-/Zuklappen steht bewusst nicht in connections.json, damit es keine Backups verbraucht)
- App lädt beim Start Verbindungen und Einstellungen, speichert Einstellungen beim Schliessen
- Beispieldaten aus Phase 1 sind jetzt nur noch in den Tests (`SampleData`); die App startet ohne Datei leer
- Neue Tests: Verschlüsselungs-Roundtrip, kein Klartext im JSON, Backups (max. 5), kaputte Datei, fremdes Passwort, Einstellungen

## Phase 2 – Schritt 2 erledigt (Dialoge und Verwaltung)
- Entscheidungen des Benutzers:
  - Rechtsklick-Menü schon in Phase 2 (statt Phase 4)
  - Verbindungen ohne Ordner sind erlaubt und stehen **ganz oben** im Baum (vor den Ordnern)
  - Host/IP wird **nur im Bearbeiten-Dialog** angezeigt; Tabs, Tooltips, Sitzungskopf und Startseite zeigen den Ordnerpfad
- Datenformat: `connections.json` enthält `items` (Verbindungen und Ordner auf oberster Ebene, Feld `type`)
- Dialoge im App-Design (FluentWindow): `ConnectionDialog` (Name, RDP/SSH, Host, Port, Benutzer, Domäne nur bei RDP,
  Passwort, Notizen), `NameDialog` (neuer Ordner, umbenennen), `MessageDialog` (Hinweise, Löschen-Rückfrage)
- Passwort im Dialog: gespeichertes nie sichtbar, nur „Passwort ändern“ / „Passwort entfernen“; PasswordBox wird beim
  Speichern sofort verschlüsselt und geleert
- Kontextmenü Verbindung: Verbinden, Passwort neu eingeben (nur bei unlesbarem Passwort), Bearbeiten, Duplizieren, Umbenennen, Löschen
- Kontextmenü Ordner: Neue Verbindung hier, Neuer Unterordner, Umbenennen, Löschen (mit Rückfrage und Inhaltsangabe)
- Rechtsklick auf leere Fläche: Neue Verbindung / Neuer Ordner auf oberster Ebene
- Buttons „Neuer Ordner“ / „Neue Verbindung“ (Seitenleiste, eingeklappte Leiste, Tab-Leiste, Startseite) funktionieren;
  Ziel ist der ausgewählte Ordner bzw. der Ordner der ausgewählten Verbindung, sonst oberste Ebene
- Nach jeder Änderung wird sofort gespeichert; Speicherfehler werden verständlich gemeldet, die App läuft weiter
- Unlesbare Passwörter: gelbes Warnzeichen im Baum, beim Start ein erklärender Hinweis
- Tests: `TreeManagementTests`, `ConnectionEditorTests` (mit `FakeDialogService` statt echter Fenster)

## Phase 2 – Schritt 3 erledigt: Drag & Drop (auf Wunsch aus Phase 4 vorgezogen)
- Verbindungen und Ordner (mit Inhalt) per Maus in einen Ordner oder auf die oberste Ebene ziehen
  (leere Fläche im Baum = oberste Ebene; Ablegen auf einer Verbindung = in deren Ordner)
- Zielordner wird mit Akzentrahmen hervorgehoben; zugeklappter Ordner klappt nach kurzem Schweben auf
- Verboten: Ordner in sich selbst oder in einen eigenen Unterordner; Ablegen am selben Ort ändert nichts
- Offene Tabs bleiben offen, Ordnerpfad wird aktualisiert; nach dem Verschieben wird sofort gespeichert
- Regeln im ViewModel (`CanMove`/`Move`), Maus-Ereignisse im Code-Behind; 6 neue Tests
- Noch nicht: Reihenfolge innerhalb eines Ordners per Ziehen ändern (eingefügt wird immer hinten)

## Offen / als Nächstes
- **Phase 3 (RDP) beginnen**
- Phase 2 am 10.12.2026 auf dem privaten Laptop getestet: alle 47 Unit-Tests grün, Testliste 1–8 vom Benutzer
  bestätigt, connections.json ohne Klartext-Passwort
- Tastenkürzel F2, Entf, Ctrl+N folgen in Phase 4
- Knopf „Aus mRemoteNG importieren“ auf der Startseite auf Wunsch entfernt (der Import kommt in Phase 6;
  wo er dann erscheint, z. B. im Willkommensbildschirm, mit dem Benutzer klären)
- Knopf Hell/Dunkel zeigt vorerst nur einen Hinweis in der Statusleiste
- „Zuletzt verwendet“ zeigt noch Platzhalter (die ersten 3 Verbindungen), echte Liste in Phase 4
- Globale Fehlerbehandlung und Logging (Phase 3)

### Testliste Phase 2
1. `dotnet test --solution Riftgate.slnx` – alle Tests grün
2. App starten: leer. Neue Verbindung ohne Ordner anlegen → steht ganz oben
3. Ordner anlegen, per Rechtsklick „Neue Verbindung hier“, Unterordner anlegen
4. Bearbeiten: IP ist nur hier sichtbar; Passwort setzen, ändern, entfernen
5. Duplizieren, Umbenennen, Löschen (Rückfrage), Ordner mit Inhalt löschen schliesst offene Tabs
6. App neu starten: alles noch da, aufgeklappte Ordner und Seitenleiste wie zuvor
7. `%AppData%\Riftgate\connections.json` öffnen: kein Passwort im Klartext; `backups\` hat höchstens 5 Dateien
8. Drag & Drop: Verbindung in Ordner, Ordner in Ordner, zurück auf leere Fläche (oberste Ebene);
   Ordner in eigenen Unterordner geht nicht (Verbotszeichen); nach Neustart ist alles am neuen Ort

## Bekannte Probleme
- **Arbeitslaptop:** Eine Defender-Richtlinie der IT blockiert dort das Starten selbst gebauter `.exe`-Dateien
  (deshalb scheitern auch `dotnet run` und `dotnet test`). Die Richtlinie wird nicht umgangen. Auf dem Arbeitslaptop
  wird nur gebaut (`dotnet build`). App und Tests werden auf dem **privaten Laptop** geprüft.
- Textlängen sind fest auf Deutsch (resx folgt in Phase 5).
