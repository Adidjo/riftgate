<#
.SYNOPSIS
    Baut Riftgate für die Verteilung: self-contained für x64 und ARM64, gepackt mit Velopack
    (Setup.exe und Update-Pakete). Mit -Upload werden die Pakete als GitHub Release hochgeladen.

.DESCRIPTION
    Wird vom Workflow .github/workflows/release.yml bei einem Git-Tag (z. B. v1.2.0) aufgerufen,
    lässt sich aber auch lokal ausführen, um ein Setup zum Ausprobieren zu bauen:

        pwsh tools/Build-Release.ps1 -Version 0.1.0 -Runtimes win-x64

    Ergebnis: artifacts/releases/<runtime>/Riftgate-<runtime>-Setup.exe

    Jede Architektur hat einen eigenen Velopack-Kanal (win-x64, win-arm64). Eine installierte App
    sucht Updates automatisch im Kanal, mit dem sie gepackt wurde.

    Code-Signierung (optional): Sind die Umgebungsvariablen SIGN_CERT_BASE64 (PFX-Datei als Base64)
    und SIGN_CERT_PASSWORD gesetzt (in GitHub als Secrets), werden die Dateien mit signtool signiert.
    Ohne Zertifikat funktioniert alles genauso, Windows SmartScreen warnt dann aber beim ersten Start.

.PARAMETER Version
    Versionsnummer (SemVer, ohne "v"), z. B. 1.2.0 oder 1.3.0-beta.1.

.PARAMETER Runtimes
    Zielplattformen. Standard: win-x64 und win-arm64.

.PARAMETER Upload
    Pakete als GitHub Release hochladen. Braucht ein Token in der Umgebungsvariable GH_TOKEN.

.PARAMETER RepoUrl
    GitHub-Repository für die Releases.
#>
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')]
    [string] $Version,

    [string[]] $Runtimes = @('win-x64', 'win-arm64'),

    [switch] $Upload,

    [string] $RepoUrl = 'https://github.com/Adidjo/riftgate'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

# Bricht ab, wenn ein externes Programm (dotnet, vpk) einen Fehler meldet
function Invoke-Checked([string] $What, [scriptblock] $Command) {
    Write-Host "==> $What" -ForegroundColor Cyan
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$What ist fehlgeschlagen (Exitcode $LASTEXITCODE)." }
}

$isPrerelease = $Version.Contains('-')
if ($Upload -and -not $env:GH_TOKEN) { throw 'Für -Upload muss die Umgebungsvariable GH_TOKEN gesetzt sein.' }

Invoke-Checked 'Werkzeuge wiederherstellen (vpk)' { dotnet tool restore }

# Optional: Zertifikat für die Code-Signierung aus den Secrets
$signArgs = @()
$certFile = $null
if ($env:SIGN_CERT_BASE64 -and $env:SIGN_CERT_PASSWORD) {
    $certFile = Join-Path ([IO.Path]::GetTempPath()) "riftgate-sign-$([guid]::NewGuid()).pfx"
    [IO.File]::WriteAllBytes($certFile, [Convert]::FromBase64String($env:SIGN_CERT_BASE64))
    $signArgs = @('--signParams', "/f `"$certFile`" /p `"$($env:SIGN_CERT_PASSWORD)`" /fd sha256 /tr http://timestamp.digicert.com /td sha256")
    Write-Host 'Code-Signierung: eingeschaltet'
}
else {
    Write-Host 'Code-Signierung: kein Zertifikat hinterlegt, Dateien bleiben unsigniert'
}

try {
    foreach ($runtime in $Runtimes) {
        $publishDir = Join-Path $root "artifacts/publish/$runtime"
        $releaseDir = Join-Path $root "artifacts/releases/$runtime"
        Remove-Item $publishDir -Recurse -Force -ErrorAction SilentlyContinue

        Invoke-Checked "Veröffentlichen $runtime" {
            dotnet publish src/Riftgate/Riftgate.csproj -c Release -r $runtime --self-contained true `
                -p:Version=$Version -o $publishDir
        }

        if ($Upload) {
            # Letztes Release holen, damit vpk kleine Delta-Updates erzeugen kann. Beim allerersten Release
            # gibt es noch keines – dann einfach ohne Delta weiter.
            Write-Host "==> Letztes Release holen ($runtime)" -ForegroundColor Cyan
            dotnet vpk download github --repoUrl $RepoUrl --channel $runtime --token $env:GH_TOKEN -o $releaseDir
            if ($LASTEXITCODE -ne 0) { Write-Host 'Kein früheres Release gefunden, weiter ohne Delta.' }
        }

        Invoke-Checked "Packen $runtime" {
            dotnet vpk pack --packId Riftgate --packVersion $Version --packDir $publishDir --mainExe Riftgate.exe `
                --packTitle Riftgate --packAuthors Riftgate --icon src/Riftgate/Assets/riftgate.ico `
                --channel $runtime --runtime $runtime --outputDir $releaseDir --noPortable @signArgs
        }

        if ($Upload) {
            $uploadArgs = @('--publish', '--merge', '--releaseName', "Riftgate $Version", '--tag', "v$Version")
            if ($isPrerelease) { $uploadArgs += '--pre' }
            Invoke-Checked "Hochladen $runtime" {
                dotnet vpk upload github -o $releaseDir --channel $runtime --repoUrl $RepoUrl --token $env:GH_TOKEN @uploadArgs
            }
        }
    }
}
finally {
    # Zertifikat nie liegen lassen
    if ($certFile) { Remove-Item $certFile -Force -ErrorAction SilentlyContinue }
}

Write-Host "Fertig: Riftgate $Version" -ForegroundColor Green
Get-ChildItem (Join-Path $root 'artifacts/releases') -Recurse -Filter '*Setup.exe' | ForEach-Object { Write-Host "  $($_.FullName)" }
