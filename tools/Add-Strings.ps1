<#
    Fügt Texte aus einer JSON-Datei in die Sprachdateien ein (Strings.resx = Englisch, Strings.de.resx = Deutsch).
    Hilfsskript für Entwickler; die App selbst braucht es nicht.

    JSON-Format:  [ { "key": "Main_Search", "en": "Search", "de": "Suchen", "comment": "optional" }, ... ]

    Aufruf:  pwsh tools/Add-Strings.ps1 neue-texte.json
    Vorhandene Schlüssel werden nicht überschrieben, sondern gemeldet (Abbruch ohne Änderung).
#>
param(
    [Parameter(Mandatory, ValueFromRemainingArguments)] [string[]] $JsonFiles
)

$ErrorActionPreference = 'Stop'
$resourceDir = Join-Path $PSScriptRoot '..\src\Riftgate\Resources'
$targets = @{
    en = Join-Path $resourceDir 'Strings.resx'
    de = Join-Path $resourceDir 'Strings.de.resx'
}

$entries = foreach ($file in $JsonFiles) { Get-Content $file -Raw -Encoding utf8 | ConvertFrom-Json }

# Prüfen: Pflichtfelder, keine doppelten Schlüssel (weder untereinander noch mit vorhandenen)
$existing = ([xml](Get-Content $targets.en -Raw -Encoding utf8)).root.data.name
$seen = @{}
foreach ($e in $entries) {
    if (-not $e.key -or $null -eq $e.en -or $null -eq $e.de) { throw "Unvollständiger Eintrag: $($e | ConvertTo-Json -Compress)" }
    if ($e.key -notmatch '^[A-Za-z][A-Za-z0-9_]*$') { throw "Ungültiger Schlüssel: $($e.key)" }
    if ($seen.ContainsKey($e.key) -or $existing -contains $e.key) { throw "Schlüssel doppelt: $($e.key)" }
    $seen[$e.key] = $true
}

foreach ($lang in 'en', 'de') {
    $doc = New-Object System.Xml.XmlDocument
    $doc.PreserveWhitespace = $false
    $doc.Load($targets[$lang])
    foreach ($e in $entries) {
        $data = $doc.CreateElement('data')
        $data.SetAttribute('name', $e.key)
        $data.SetAttribute('xml:space', 'preserve')
        $value = $doc.CreateElement('value')
        $value.InnerText = $e.$lang
        [void]$data.AppendChild($value)
        if ($lang -eq 'en' -and $e.comment) {
            $comment = $doc.CreateElement('comment')
            $comment.InnerText = $e.comment
            [void]$data.AppendChild($comment)
        }
        [void]$doc.root.AppendChild($data)
    }
    $settings = New-Object System.Xml.XmlWriterSettings
    $settings.Indent = $true
    $settings.Encoding = New-Object System.Text.UTF8Encoding($true)
    $writer = [System.Xml.XmlWriter]::Create($targets[$lang], $settings)
    $doc.Save($writer)
    $writer.Dispose()
}

"$($entries.Count) Texte eingefügt."
