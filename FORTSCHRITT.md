# Fortschritt Riftgate

Stand: 10.12.2026

## Phasen

| Phase | Inhalt | Status |
|---|---|---|
| 1 | Grundgerüst: Projekt, Git, Theme, Hauptfenster (Dummy-Daten) | ✅ fertig, auf dem privaten Laptop getestet |
| 2 | Daten und Sicherheit: Datenmodell, Dialoge, JSON, DPAPI, Backups | ✅ fertig, auf dem privaten Laptop getestet (inkl. Drag & Drop) |
| 3 | RDP: Einbettung, Status, Resize, Fehlerbehandlung, Logging | ✅ fertig, am echten Server getestet (Windows Server, NLA) |
| 4 | Komfort: Drag & Drop (Grundfunktion schon in Phase 2), Suche, Kontextmenüs, Tastenkürzel, Startseite, SSH | ✅ fertig, getestet (SSH noch ohne echten SSH-Server) |
| 5 | Feinschliff: Logo/Icon, Light/Dark, DE/EN, Willkommen, Einstellungen | ✅ fertig (Willkommensbildschirm und Taskleisten-Icon noch nicht vom Benutzer geprüft) |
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
- Logo als XAML-Vektorgrafik (seit Phase 5 offiziell)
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

## Phase 3 erledigt (RDP) – am 10.12.2026 am echten Server getestet
- `Rdp/RdpClientHost`: AxHost mit CLSID von MsRdpClient9NotSafeForScripting, Zugriff per `dynamic`,
  Ereignisse über eigene `IMsTscAxEvents`-Schnittstelle (nur benötigte DispIds) und `ConnectionPointCookie`
- Einstellungen: NLA/CredSSP an, AuthenticationLevel 2 (Zertifikatswarnung wie mstsc), Auto-Reconnect,
  Zwischenablage, 32 Bit Farbtiefe, Auflösung = Grösse des Tabs in echten Pixeln
- Passwort: erst direkt vor `Connect()` entschlüsselt, Bytes sofort genullt; der String für `ClearTextPassword`
  wird direkt im Aufruf erzeugt (dokumentierte Ausnahme). Unlesbares Passwort → Hinweis statt Verbindungsversuch
- `Rdp/RdpSessionView`: Balken „Verbinde …“, nach Trennung Meldung + „Erneut verbinden“ (WPF-Inhalt nie über
  dem RDP-Fenster, wegen Airspace). Nach schwerem Fehler wird das Control beim Neuverbinden neu erzeugt
- Resize: 400 ms nach dem letzten Grössenwechsel `UpdateSessionDisplaySettings`. Kurz nach der Anmeldung meldet
  der Server oft E_UNEXPECTED („noch nicht bereit“) → bis zu 20 Wiederholungen (~8 s); erst bei echtem
  „kann nicht“ dauerhaft SmartSizing. Im Test war die Anpassung nach 1–5 Wiederholungen erfolgreich
- Tastatur: `KeyboardHookMode = 1` → Windows-Taste, Alt+Tab usw. gehen an den Server, solange die Sitzung den
  Fokus hat. Jeder Klick ausserhalb der Sitzung (WPF-Fläche und Titelleiste über `WM_NCLBUTTONDOWN`) holt den
  Fokus zurück (`Keyboard.ClearFocus` + `SetFocus`, siehe `MainWindow.TakeKeyboardFromSession`). Tab-Wechsel
  fokussiert die Sitzung nicht automatisch; erst ein Klick hinein. Ctrl+Alt+Del am Server: Ctrl+Alt+End
- Trenn-Codes → verständliche Meldungen DE/EN (`RdpDisconnectReasons`, Sprache nach Windows-Oberfläche),
  unbekannte Codes mit Windows-Beschreibung; immer mit Code für die Fehlersuche
- Tab-Zustand (`SessionState`) im `SessionTabViewModel`; Statusleiste zeigt „Verbinde mit …“, „Verbunden: …“, „Getrennt: …“
- Tab schliessen / App beenden trennt die Sitzungen sauber (`Detach` → `Closed`, `CloseAllTabs`)
- Logging: `Services/Log` (eigene Klasse, kein Paket), `%AppData%\Riftgate\logs\riftgate-JJJJMMTT.log`,
  14 Tage aufbewahrt, nie Passwörter. Globale Fehlerbehandlung: UI-Fehler werden geloggt und gemeldet, App läuft weiter
- SSH-Tabs zeigten bis Phase 4 einen Platzhalter (seit Phase 4: SSH extern in Windows Terminal)
- Tests: `RdpDisconnectReasonsTests`, `SessionTabTests` (57 Tests insgesamt)
- Noch nicht: Skalierung (DPI) an den Server weitergeben – bei hoher Windows-Skalierung wirkt der Remote-Desktop klein

### Testliste Phase 3
1. RDP-Verbindung mit gespeichertem Passwort öffnen → Balken „Verbinde …“, dann Desktop im Tab
2. Fenster vergrössern/verkleinern, Seitenleiste ein-/ausklappen → Auflösung passt sich an (oder Bild wird skaliert)
3. Zwischen mehreren Tabs wechseln → Sitzungen bleiben verbunden, Tastatur geht an den aktiven Tab
4. Falsches Passwort, falscher Host, ausgeschalteter Server → verständliche Meldung + „Erneut verbinden“
5. Auf dem Server abmelden → Meldung „abgemeldet“, keine Fehlermeldung
6. Tab schliessen und App beenden, während verbunden → kein Absturz
7. Log unter `%AppData%\Riftgate\logs\` ansehen: Verbindungsablauf steht drin, kein Passwort

## Phase 4 erledigt (Komfort) – am 10.12.2026 getestet
- **Suche** (nach Test-Feedback umgebaut): Während der Suche ersetzt eine **flache Trefferliste** den Baum –
  nur passende Verbindungen (Name oder Host, Gross-/Kleinschreibung egal), **keine Ordner**, Ordnerpfad klein darunter.
  Der Baum selbst bleibt unverändert. „Keine Verbindung gefunden.“ bei 0 Treffern.
  Im Suchfeld: Esc leert, Enter öffnet den ersten Treffer, Pfeil runter springt in die Treffer.
  In der Trefferliste: Doppelklick/Enter öffnet, Rechtsklick-Menü, F2, Entf, Esc beendet die Suche.
  Neue oder verschobene Einträge beenden die Suche, damit sie sichtbar sind
- **Löschen-Rückfrage** (Wunsch des Benutzers): „Löschen“ ist vorausgewählt → Entf, Enter löscht; Esc bricht ab
- **Tastenkürzel:** Ctrl+F (Suche), Ctrl+N (neue Verbindung), Ctrl+W (Tab schliessen), Ctrl+Tab / Ctrl+Shift+Tab
  (Tab wechseln), im Baum F2 (umbenennen) und Entf (löschen); Kürzel stehen auch im Rechtsklick-Menü.
  Hat eine RDP-Sitzung den Fokus, gehen die Tasten an den Server (gewollt)
- **Zuletzt verwendet:** echte Liste (neueste zuerst, max. 6), in `settings.json` (`recentConnectionIds`) gespeichert;
  gelöschte Verbindungen werden übersprungen
- **SSH extern:** `Services/SshLauncher` öffnet `wt.exe new-tab --title <Name> ssh -p <Port> <user@host>`,
  sonst `%SystemRoot%\System32\OpenSSH\ssh.exe` in einer Konsole, sonst verständliche Anleitung.
  Host/Benutzer werden streng geprüft (kein führendes „-“, kein „;“, keine Leerzeichen) gegen Options-/Befehls-Injektion.
  Kein Tab für SSH. Das gespeicherte Passwort wird **nicht** übergeben (ssh.exe kann das nicht sicher) – im Terminal eingeben
- Tests: `SearchTests`, `RecentConnectionsTests`, `SshTests` (89 Tests insgesamt)

### Testliste Phase 4
1. Suche: Teil eines Namens, eine IP, einen Ordnernamen eingeben; Esc; Enter öffnet ersten Treffer; Pfeil runter
2. Ctrl+F, Ctrl+N, Ctrl+W, Ctrl+Tab, Ctrl+Shift+Tab (Fokus nicht in der RDP-Sitzung); im Baum F2 und Entf
3. Mehrere Verbindungen öffnen, alle Tabs schliessen → Startseite zeigt sie unter „Zuletzt verwendet“; nach Neustart noch da
4. SSH-Verbindung öffnen → Windows Terminal mit `ssh -p … user@host`, Passwort dort eingeben

## Phase 5 erledigt (Feinschliff) – am 10.12.2026 getestet
- Entscheidungen des Benutzers:
  - Sprachwechsel DE/EN darf einen Neustart brauchen (Knopf „Jetzt neu starten“ in den Einstellungen)
  - Das bisherige XAML-Logo (lila Tor mit leuchtendem Spalt) ist das offizielle Logo
  - Willkommensbildschirm **ohne** Knopf „Aus mRemoteNG importieren“
  - Titel (Logo, Name, Slogan) **mittig über der Seitenleiste** (folgt Splitter; eingeklappt nur Logo)
  - **Kein** „Log-Ordner öffnen“ und kein Log-Hinweis in der Oberfläche (das Log läuft im Hintergrund weiter)
- **Hell/Dunkel:** Farben in `Themes/Colors.Dark.xaml` / `Colors.Light.xaml` (gleiche Schlüssel), überall
  `DynamicResource`. `Services/ThemeService` tauscht die Farbdatei und schaltet WPF-UI mit; Dunkel, Hell oder
  „Wie Windows“ (Registry `AppsUseLightTheme`). Sonnen-Knopf schaltet sofort um, wird sofort in `settings.json` (`theme`) gespeichert
- **Einstellungen** (Zahnrad in der Seitenleiste, Ctrl+,): Design, Sprache, Info (Logo, Version, Slogan),
  „Datenordner öffnen“. Änderungen wirken sofort, nur „Schliessen“
- **Deutsch/Englisch:** `Resources/Strings.resx` (Englisch, Rückfall) und `Strings.de.resx` (Deutsch), ~180 Texte
  inkl. RDP-Trennmeldungen. Klasse `Strings` wird beim Build erzeugt (MSBuild `StronglyTyped*`, kein Paket);
  ein eigenes Target im csproj sorgt dafür, dass XAML sie per `{x:Static res:Strings.…}` kennt.
  Sprache „Wie Windows“ (Standard), Deutsch oder English, in `settings.json` (`language`), gilt nach Neustart.
  Log-Texte bleiben deutsch. Neue Texte: JSON-Datei + `tools/Add-Strings.ps1`. Tests laufen fest auf Deutsch (`TestCulture`)
- **Logo:** `Assets/riftgate.svg`, `Assets/riftgate.ico` (16–256 px) als App-Icon; das Icon erzeugt
  `pwsh -STA tools/Build-Icon.ps1` direkt aus dem XAML-Logo in `Themes/Riftgate.xaml` (eine einzige Vorlage)
- **Willkommensbildschirm:** Solange es keine Verbindung gibt, zeigt die Startseite eine Karte mit drei Schritten,
  Tastenkürzeln und „Erste Verbindung anlegen“
- Tests: `SettingsViewModelTests` u. a. (101 Tests insgesamt)

### Testliste Phase 5
1. Sonne / Einstellungen: Dunkel, Hell, Wie Windows → sofort; nach Neustart gleich
2. Einstellungen → Sprache English → „Jetzt neu starten“ → alles englisch (Menüs, Dialoge, RDP-Meldungen); zurück auf Deutsch
3. Taskleiste und Alt+Tab zeigen das Riftgate-Icon
4. Ohne Verbindungen (z. B. `connections.json` kurz wegschieben): Willkommensbildschirm mit „Erste Verbindung anlegen“

## Offen / als Nächstes
- **Phase 6 (Import/Export)** beginnen: mRemoteNG-Import, verschlüsselter Export, portable Version
- Willkommensbildschirm und Taskleisten-Icon vom Benutzer noch prüfen lassen
- SSH an einem echten SSH-Server ausprobieren (Windows Terminal öffnet sich, Passwort dort eingeben)
- Hinweis aus Phase 3: Lernt man eine Verbindung versehentlich als SSH an, zeigt der Tab nur den Platzhalter
  (so geschehen beim ersten Test mit DC01)
- Phase 2 am 10.12.2026 auf dem privaten Laptop getestet: alle 47 Unit-Tests grün, Testliste 1–8 vom Benutzer
  bestätigt, connections.json ohne Klartext-Passwort
- Knopf „Aus mRemoteNG importieren“ auf der Startseite auf Wunsch entfernt (der Import kommt in Phase 6;
  wo er dann erscheint, mit dem Benutzer klären – nicht im Willkommensbildschirm)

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
