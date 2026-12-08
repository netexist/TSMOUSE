#Requires -Version 5.1
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$assets = [System.IO.Path]::GetFullPath((Join-Path $root '..\assets'))
New-Item -ItemType Directory -Force -Path $assets | Out-Null
$icoPath = Join-Path $assets 'tsmouse.ico'
$previewPath = Join-Path $env:TEMP 'tsmouse-icon-preview.png'

function New-RoundedPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
  $p = New-Object System.Drawing.Drawing2D.GraphicsPath
  $d = $r * 2
  if ($d -le 0) { $p.AddRectangle((New-Object System.Drawing.RectangleF -ArgumentList $x, $y, $w, $h)); return $p }
  if ($d -gt $w) { $d = $w }
  if ($d -gt $h) { $d = $h }
  $p.AddArc($x, $y, $d, $d, 180, 90)
  $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
  $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
  $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
  $p.CloseFigure()
  return $p
}

function New-IconPng([int]$size) {
  $s = $size / 256.0
  $bmp = New-Object System.Drawing.Bitmap -ArgumentList $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $g.Clear([System.Drawing.Color]::Transparent)

  $bg = [System.Drawing.Color]::FromArgb(255, 23, 26, 32)
  $panel = [System.Drawing.Color]::FromArgb(255, 30, 34, 42)
  $border = [System.Drawing.Color]::FromArgb(255, 50, 56, 68)
  $brand = [System.Drawing.Color]::FromArgb(255, 34, 197, 94)
  $light = [System.Drawing.Color]::FromArgb(255, 230, 233, 238)

  $outer = New-RoundedPath (16 * $s) (16 * $s) (224 * $s) (224 * $s) (54 * $s)
  $bgBrush = New-Object System.Drawing.SolidBrush -ArgumentList $bg
  $borderPen = New-Object System.Drawing.Pen -ArgumentList $border, ([single]([Math]::Max(1, 3 * $s)))
  $g.FillPath($bgBrush, $outer)
  $g.DrawPath($borderPen, $outer)
  $outer.Dispose(); $bgBrush.Dispose(); $borderPen.Dispose()

  $body = New-RoundedPath (88 * $s) (54 * $s) (80 * $s) (146 * $s) (40 * $s)
  $panelBrush = New-Object System.Drawing.SolidBrush -ArgumentList $panel
  $lightPen = New-Object System.Drawing.Pen -ArgumentList $light, ([single]([Math]::Max(1, 8 * $s)))
  $g.FillPath($panelBrush, $body)
  $g.DrawPath($lightPen, $body)
  $body.Dispose(); $panelBrush.Dispose(); $lightPen.Dispose()

  $splitPen = New-Object System.Drawing.Pen -ArgumentList $light, ([single]([Math]::Max(1, 6 * $s)))
  $g.DrawLine($splitPen, 128 * $s, 58 * $s, 128 * $s, 108 * $s)
  $splitPen.Dispose()

  $wheel = New-RoundedPath (119 * $s) (74 * $s) (18 * $s) (34 * $s) (9 * $s)
  $brandBrush = New-Object System.Drawing.SolidBrush -ArgumentList $brand
  $g.FillPath($brandBrush, $wheel)
  $wheel.Dispose(); $brandBrush.Dispose()

  $rayPen = New-Object System.Drawing.Pen -ArgumentList $brand, ([single]([Math]::Max(1, 9 * $s)))
  $rayPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
  $rayPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
  $g.DrawLine($rayPen, 178 * $s, 46 * $s, 196 * $s, 28 * $s)
  $g.DrawLine($rayPen, 189 * $s, 67 * $s, 214 * $s, 60 * $s)
  $g.DrawLine($rayPen, 160 * $s, 32 * $s, 167 * $s, 14 * $s)
  $rayPen.Dispose()

  $ms = New-Object System.IO.MemoryStream
  $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
  $bytes = $ms.ToArray()
  $ms.Dispose()
  $g.Dispose()
  $bmp.Dispose()

  if ($size -eq 256) {
    [System.IO.File]::WriteAllBytes($previewPath, $bytes)
  }
  return ,$bytes
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$images = New-Object System.Collections.ArrayList
foreach ($size in $sizes) {
  [void]$images.Add((New-IconPng $size))
}

$stream = [System.IO.File]::Create($icoPath)
$writer = New-Object System.IO.BinaryWriter -ArgumentList $stream
$writer.Write([UInt16]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]$sizes.Count)

$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
  $size = $sizes[$i]
  $bytes = [byte[]]$images[$i]
  $dim = $size
  if ($size -eq 256) { $dim = 0 }
  $writer.Write([byte]$dim)
  $writer.Write([byte]$dim)
  $writer.Write([byte]0)
  $writer.Write([byte]0)
  $writer.Write([UInt16]1)
  $writer.Write([UInt16]32)
  $writer.Write([UInt32]$bytes.Length)
  $writer.Write([UInt32]$offset)
  $offset += $bytes.Length
}
foreach ($image in $images) {
  $writer.Write([byte[]]$image)
}
$writer.Flush()
$writer.Close()
$stream.Close()

Write-Host ("Icon   : {0}" -f $icoPath)
Write-Host ("Preview: {0}" -f $previewPath)
