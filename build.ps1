#Requires -Version 5.1
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
  $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
  throw 'csc.exe not found. .NET Framework 4.x is required.'
}

$srcDir = Join-Path $root 'src'
$outDir = Join-Path $root 'dist'
$icon = Join-Path $root 'assets\tsmouse.ico'
$manifest = Join-Path $root 'assets\app.manifest'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

if (-not (Test-Path $icon)) {
  throw "Icon not found: $icon (run tools\make-icon.ps1 first)"
}

$sources = Get-ChildItem -Path $srcDir -Recurse -Filter *.cs |
  Sort-Object FullName |
  ForEach-Object { $_.FullName }

$outExe = Join-Path $outDir 'TSMOUSE.exe'
$cscArgs = @(
  '/nologo',
  '/target:winexe',
  '/platform:anycpu',
  '/optimize+',
  '/debug-',
  '/codepage:65001',
  "/out:$outExe",
  "/win32icon:$icon",
  "/win32manifest:$manifest",
  '/reference:System.dll',
  '/reference:System.Drawing.dll',
  '/reference:System.Windows.Forms.dll'
)
$cscArgs += $sources

& $csc $cscArgs
if ($LASTEXITCODE -ne 0) {
  throw "Compile failed. csc exit code: $LASTEXITCODE"
}

$file = Get-Item $outExe
$hash = (Get-FileHash $outExe -Algorithm SHA256).Hash
Write-Host ''
Write-Host ("Built : {0}" -f $file.FullName)
Write-Host ("Size  : {0:N1} KB" -f ($file.Length / 1KB))
Write-Host ("SHA256: {0}" -f $hash)
