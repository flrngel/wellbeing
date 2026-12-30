# Regenerate the Windows icon from the same geometry used in the navigation rail.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, WindowsBase
$folder = Join-Path $PSScriptRoot '..\src\Wellbeing\Assets'
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$images = @{}
$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
foreach ($size in $sizes) {
    $visual = [System.Windows.Media.DrawingVisual]::new()
    $dc = $visual.RenderOpen()
    $dc.PushTransform([System.Windows.Media.ScaleTransform]::new($size/64, $size/64))
    $base = [System.Windows.Media.LinearGradientBrush]::new(
        [Windows.Media.ColorConverter]::ConvertFromString('#11977E'),
        [Windows.Media.ColorConverter]::ConvertFromString('#00614F'), 65)
    $dc.DrawRoundedRectangle($base, $null, [Windows.Rect]::new(0,0,64,64), 16, 16)
    $dc.DrawEllipse([Windows.Media.Brushes]::White, $null, [Windows.Point]::new(31,17), 7.5, 7.5)
    $dc.DrawGeometry([Windows.Media.Brushes]::White, $null, [Windows.Media.Geometry]::Parse(
        'M9,25 C25,25 36,36 36,54 C20,52 10,43 9,25 Z'))
    $mint = [Windows.Media.BrushConverter]::new().ConvertFromString('#A1F5CB')
    $dc.DrawGeometry($mint, $null, [Windows.Media.Geometry]::Parse(
        'M55,17 C55,32 51,43 40,49 Q39,38 34.5,33 Q40,21 55,17 Z'))
    $dc.Pop()
    $dc.Close()
    $bmp = [Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $ms = [IO.MemoryStream]::new()
    $encoder.Save($ms)
    $images[$size] = $ms.ToArray()
    $ms.Dispose()
}
$writer = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $folder 'Wellbeing.ico')))
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Count)
    $pos = 6 + 16 * $sizes.Count
    foreach ($size in $sizes) {
        $writer.Write([byte]($size % 256))
        $writer.Write([byte]($size % 256))
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$images[$size].Length)
        $writer.Write([uint32]$pos)
        $pos += $images[$size].Length
    }
    foreach ($size in $sizes) { $writer.Write([byte[]]$images[$size]) }
} finally { $writer.Dispose() }
