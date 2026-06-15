param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '..\src\WindowDrift\Assets'),
    [string]$DocsDirectory = (Join-Path $PSScriptRoot '..\docs')
)

Add-Type -AssemblyName System.Drawing

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$pngFiles = @()
$iconFrames = @()

New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
New-Item -ItemType Directory -Force -Path $DocsDirectory | Out-Null

function New-RoundedPath {
    param(
        [System.Drawing.RectangleF]$Rectangle,
        [float]$Radius
    )

    $diameter = $Radius * 2
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddArc($Rectangle.Left, $Rectangle.Top, $diameter, $diameter, 180, 90)
    $path.AddArc($Rectangle.Right - $diameter, $Rectangle.Top, $diameter, $diameter, 270, 90)
    $path.AddArc($Rectangle.Right - $diameter, $Rectangle.Bottom - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($Rectangle.Left, $Rectangle.Bottom - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-WindowDriftBitmap {
    param([int]$Size)

    $bitmap = [System.Drawing.Bitmap]::new($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.Clear([System.Drawing.Color]::Transparent)

    $scale = $Size / 256.0
    $tile = [System.Drawing.RectangleF]::new(10 * $scale, 10 * $scale, 236 * $scale, 236 * $scale)
    $tilePath = New-RoundedPath $tile (54 * $scale)
    $tileBrush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#111214'))
    $tilePen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#4c4e55'), [Math]::Max(1.0, 10 * $scale))
    $graphics.FillPath($tileBrush, $tilePath)
    $graphics.DrawPath($tilePen, $tilePath)

    $rear = [System.Drawing.RectangleF]::new(52 * $scale, 50 * $scale, 130 * $scale, 96 * $scale)
    $rearPath = New-RoundedPath $rear (16 * $scale)
    $rearBrush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#292b30'))
    $rearPen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#898b92'), [Math]::Max(1.0, 10 * $scale))
    $graphics.FillPath($rearBrush, $rearPath)
    $graphics.DrawPath($rearPen, $rearPath)

    $front = [System.Drawing.RectangleF]::new(86 * $scale, 96 * $scale, 128 * $scale, 108 * $scale)
    $frontPath = New-RoundedPath $front (18 * $scale)
    $frontBrush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#17181b'))
    $frontPen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#f0f0ed'), [Math]::Max(1.0, 11 * $scale))
    $graphics.FillPath($frontBrush, $frontPath)
    $graphics.DrawPath($frontPen, $frontPath)

    $accentPen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#c9ff5c'), [Math]::Max(1.0, 10 * $scale))
    $accentPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $accentPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $graphics.DrawLine($accentPen, 103 * $scale, 126 * $scale, 197 * $scale, 126 * $scale)

    if ($Size -ge 32) {
        $detailPen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#696b72'), [Math]::Max(1.0, 8 * $scale))
        $detailPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $detailPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $graphics.DrawLine($detailPen, 111 * $scale, 158 * $scale, 181 * $scale, 158 * $scale)
        $graphics.DrawLine($detailPen, 111 * $scale, 178 * $scale, 159 * $scale, 178 * $scale)
        $detailPen.Dispose()
    }

    $accentPen.Dispose()
    $frontPen.Dispose()
    $frontBrush.Dispose()
    $frontPath.Dispose()
    $rearPen.Dispose()
    $rearBrush.Dispose()
    $rearPath.Dispose()
    $tilePen.Dispose()
    $tileBrush.Dispose()
    $tilePath.Dispose()
    $graphics.Dispose()
    return $bitmap
}

function ConvertTo-IconFrame {
    param([System.Drawing.Bitmap]$Bitmap)

    $size = $Bitmap.Width
    $pixelBytes = $size * $size * 4
    $maskRowBytes = [int]([Math]::Ceiling($size / 32.0) * 4)
    $mask = [byte[]]::new($maskRowBytes * $size)
    $memory = [System.IO.MemoryStream]::new()
    $frameWriter = [System.IO.BinaryWriter]::new($memory)

    $frameWriter.Write([uint32]40)
    $frameWriter.Write([int32]$size)
    $frameWriter.Write([int32]($size * 2))
    $frameWriter.Write([uint16]1)
    $frameWriter.Write([uint16]32)
    $frameWriter.Write([uint32]0)
    $frameWriter.Write([uint32]$pixelBytes)
    $frameWriter.Write([int32]0)
    $frameWriter.Write([int32]0)
    $frameWriter.Write([uint32]0)
    $frameWriter.Write([uint32]0)

    for ($row = 0; $row -lt $size; $row++) {
        $sourceY = $size - 1 - $row
        for ($x = 0; $x -lt $size; $x++) {
            $color = $Bitmap.GetPixel($x, $sourceY)
            $frameWriter.Write([byte]$color.B)
            $frameWriter.Write([byte]$color.G)
            $frameWriter.Write([byte]$color.R)
            $frameWriter.Write([byte]$color.A)

            if ($color.A -lt 128) {
                $maskIndex = ($row * $maskRowBytes) + [Math]::Floor($x / 8)
                $mask[$maskIndex] = $mask[$maskIndex] -bor (1 -shl (7 - ($x % 8)))
            }
        }
    }

    $frameWriter.Write($mask)
    $frameWriter.Flush()
    $bytes = $memory.ToArray()
    $frameWriter.Dispose()
    $memory.Dispose()
    return ,$bytes
}

foreach ($size in $sizes) {
    $pngPath = Join-Path $OutputDirectory "window-drift-$size.png"
    $bitmap = New-WindowDriftBitmap $size
    $bitmap.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $frame = ConvertTo-IconFrame $bitmap
    $iconFrames += ,$frame
    $bitmap.Dispose()
    $pngFiles += $pngPath
}

Copy-Item -LiteralPath (Join-Path $OutputDirectory 'window-drift-256.png') `
    -Destination (Join-Path $DocsDirectory 'icon.png') -Force

$iconPath = Join-Path $OutputDirectory 'window-drift.ico'
$stream = [System.IO.File]::Open($iconPath, [System.IO.FileMode]::Create)
$writer = [System.IO.BinaryWriter]::new($stream)
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$iconFrames.Count)

$offset = 6 + (16 * $iconFrames.Count)
for ($index = 0; $index -lt $iconFrames.Count; $index++) {
    $size = $sizes[$index]
    $dimension = if ($size -eq 256) { 0 } else { $size }
    $writer.Write([byte]$dimension)
    $writer.Write([byte]$dimension)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]32)
    $writer.Write([uint32]$iconFrames[$index].Length)
    $writer.Write([uint32]$offset)
    $offset += $iconFrames[$index].Length
}

foreach ($frame in $iconFrames) {
    $writer.Write($frame)
}

$writer.Dispose()
$stream.Dispose()

Write-Output "Created $iconPath"
