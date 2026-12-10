# Projekt: Riftgate

**Riftgate – Alle Server. Ein Tor.**
Ein moderner Verbindungsmanager für RDP und SSH unter Windows. Ersatz für mRemoteNG:
gleiche Idee, aber zeitgemässes Design, sichere Passwortspeicherung und einfache Installation.

Du bist ein erfahrener C#/WPF-Entwickler. Baue mit mir diese Windows-Desktop-App.
Ich bin kein C#-Profi. Erkläre deshalb kurz was du machst und halte den Code sauber,
einfach und gut kommentiert. Die App wird später öffentlich zum Download angeboten.

---

## 1. Tech-Stack

- .NET 10 (LTS), C#, WPF
- MVVM mit CommunityToolkit.Mvvm
- UI-Bibliothek: WPF-UI (lepoco/wpfui) für Fluent-Design
- Speicherung: JSON in %AppData%\Riftgate\ mit System.Text.Json
- Passwortschutz: Windows DPAPI (System.Security.Cryptography.ProtectedData)
- RDP: Microsoft RDP ActiveX Control (mstscax.dll), eingebettet über WindowsFormsHost
- Installer und Updates: Velopack
- Tests: xUnit
- Keine weiteren Abhängigkeiten ohne Rückfrage

---

## 2. Design und Marke

- Design-Vorlage: Die Bilder in docs/design/ zeigen, wie die App ungefähr aussehen soll
  ("Riftgate Hauptansicht.png" und "Riftgate Startseite eingeklappt.png"). Orientiere dich
  an Aufbau, Farben und Abständen
- Modern aber praktisch: ruhig, aufgeräumt, keine verspielten Animationen
- Dark Mode als Standard, Light Mode umschaltbar
- Akzentfarbe: kühles Violett-Blau (Vorschlag #7C6CFF), sparsam eingesetzt
- Schrift Segoe UI Variable, Icons aus Segoe Fluent Icons
- Kompakte Abstände, damit viele Verbindungen auf einen Blick sichtbar sind
- FluentWindow mit eigener TitleBar von WPF-UI, passend zum Theme
- Logo: ein schmaler, leuchtender senkrechter Spalt (das "Rift") in einem abgerundeten Tor.
  Erstelle es als SVG und daraus ein App-Icon (.ico) in allen Grössen von 16 bis 256 px
- Slogan in der App (Info-Dialog, Startseite) und auf der Webseite:
  DE "Alle Server. Ein Tor." / EN "Every server, one gate."

---

## 3. Layout

**Links – Seitenleiste**
- Baumansicht mit Ordnern (auch verschachtelt) und den Verbindungen darin
- Suchfeld oben, das den Baum live filtert (Name und Host)
- Buttons "Neuer Ordner" und "Neue Verbindung"
- Einklappbar per Button (Hamburger-Icon) und Ctrl+B. Eingeklappt bleibt eine schmale Leiste
  mit Icons sichtbar
- Breite per Splitter verstellbar. Breite und Zustand werden gespeichert

**Rechts – Arbeitsbereich**
- Jede geöffnete Verbindung ist ein Tab (Protokoll-Icon, Name, Schliessen-Button,
  Mittelklick schliesst)
- Startseite wenn kein Tab offen ist: Logo, Slogan, zuletzt verwendete Verbindungen
  und Button "Neue Verbindung"

**Unten – schmale Statusleiste** (z. B. "Verbunden mit server01")

---

## 4. Funktionen

- Ordner: erstellen, umbenennen, löschen (mit Rückfrage), verschachteln
- Verbindungen: erstellen, bearbeiten, duplizieren, löschen
- Drag & Drop: Verbindungen und Ordner verschieben. Ein Ordner darf nie in sich selbst
  oder in einen eigenen Unterordner verschoben werden
- Rechtsklick-Kontextmenü: Verbinden, Bearbeiten, Duplizieren, Umbenennen, Löschen
- Doppelklick auf eine Verbindung öffnet sie in einem neuen Tab
- Felder pro Verbindung: Name, Protokoll (RDP/SSH), Host, Port, Benutzer, Domäne,
  Passwort, Notizen
- Auf-/Zugeklappt-Zustand der Ordner wird gespeichert
- Tastenkürzel: Ctrl+B (Seitenleiste), Ctrl+F (Suche), Ctrl+N (neue Verbindung),
  Ctrl+W (Tab schliessen), Ctrl+Tab (nächster Tab), F2 (umbenennen), Entf (löschen)

---

## 5. Passwortsicherheit (sehr wichtig)

- Passwörter NIE im Klartext speichern: nicht in JSON, nicht in Logs, nicht in Fehlermeldungen
- Verschlüsseln mit ProtectedData.Protect(..., DataProtectionScope.CurrentUser) plus
  app-spezifischer Entropy. In der JSON-Datei steht nur der verschlüsselte Blob als Base64
- Im Speicher das Passwort nur verschlüsselt (byte[]) halten. Erst direkt vor dem
  Verbindungsaufbau entschlüsseln. Danach das Klartext-Array mit
  CryptographicOperations.ZeroMemory überschreiben
- Im Bearbeiten-Dialog eine PasswordBox verwenden. Das gespeicherte Passwort wird nie
  angezeigt, nur "Passwort ändern" oder "Passwort entfernen"
- Kein SecureString verwenden (von Microsoft für neuen Code nicht mehr empfohlen)
- Einschränkung: Das RDP-Control verlangt das Passwort zwingend als String
  (ClearTextPassword). Halte diesen String so kurz wie möglich am Leben und dokumentiere
  diese Einschränkung im Code
- Export/Import als verschlüsselte Datei mit Master-Passwort: AES-GCM, Schlüssel per
  PBKDF2-SHA256 mit mindestens 600 000 Iterationen oder Argon2id, zufälliger Salt und Nonce.
  Option "Export ohne Passwörter"
- Wenn ein Passwort nicht entschlüsselt werden kann (z. B. nach einem PC-Wechsel oder wenn
  der Datenordner kopiert wurde): nicht abstürzen. Betroffene Verbindungen im Baum markieren,
  beim Start einmal verständlich erklären was passiert ist und "Passwort neu eingeben"
  anbieten. Hinweis auf den Export mit Master-Passwort für den nächsten Umzug
- Im Menü einen gut sichtbaren Punkt "Auf neuen PC umziehen" mit kurzer Anleitung
  (Export auf dem alten PC, Import auf dem neuen)
- Unit-Tests: Verschlüsselungs-Roundtrip, Export/Import-Roundtrip und ein Test, der prüft,
  dass die JSON-Datei kein Klartextpasswort enthält

---

## 6. RDP-Einbettung (technische Vorgaben)

- Kein COMReference/AxImp, das funktioniert mit "dotnet build" nicht zuverlässig.
  Stattdessen eine eigene Klasse, die von System.Windows.Forms.AxHost erbt, mit der CLSID
  von MsRdpClient9NotSafeForScripting: 8B918B82-7985-4C24-89DF-C33AD2BBFBCD
- Zugriff über GetOcx() mit dynamic (Late Binding):
  Server, UserName, Domain, DesktopWidth, DesktopHeight,
  AdvancedSettings9.RDPPort, AdvancedSettings9.ClearTextPassword,
  AdvancedSettings9.EnableCredSspSupport = true (nötig für NLA), Connect(), Disconnect()
- Events (OnConnected, OnDisconnected mit Grund-Code) auswerten. Die Disconnect-Codes in
  verständliche Meldungen auf Deutsch und Englisch übersetzen
- Bei Grössenänderung die Auflösung anpassen über UpdateSessionDisplaySettings
  (mit try/catch, Fallback: SmartSizing)
- WICHTIG: Ein WindowsFormsHost wird zerstört wenn er aus dem Visual Tree entfernt wird.
  Darum NICHT TabControl mit ItemsSource für die Sitzungsinhalte verwenden. Stattdessen:
  separate Tab-Leiste (z. B. horizontale ListBox) und alle Sitzungen übereinander in einem
  Grid. Nur die aktive ist sichtbar (Visibility). So bleiben Verbindungen beim Tab-Wechsel
  bestehen
- Im csproj UseWPF und UseWindowsForms aktivieren. Die globalen Usings System.Windows.Forms
  und System.Drawing entfernen, um Namenskonflikte zu vermeiden
- Ich teste RDP selbst an einem echten Server. Baue gutes Logging ein (ohne Passwörter),
  damit ich dir Fehler zurückmelden kann

---

## 7. SSH

- Zuerst: SSH öffnet extern Windows Terminal (wt.exe ssh benutzer@host -p port),
  Fallback ssh.exe
- Später optional: eingebettetes Terminal mit SSH.NET

---

## 8. Speicherung

- Atomar speichern: zuerst in eine temporäre Datei schreiben, dann ersetzen
- Automatisches Backup der letzten 5 Versionen
- Versioniertes JSON-Schema (Feld "schemaVersion")
- Installierte Version: Daten in %AppData%\Riftgate\
- Portable Version: Daten neben der EXE. Passwörter dort nur mit Master-Passwort verschlüsselt,
  da DPAPI an Benutzer und PC gebunden ist
- Keine Telemetrie. Ausser der Update-Prüfung werden keine Daten übertragen

---

## 9. Für alle verständlich

- Sprachen Deutsch und Englisch (resx), automatisch nach Windows-Sprache, umschaltbar
- Erster Start: kurzer Willkommensbildschirm mit "Erste Verbindung anlegen" und
  "Aus mRemoteNG importieren"
- Fehlermeldungen verständlich formulieren, keine technischen Codes ohne Erklärung
- Vollständig per Tastatur bedienbar, AutomationProperties.Name setzen, Kontraste prüfen
- Bei Verbindungsfehlern darf die App nie abstürzen

---

## 10. Import aus mRemoteNG

- confCons.xml einlesen: Ordnerstruktur und Verbindungen (RDP und SSH) übernehmen
- Passwörter übernehmen, falls möglich. Recherchiere dazu das Dateiformat. mRemoteNG steht
  unter GPL: nur das Format nachbauen, keinen Code kopieren
- Nach dem Import eine Zusammenfassung anzeigen (z. B. "42 Verbindungen, 7 Ordner importiert")

---

## 11. Verteilung: Download für alle

**Installation und Updates**
- Velopack (NuGet-Paket "Velopack" und CLI "vpk"). Den Velopack-Bootstrap in eine eigene
  Main-Methode setzen, nicht in App.xaml.cs
- Self-contained Build für win-x64 und win-arm64: Benutzer müssen kein .NET installieren
- Installation pro Benutzer ohne Adminrechte
- Zusätzlich eine portable Version (ZIP)
- Beim Start im Hintergrund nach Updates suchen, dezenter Hinweis "Update verfügbar",
  Installation erst nach Klick. In den Einstellungen abschaltbar
- Versionsnummer (SemVer aus dem Git-Tag) im Info-Dialog anzeigen

**Build und Release automatisieren**
- GitHub-Repository mit GitHub Actions (windows-latest)
- Bei jedem Push: Build und Tests
- Bei einem Git-Tag (z. B. v1.2.0): Release bauen, mit vpk packen und als GitHub Release
  veröffentlichen (Setup.exe, portable ZIP, Update-Pakete)
- Code-Signierung im Workflow vorbereiten (optionaler Schritt mit Secrets).
  Releases müssen aber auch ohne Zertifikat funktionieren
- Nichts was für Build oder Release nötig ist darf nur auf meinem Laptop liegen. Alles gehört
  ins Repository oder in die GitHub Secrets. Ich muss jederzeit auf einem neuen PC mit
  "git clone" weitermachen können. Beschreibe das Einrichten eines neuen Entwicklungs-PCs
  im README (Abschnitt "Entwicklung")

**Projekt öffentlich machen**
- README auf Deutsch und Englisch mit Logo, Screenshots, Download-Link und
  Systemanforderungen (Windows 10/11, x64/ARM64)
- LICENSE (frag mich vorher: MIT oder GPL-3.0)
- SECURITY.md (wie man Sicherheitslücken meldet), CHANGELOG.md
- Download-Webseite mit GitHub Pages: Logo, Slogan, Screenshot, Funktionen und
  ein Button zum neuesten Release. Im gleichen Stil wie die App
- Dependabot für Abhängigkeits-Updates aktivieren

---

## 12. Projektstruktur (Vorschlag)

```
Riftgate/
  src/Riftgate/
    Models/        (FolderNode, ConnectionNode, Protocol)
    ViewModels/
    Views/         (MainWindow, ConnectionDialog, Startseite, Einstellungen)
    Services/      (ConnectionStore, CredentialProtector, SettingsService, UpdateService)
    Import/        (MRemoteNgImporter)
    Rdp/           (RdpClientHost, RdpSessionView)
    Resources/     (Strings.de.resx, Strings.en.resx)
    Themes/
    Assets/        (Logo, Icons)
  tests/Riftgate.Tests/
  docs/            (GitHub-Pages-Webseite)
  docs/design/     (Design-Vorlagen als PNG)
  .github/workflows/
  PROJEKT.md       (diese Datei)
  CLAUDE.md
  FORTSCHRITT.md
```

---

## 13. Arbeitsweise

- Lege in Phase 1 eine **CLAUDE.md** an mit den festen Regeln aus dieser Datei
  (Sprache, Passwortregeln, RDP-Vorgaben, Arbeitsweise)
- Führe eine **FORTSCHRITT.md**: was erledigt ist, was offen ist, bekannte Probleme.
  Aktualisiere sie am Ende jeder Phase. So kann ich jederzeit eine neue Sitzung starten
  und du weisst wo wir stehen
- Arbeite in Phasen. Nach jeder Phase:
  1. "dotnet build" und Tests ausführen, Fehler beheben
  2. mir kurz zeigen was neu ist und wie ich es teste
  3. nach meinem OK einen Git-Commit machen
  4. erst dann mit der nächsten Phase weitermachen
- Ich arbeite von mehreren Laptops aus. Darum in Phase 1:
  - global.json anlegen, damit überall dieselbe .NET-SDK-Version verwendet wird
  - passende .gitignore (bin/, obj/, .vs/, *.user) und .gitattributes (einheitliche Zeilenenden)
  - Am Ende jeder Sitzung committen und pushen. Zu Beginn jeder Sitzung zuerst "git pull"
    und FORTSCHRITT.md lesen
- Lieber kleine, funktionierende Schritte als grosse Umbauten
- Wenn etwas unklar ist: fragen statt raten

---

## 14. Phasen

1. **Grundgerüst:** Projekt, Git, CLAUDE.md, FORTSCHRITT.md, Theme, Hauptfenster mit
   einklappbarer Seitenleiste und Tab-Bereich (Dummy-Daten). Lege mit der GitHub CLI
   ein **privates** Repository "riftgate" an (gh repo create riftgate --private --source . --push).
   Frag mich vorher kurz. Öffentlich wird es erst in Phase 7
2. **Daten und Sicherheit:** Datenmodell, Ordner und Verbindungen verwalten, Dialoge,
   JSON-Speicherung, DPAPI, Backups, Tests
3. **RDP:** Einbettung in Tabs, Statusanzeige, Resize, Fehlerbehandlung, Logging
4. **Komfort:** Drag & Drop, Suche, Kontextmenüs, Tastenkürzel, Startseite, SSH extern
5. **Feinschliff:** Logo und Icon, Light/Dark-Umschaltung, Deutsch/Englisch,
   Willkommensbildschirm, Einstellungen
6. **Import und Export:** mRemoteNG-Import, verschlüsselter Export/Import mit Master-Passwort,
   portable Version
7. **Verteilung:** Velopack, GitHub Actions, Releases, README, Lizenz, Download-Webseite

---

## Start

Lies diese Datei vollständig. Mach dann einen kurzen Plan für Phase 1 und stelle
Rückfragen falls etwas unklar ist. Starte erst nach meinem OK.
