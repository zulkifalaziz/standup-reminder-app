# Generates the app icons (assets/app.ico, assets/app-paused.ico, assets/icon-256.png).
# Run once with Windows PowerShell:  powershell -ExecutionPolicy Bypass -File tools\make-icons.ps1
param([string]$OutDir = (Join-Path $PSScriptRoot '..\assets'))

Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$OutDir = (Resolve-Path $OutDir).Path

function New-IconPng([int]$size, [System.Drawing.Color]$bg) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [single]([Math]::Max(0.5, $size * 0.03))
    $w = [single]($size - 2 * $pad)
    $r = [single]([Math]::Max(2.0, $size * 0.22))
    $d = 2 * $r
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($pad, $pad, $d, $d, 180, 90)
    $path.AddArc($pad + $w - $d, $pad, $d, $d, 270, 90)
    $path.AddArc($pad + $w - $d, $pad + $w - $d, $d, $d, 0, 90)
    $path.AddArc($pad, $pad + $w - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $brush = New-Object System.Drawing.SolidBrush $bg
    $g.FillPath($brush, $path)

    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), ([single]([Math]::Max(1.6, $size * 0.11)))
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $c = [single]($size / 2)
    $g.DrawLine($pen, $c, [single]($size * 0.76), $c, [single]($size * 0.27))
    $pts = [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF ([single]($size * 0.29)), ([single]($size * 0.48))),
        (New-Object System.Drawing.PointF $c, ([single]($size * 0.27))),
        (New-Object System.Drawing.PointF ([single]($size * 0.71)), ([single]($size * 0.48)))
    )
    $g.DrawLines($pen, $pts)

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return ,$ms.ToArray()
}

function Write-Ico([string]$file, [System.Drawing.Color]$bg) {
    $sizes = 16, 20, 24, 32, 40, 48, 64, 256
    $images = @(foreach ($s in $sizes) { ,(New-IconPng $s $bg) })
    $fs = [System.IO.File]::Create($file)
    $bw = New-Object System.IO.BinaryWriter $fs
    $bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $s = $sizes[$i]; $len = $images[$i].Length
        $dim = if ($s -ge 256) { 0 } else { $s }
        $bw.Write([byte]$dim); $bw.Write([byte]$dim); $bw.Write([byte]0); $bw.Write([byte]0)
        $bw.Write([UInt16]1); $bw.Write([UInt16]32)
        $bw.Write([UInt32]$len); $bw.Write([UInt32]$offset)
        $offset += $len
    }
    foreach ($img in $images) { $bw.Write($img) }
    $bw.Close()
}

$teal = [System.Drawing.Color]::FromArgb(255, 0x0F, 0x76, 0x6E)
$grey = [System.Drawing.Color]::FromArgb(255, 0x6B, 0x72, 0x80)
Write-Ico (Join-Path $OutDir 'app.ico') $teal
Write-Ico (Join-Path $OutDir 'app-paused.ico') $grey
[System.IO.File]::WriteAllBytes((Join-Path $OutDir 'icon-256.png'), (New-IconPng 256 $teal))
Write-Host "Icons written to $OutDir"
