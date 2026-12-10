<#
    Erzeugt das App-Icon src/Riftgate/Assets/riftgate.ico aus dem XAML-Logo.

    Quelle ist der Stil "RiftgateLogo" in src/Riftgate/Themes/Riftgate.xaml, damit es nur EINE
    Logo-Definition gibt. Das Skript liest das <Canvas> daraus, zeichnet es mit WPF in allen
    üblichen Icon-Grössen (16–256 px) und packt die Bilder als PNG in eine .ico-Datei.
    Braucht nur Windows und PowerShell 7 (pwsh), keine Zusatzprogramme oder Pakete.

    Aufruf (nach einer Änderung am Logo):  pwsh -STA tools/Build-Icon.ps1   (WPF braucht -STA)
#>
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase

$root = Join-Path $PSScriptRoot '..\src\Riftgate'
$themePath = Join-Path $root 'Themes\Riftgate.xaml'
$iconPath = Join-Path $root 'Assets\riftgate.ico'
$sizes = 16, 20, 24, 32, 40, 48, 64, 96, 128, 256

# Das <Canvas> des Logos aus dem Theme holen
$xml = New-Object System.Xml.XmlDocument
$xml.Load((Resolve-Path $themePath))
$ns = New-Object System.Xml.XmlNamespaceManager($xml.NameTable)
$ns.AddNamespace('p', 'http://schemas.microsoft.com/winfx/2006/xaml/presentation')
$ns.AddNamespace('x', 'http://schemas.microsoft.com/winfx/2006/xaml')
$canvasNode = $xml.SelectSingleNode("//p:Style[@x:Key='RiftgateLogo']//p:Canvas", $ns)
if (-not $canvasNode) { throw 'Logo (<Canvas> im Stil RiftgateLogo) nicht gefunden.' }
$canvasXaml = $canvasNode.OuterXml

# Ein Bild pro Grösse rendern (als PNG)
$images = foreach ($size in $sizes) {
    $canvas = [System.Windows.Markup.XamlReader]::Parse($canvasXaml)
    $viewbox = New-Object System.Windows.Controls.Viewbox
    $viewbox.Child = $canvas
    $viewbox.Width = $size
    $viewbox.Height = $size
    $viewbox.Measure((New-Object System.Windows.Size($size, $size)))
    $viewbox.Arrange((New-Object System.Windows.Rect(0, 0, $size, $size)))
    $viewbox.UpdateLayout()

    $bitmap = New-Object System.Windows.Media.Imaging.RenderTargetBitmap($size, $size, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($viewbox)

    $encoder = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = New-Object System.IO.MemoryStream
    $encoder.Save($stream)
    [pscustomobject]@{ Size = $size; Bytes = $stream.ToArray() }
}

# .ico-Datei schreiben: Kopf, ein Verzeichniseintrag pro Bild, dann die PNG-Daten
$out = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter($out)
$writer.Write([uint16]0)              # reserviert
$writer.Write([uint16]1)              # Typ 1 = Icon
$writer.Write([uint16]$images.Count)  # Anzahl Bilder
$offset = 6 + 16 * $images.Count
foreach ($img in $images) {
    $dim = if ($img.Size -ge 256) { 0 } else { $img.Size }  # 0 bedeutet 256
    $writer.Write([byte]$dim)        # Breite
    $writer.Write([byte]$dim)        # Höhe
    $writer.Write([byte]0)           # keine Farbpalette
    $writer.Write([byte]0)           # reserviert
    $writer.Write([uint16]1)         # Farbebenen
    $writer.Write([uint16]32)        # Bit pro Pixel
    $writer.Write([uint32]$img.Bytes.Length)
    $writer.Write([uint32]$offset)
    $offset += $img.Bytes.Length
}
foreach ($img in $images) { $writer.Write($img.Bytes) }
$writer.Flush()

New-Item -ItemType Directory -Force (Split-Path $iconPath) | Out-Null
[System.IO.File]::WriteAllBytes($iconPath, $out.ToArray())
"Icon erstellt: $((Resolve-Path $iconPath).Path) ($($sizes -join ', ') px)"
