# Fortschritt Riftgate

Stand: 10.12.2026

## Phasen

| Phase | Inhalt | Status |
|---|---|---|
| 1 | Grundgerüst: Projekt, Git, Theme, Hauptfenster (Dummy-Daten) | ✅ fertig, auf dem privaten Laptop getestet |
| 2 | Daten und Sicherheit: Datenmodell, Dialoge, JSON, DPAPI, Backups | ✅ fertig, auf dem privaten Laptop getestet (inkl. Drag & Drop) |
| 3 | RDP: Einbettung, Status, Resize, Fehlerbehandlung, Logging | ✅ fertig, am echten Server getestet (Windows Server, NLA) |
| 4 | Komfort: Drag & Drop (Grundfunktion schon in Phase 2), Suche, Kontextmenüs, Tastenkürzel, Startseite, SSH extern | ✅ fertig, getestet (SSH extern seit Phase 5b ersetzt) |
| 5 | Feinschliff: Logo/Icon, Light/Dark, DE/EN, Einstellungen (Willkommensbildschirm auf Wunsch entfernt) | ✅ fertig, vom Benutzer getestet (inkl. Taskleisten-Icon) |
| 5b | SSH im Tab: SSH.NET + xterm.js in WebView2, Server-Schlüssel prüfen (ersetzt SSH extern) | ✅ fertig, vom Benutzer getestet (echter SSH-Server) |
| 6a | Export/Import mit Master-Passwort, „Auf neuen PC umziehen“ (kein mRemoteNG-Import) | ✅ fertig, vom Benutzer getestet |
| 6b | ~~Portable Version~~ | ❌ vom Benutzer gestrichen (10.12.2026) |
| 7a | Installation und Updates (Velopack), Build/Tests/Release auf GitHub Actions | ✅ fertig, vom Benutzer getestet (Update-Test erst nach dem ersten Release) |
| 7b | README, Lizenz (MIT), SECURITY, CHANGELOG, Download-Webseite, Dependabot | ✅ fertig, **v1.0.0 veröffentlicht** (10.12.2026) |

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
- Skalierung: vom Benutzer am 10.12.2026 geprüft – passt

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
- ~~SSH extern~~ (seit Phase 5b durch SSH im Tab ersetzt, `SshLauncher` entfernt): `Services/SshLauncher` öffnete `wt.exe new-tab --title <Name> ssh -p <Port> <user@host>`,
  sonst `%SystemRoot%\System32\OpenSSH\ssh.exe` in einer Konsole, sonst verständliche Anleitung.
  Host/Benutzer werden streng geprüft (kein führendes „-“, kein „;“, keine Leerzeichen) gegen Options-/Befehls-Injektion.
  Kein Tab für SSH. Das gespeicherte Passwort wird **nicht** übergeben (ssh.exe kann das nicht sicher) – im Terminal eingeben
- Tests: `SearchTests`, `RecentConnectionsTests`, `SshTests` (89 Tests insgesamt)

### Testliste Phase 4
1. Suche: Teil eines Namens, eine IP, einen Ordnernamen eingeben; Esc; Enter öffnet ersten Treffer; Pfeil runter
2. Ctrl+F, Ctrl+N, Ctrl+W, Ctrl+Tab, Ctrl+Shift+Tab (Fokus nicht in der RDP-Sitzung); im Baum F2 und Entf
3. Mehrere Verbindungen öffnen, alle Tabs schliessen → Startseite zeigt sie unter „Zuletzt verwendet“; nach Neustart noch da

## Phase 5 erledigt (Feinschliff) – am 10.12.2026 getestet
- Entscheidungen des Benutzers:
  - Sprachwechsel DE/EN darf einen Neustart brauchen (Knopf „Jetzt neu starten“ in den Einstellungen)
  - Das bisherige XAML-Logo (lila Tor mit leuchtendem Spalt) ist das offizielle Logo
  - **Kein Willkommensbildschirm** (nachträglich am 10.12.2026 entfernt; Abweichung von PROJEKT.md)
  - **Kein Knopf „Aus mRemoteNG importieren“** (weder auf der Startseite noch anderswo)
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
- ~~Willkommensbildschirm~~: auf Wunsch des Benutzers wieder entfernt. Die Startseite zeigt immer Logo, Slogan,
  „Neue Verbindung“ und ggf. „Zuletzt verwendet“
- Tests: `SettingsViewModelTests` u. a. (100 Tests insgesamt, nach Entfernen des Willkommens-Tests)

### Testliste Phase 5
1. Sonne / Einstellungen: Dunkel, Hell, Wie Windows → sofort; nach Neustart gleich
2. Einstellungen → Sprache English → „Jetzt neu starten“ → alles englisch (Menüs, Dialoge, RDP-Meldungen); zurück auf Deutsch
3. Taskleiste und Alt+Tab zeigen das Riftgate-Icon

## Phase 5b (SSH im Tab) – am 10.12.2026 vom Benutzer getestet, alles funktioniert
- Entscheidung des Benutzers: Das externe Terminalfenster ist nicht in Ordnung, SSH läuft in einem Tab.
  Neue Abhängigkeiten vom Benutzer genehmigt: **SSH.NET** 2026.0.1, **Microsoft.Web.WebView2** 1.0.4370.26,
  **xterm.js** 6.0.0 + addon-fit 0.11.0 (MIT, als Dateien in `src/Riftgate/Terminal/vendor`, Lizenz in `LICENSE-xterm.txt`)
- `Ssh/SshConnection`: SSH.NET-Verbindung mit Shell (`xterm-256color`), Lese-Thread, Resize, Keep-Alive 30 s, Timeout 15 s
- **Passwort:** Das gespeicherte Passwort wird erst direkt vor dem Verbinden entschlüsselt und als `byte[]` an
  `PasswordAuthenticationMethod` übergeben, nach der Anmeldung genullt (kein String). Ohne gespeichertes Passwort
  fragt ein `PasswordDialog` einmalig nach (wird nicht gespeichert). Anmeldung mit SSH-Schlüsseldatei: noch nicht
- **Server-Schlüssel** (`Ssh/KnownHostsStore`, `%AppData%\Riftgate\known_hosts.json`, `schemaVersion`, atomar):
  beim ersten Verbinden Fingerabdruck (SHA256) zeigen und bestätigen lassen; hat er sich geändert, deutliche
  Warnung mit vorausgewähltem „Abbrechen“ (`HostKeyVerifier`). Beschädigte Datei wird beiseitegelegt
- `Ssh/SshSessionView`: Terminal = `Terminal/terminal.html` + `terminal.js` (xterm.js) in WebView2, über die
  erfundene Adresse `https://riftgate-terminal.example/` aus dem App-Ordner geladen; keine fremden Adressen, keine
  neuen Fenster, Browser-Menüs/Zoom/Kürzel aus. WebView2-Arbeitsordner: `%LocalAppData%\Riftgate\WebView2`
- Balken „Verbinde …“ bzw. bei Trennung Meldung + „Erneut verbinden“ über dem Terminal; das Terminal bleibt
  sichtbar (letzte Ausgabe lesbar). Fehler → verständliche Meldungen DE/EN (`SshErrorMessages`), nie Absturz
- **Tastatur:** Alle Tasten gehen an das Terminal (`TerminalWebView` gibt keine Kürzel an WPF weiter), damit
  Ctrl+W, Ctrl+B, Ctrl+F … in der Shell funktionieren. Ausnahme: Ctrl+Tab / Ctrl+Shift+Tab wechseln den Tab.
  Kopieren: Markieren + Ctrl+C (ohne Markierung = Abbruch an den Server) oder Ctrl+Shift+C;
  Einfügen: Ctrl+V / Ctrl+Shift+V; Rechtsklick = kopieren (mit Markierung) bzw. einfügen
- Terminal-Farben folgen Hell/Dunkel sofort (`ThemeService.Applied`)
- Entfernt: `Services/SshLauncher` (wt.exe/ssh.exe) und der SSH-Platzhalter im Tab
- Tests: `SshTests` neu (104 Tests insgesamt)

### Testliste Phase 5b
1. SSH-Verbindung **mit** gespeichertem Passwort öffnen → Tab mit Balken „Verbinde …“ → beim ersten Mal Rückfrage
   „Unbekannter Server“ mit Fingerabdruck → „Vertrauen und verbinden“ → Shell im Tab
2. Tab schliessen und die Verbindung neu öffnen → keine Rückfrage mehr
3. SSH-Verbindung **ohne** gespeichertes Passwort → Passwortabfrage; Abbrechen → „Nicht verbunden …“ + „Erneut verbinden“
4. Im Terminal: `ls --color`, `top` oder `htop`, `nano` / `vim`; Fenster vergrössern/verkleinern → Terminal passt sich an
5. Tasten: Ctrl+C bricht `top` ab, Ctrl+W löscht ein Wort, Ctrl+Tab wechselt den Tab
6. Text markieren + Ctrl+C, dann Ctrl+V bzw. Rechtsklick → Einfügen; Text aus Notepad im Terminal einfügen
7. `exit` → „Die Sitzung wurde beendet.“ + „Erneut verbinden“ (Terminal leert sich beim Neuverbinden)
8. Falsches Passwort, falscher Host, falscher Port → verständliche Meldung
9. Hell/Dunkel umschalten, während ein SSH-Tab offen ist → Terminal-Farben wechseln mit
10. RDP- und SSH-Tabs gemischt offen, hin- und herwechseln → beide bleiben verbunden

## Phase 6a (Export/Import, Umzug) – am 10.12.2026 vom Benutzer getestet, funktioniert
- Entscheidungen des Benutzers: Export/Import in den **Einstellungen** (Bereich „Daten & Umzug“); beim Import
  mit vorhandenen Verbindungen **nachfragen** (Alles ersetzen / Hinzufügen / Abbrechen); Phase 6 in 6a und 6b geteilt
- `Services/ConnectionExport`: Dateiformat `.riftgate` (JSON-Hülle: `format`, `schemaVersion`, `exportedAt`,
  `containsPasswords`, `encryption`, `data`)
  - **Mit Passwörtern:** Inhalt mit AES-256-GCM verschlüsselt, Schlüssel per PBKDF2-SHA256 mit 600 000 Durchläufen
    (in .NET eingebaut, kein Paket), Salt 16 Byte und Nonce 12 Byte zufällig, Kopfdaten als „Associated Data“
    mitgeschützt. Passwörter werden aus DPAPI entschlüsselt und als Bytes (kein String) in den Inhalt geschrieben,
    alle Klartext-Puffer danach genullt. Beim Import sofort wieder mit DPAPI für diesen PC verschlüsselt
  - **Ohne Passwörter:** nicht verschlüsselt (Namen, Hosts, Benutzer, Notizen), Hinweis nach dem Export
  - Auf diesem PC nicht lesbare Passwörter werden übersprungen und in der Meldung genannt
  - Beim Import geprüft: Format, Version, Verfahren, Durchläufe (600 000 bis 10 Mio.); falsches Master-Passwort
    oder veränderte Datei → erneute Abfrage mit Hinweis
- Dialoge: `MasterPasswordDialog` (Export: mit/ohne Passwörter, Master-Passwort zweimal, mind. 8 Zeichen;
  Import: einmal), `MessageDialog` mit optionalem dritten Knopf, Datei-Dialoge „Speichern unter“ / „Öffnen“
- Import: **Alles ersetzen** = Tabs schliessen, Liste ersetzen (IDs aus der Datei bleiben; die bisherige Liste
  liegt als Backup in `backups\`). **Hinzufügen** = neuer Ordner „Importiert &lt;Datum&gt;“, alle Einträge mit neuen IDs
- Einstellungen: neuer Bereich „Daten & Umzug“ mit Anleitung „Auf neuen PC umziehen“ (3 Schritte),
  „Exportieren …“, „Importieren …“ und „Datenordner öffnen“. Der Start-Hinweis bei unlesbaren Passwörtern
  verweist jetzt auf diesen Bereich
- Tests: `ExportTests` (126 Tests insgesamt)

### Testliste Phase 6a
1. Einstellungen (Zahnrad) → „Daten & Umzug“: Anleitung und drei Knöpfe sind da
2. „Exportieren …“ → „Mit Passwörtern“, Master-Passwort zu kurz / zweimal verschieden → Hinweis; dann gültig →
   Datei speichern → Meldung mit Anzahl Verbindungen, Ordner und Passwörter
3. Die `.riftgate`-Datei mit Notepad öffnen: keine Namen, Hosts oder Passwörter lesbar
4. „Importieren …“ → Datei wählen → falsches Master-Passwort → Hinweis, nochmals → richtiges → „Hinzufügen“ →
   neuer Ordner „Importiert …“; eine Verbindung daraus öffnen (Passwort funktioniert)
5. Nochmals importieren → „Alles ersetzen“ → offene Tabs schliessen sich, Liste ist wie in der Datei
6. „Exportieren …“ → „Ohne Passwörter“ → Hinweis „nicht verschlüsselt“; Import fragt kein Master-Passwort
7. Optional echter Umzug: Datei auf einen anderen PC / ein anderes Konto bringen und dort importieren

## Nach Phase 6a (10.12.2026)
- Bearbeiten-Dialog: Knopf „Passwort ändern“ entfernt (Wunsch des Benutzers). Neues Passwort: „Passwort
  entfernen“, dann im Eingabefeld eingeben. Der Knopf steht fest rechts, der Text schiebt sich nicht mehr darunter
- **Portable Version gestrichen** (Wunsch des Benutzers): wird nicht gebraucht. Phase 6 ist damit abgeschlossen
- Master-Passwort beim Export vergessen = Datei nicht mehr lesbar, keine Wiederherstellung (so gewollt)

## Phase 7a (Installation, Updates, GitHub Actions) – am 10.12.2026 vom Benutzer getestet, funktioniert
- Entscheidungen des Benutzers: Lizenz **MIT**; Phase 7 in 7a und 7b geteilt; das Repository ist noch **privat**,
  der Benutzer stellt es am Ende von 7b selbst auf öffentlich (vorher funktionieren Downloads und Updates
  für andere nicht)
- **Velopack 1.2.161** (Paket) und `vpk` 1.2.161 als lokales Tool (`dotnet-tools.json`, `dotnet tool restore`)
- `Program.cs`: `VelopackApp.Build().Run()` als Erstes
- `Services/UpdateService` (`IUpdateService`, `VelopackUpdateService`): Releases von
  `github.com/Adidjo/riftgate`; einzige Netzwerkverbindung der App, keine Daten gesendet. In einer
  Entwicklungsversion (nicht installiert) wird nicht gesucht
- Beim Start still im Hintergrund suchen (abschaltbar), bei einem Fund dezenter Knopf „Update x.y.z verfügbar“
  in der Statusleiste. Installieren erst nach Klick und Rückfrage (Warnung bei offenen Verbindungen); vorher
  Einstellungen speichern und Sitzungen trennen, dann Neustart
- Einstellungen: Bereich „Updates“ mit „Beim Start nach Updates suchen“ und „Jetzt suchen“ (mit Rückmeldung)
- `settings.json`: neues Feld `checkForUpdates` (Standard true)
- `tools/Build-Release.ps1`: `dotnet publish` self-contained für win-x64 und win-arm64, `vpk pack` (eigener
  Kanal pro Architektur, keine portable ZIP), optional Delta zum letzten Release, Upload als GitHub Release.
  Optionale Code-Signierung über die Secrets `SIGN_CERT_BASE64` / `SIGN_CERT_PASSWORD`. Lokal ausprobiert:
  `Riftgate-win-x64-Setup.exe` (88 MB) entsteht, ARM64 lässt sich veröffentlichen
- `.github/workflows/ci.yml`: Build und Tests bei jedem Push/PR; `release.yml`: bei Tag `v*` testen, bauen,
  packen, veröffentlichen
- Version: lokal 0.1.0 aus `Directory.Build.props`, im Release aus dem Git-Tag
- Hinweis: Velopack installiert nach `%LocalAppData%\Riftgate`; dort liegt auch der WebView2-Zwischenspeicher
  (wird bei der Deinstallation mit entfernt). Verbindungen und Einstellungen bleiben in `%AppData%\Riftgate`
- Tests: `UpdateTests` (139 Tests insgesamt)

### Testliste Phase 7a
1. `pwsh tools/Build-Release.ps1 -Version 0.1.0 -Runtimes win-x64` → `artifacts\releases\win-x64\Riftgate-win-x64-Setup.exe`
2. Setup starten → installiert ohne Adminrechte, Riftgate startet; Startmenü- und Desktop-Verknüpfung da;
   Verbindungen von vorher sind da (gleicher Datenordner)
3. Einstellungen → „Updates“: Häkchen abschalten/einschalten bleibt nach Neustart erhalten
4. „Jetzt suchen“ → Meldung (solange das Repository privat ist bzw. es kein Release gibt: „hat nicht geklappt“)
5. Aus Visual Studio / `dotnet run` gestartet: „Jetzt suchen“ → „nur in der installierten Version“
6. Windows-Einstellungen → Apps → Riftgate deinstallieren → Verbindungen in `%AppData%\Riftgate` bleiben
7. Echter Update-Test erst nach dem ersten Release (nach 7b, Repository öffentlich): v0.1.0 installieren,
   Tag v0.1.1 pushen → Hinweis in der Statusleiste → Klick → Riftgate startet in 0.1.1

- An die Taskleiste anheften: geht mit der installierten Version (Startmenü → Rechtsklick). Eine alte
  Verknüpfung auf `bin\Debug` hatte die Option nicht; das Setup hat sie ersetzt

## Phase 7b (Projekt öffentlich machen) – fertig am 10.12.2026, Riftgate 1.0.0 veröffentlicht
- Repository öffentlich, GitHub Pages aktiv (https://adidjo.github.io/riftgate/), vertrauliche
  Sicherheitsmeldungen eingeschaltet (alles vom Benutzer bzw. geprüft)
- Release **v1.0.0**: https://github.com/Adidjo/riftgate/releases/tag/v1.0.0 – Workflow in 2½ Minuten
  durchgelaufen, `Riftgate-win-x64-Setup.exe` (88 MB) und `Riftgate-win-arm64-Setup.exe` (81 MB), Download-
  Links der Webseite (`releases/latest/download/...`) geprüft. Release-Beschreibung von Hand aus dem CHANGELOG
- `Directory.Build.props`: lokale Version 1.0.0

- Entscheidung des Benutzers: Bild für README und Webseite ist nur `docs/design/Riftgate Hauptansicht.png`
  (verkleinert auf 1600 px als `docs/assets/screenshot.png`; Namen und Adressen darin sind erfunden)
- `README.md` (Englisch und Deutsch): Funktionen, Download, Voraussetzungen, Tastenkürzel, Entwicklung auf
  einem neuen PC, Releases, Code-Signierung, Sicherheit, Lizenz
- `LICENSE` (MIT), `SECURITY.md` (Meldung über GitHub „Report a vulnerability“, Passwortschutz erklärt),
  `CHANGELOG.md` (Abschnitt „Unreleased“ für die erste Version)
- Download-Webseite `docs/index.html` (+ `docs/assets/`, `docs/.nojekyll`): eine Seite ohne fremde Skripte,
  Schriften oder Zähler, Stil der App, Deutsch/Englisch umschaltbar, Download-Knöpfe direkt auf das Setup im
  neuesten Release
- `.github/dependabot.yml`: wöchentlich NuGet und GitHub Actions; Velopack und vpk als Gruppe
- Workflows auf `actions/checkout@v7` und `actions/setup-dotnet@v6` (Node 24) gehoben

### Schritte für den Benutzer (nach dem Commit)
1. GitHub → Repository → Settings → General → ganz unten „Change visibility“ → **Public**
2. Settings → Pages → Source „Deploy from a branch“, Branch `main`, Ordner `/docs` → Save
   (Webseite: https://adidjo.github.io/riftgate/)
3. Settings → Security → „Private vulnerability reporting“ einschalten (für SECURITY.md)
4. Erstes Release: im CHANGELOG „Unreleased“ durch die Version ersetzen, dann `git tag v1.0.0` und
   `git push origin v1.0.0` (oder eine andere Versionsnummer)

## Offen / als Nächstes
- ✅ Echter Update-Test am 10.12.2026 vom Benutzer bestätigt: installierte 0.1.0 zeigte „Update 1.0.0
  verfügbar“ und lief nach dem Klick als 1.0.0
- **Projekt ist fertig** (Stand 10.12.2026): alle Phasen abgeschlossen, Riftgate 1.0.0 öffentlich
- Updates erreichen die Benutzer nur über ein neues Release. Neue Version veröffentlichen: CHANGELOG ergänzen,
  `git tag vX.Y.Z`, `git push origin vX.Y.Z` (Release-Beschreibung danach mit `gh release edit` oder auf GitHub)
- Dependabot schlägt wöchentlich Paket-Updates als Pull Request vor; Sicherheitsupdates prüfen, übernehmen
  und dann ein neues Release machen, damit sie bei den Benutzern ankommen
- Optional später: Code-Signierung (Zertifikat, entfernt die SmartScreen-Warnung), SSH-Anmeldung mit
  Schlüsseldatei (z. B. `id_ed25519`) und „keyboard-interactive“
- **Kein Import aus mRemoteNG** – auf Wunsch des Benutzers komplett gestrichen (10.12.2026)

### Testliste Phase 2
Am 10.12.2026 auf dem privaten Laptop getestet: alle 47 Unit-Tests grün, Testliste 1–8 vom Benutzer bestätigt,
connections.json ohne Klartext-Passwort.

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
