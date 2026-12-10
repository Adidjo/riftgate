# Security / Sicherheit

**English** · [Deutsch](#deutsch)

## Reporting a vulnerability

Please **do not** report security issues in public GitHub issues.

Use GitHub's private reporting instead: on the repository page, open
**Security → Report a vulnerability**. Please include:

- what the problem is and what an attacker could do with it,
- the steps to reproduce it,
- the Riftgate version (shown in Settings → Info) and your Windows version.

You will get an answer as soon as possible. Once a fix is released, the issue is mentioned in the
[CHANGELOG](CHANGELOG.md).

## Supported versions

Only the latest release receives security fixes. Riftgate updates itself (Settings → Updates).

## How Riftgate protects passwords

- Saved passwords are encrypted with Windows DPAPI (bound to your Windows account and PC) plus an
  app-specific entropy. Only the encrypted blob is stored, never plain text – not in files, not in logs.
- Passwords are decrypted only right before connecting and then overwritten in memory.
- Export files with passwords are encrypted with AES-256-GCM; the key is derived from your master password
  with PBKDF2-SHA256 (600,000 iterations), random salt and nonce. There is no way to recover a forgotten
  master password.
- SSH server keys are checked and remembered; a changed key causes a clear warning.
- No telemetry. The only network access besides your connections is the update check against GitHub Releases.

---

## Deutsch

### Sicherheitslücke melden

Bitte Sicherheitsprobleme **nicht** in einem öffentlichen GitHub-Issue melden.

Stattdessen die private Meldung von GitHub verwenden: auf der Seite des Repositorys
**Security → Report a vulnerability**. Bitte angeben:

- worin das Problem besteht und was ein Angreifer damit tun könnte,
- wie man es nachstellen kann,
- die Riftgate-Version (Einstellungen → Info) und die Windows-Version.

Du bekommst so schnell wie möglich eine Antwort. Nach der Behebung wird das Problem im
[CHANGELOG](CHANGELOG.md) erwähnt.

### Unterstützte Versionen

Sicherheitskorrekturen gibt es nur für die neueste Version. Riftgate aktualisiert sich selbst
(Einstellungen → Updates).

### So schützt Riftgate Passwörter

- Gespeicherte Passwörter werden mit Windows DPAPI verschlüsselt (an Windows-Konto und PC gebunden), dazu
  app-spezifische Zusatzdaten. Gespeichert wird nur der verschlüsselte Wert, nie Klartext – weder in Dateien
  noch in Logs.
- Entschlüsselt wird erst direkt vor dem Verbinden; danach wird der Klartext im Speicher überschrieben.
- Export-Dateien mit Passwörtern sind mit AES-256-GCM verschlüsselt; der Schlüssel entsteht aus dem
  Master-Passwort per PBKDF2-SHA256 (600 000 Durchläufe), mit zufälligem Salt und Nonce. Ein vergessenes
  Master-Passwort lässt sich nicht wiederherstellen.
- SSH-Serverschlüssel werden geprüft und gespeichert; ein geänderter Schlüssel löst eine deutliche Warnung aus.
- Keine Telemetrie. Ausser den eigenen Verbindungen geht Riftgate nur für die Update-Prüfung ins Internet
  (GitHub Releases).
