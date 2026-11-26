# Builds the user package dist\JalopyMod-<version>.zip from src\main (see Package.ps1).
# Needs src\main\lib\JalopyMod.Hooks.dll (Build-Hooks.ps1) and src\main\lib\Mono.Cecil.dll.
# Text files get Windows line endings; the version comes from src\main\VERSION.
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
. (Join-Path $PSScriptRoot 'Package.ps1')
$version = (Get-Content -LiteralPath (Join-Path $root 'src\main\VERSION') -Raw).Trim()
$dist = Join-Path $root 'dist'
$name = "JalopyMod-$version"
$work = Join-Path ([IO.Path]::GetTempPath()) ($name + '-' + [Guid]::NewGuid().ToString('N'))
try {
  foreach ($e in (Get-PackageFiles $root)) {
    if (-not (Test-Path -LiteralPath $e.Source)) { throw "Missing package file: $($e.Source)" }
    $target = Join-Path (Join-Path $work $name) $e.Target
    New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
    if ($e.Target -match '\.(bat|txt|ps1)$') {
      # Normalize to CRLF and keep a UTF-8 BOM where the source has one.
      $bytes = [IO.File]::ReadAllBytes($e.Source)
      $bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
      $text = [Text.Encoding]::UTF8.GetString($bytes, $(if ($bom) { 3 } else { 0 }), $bytes.Length - $(if ($bom) { 3 } else { 0 }))
      $text = ($text -replace "`r`n", "`n") -replace "`n", "`r`n"
      [IO.File]::WriteAllText($target, $text, (New-Object Text.UTF8Encoding($bom)))
    } else {
      Copy-Item -LiteralPath $e.Source -Destination $target
    }
  }
  New-Item -ItemType Directory -Force $dist | Out-Null
  $zip = Join-Path $dist "$name.zip"
  if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip }
  # Compress-Archive of Windows PowerShell 5.1 writes "\" into entry names; ZIP needs "/".
  Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
  $archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
  try {
    $base = (Join-Path $work $name)
    foreach ($f in Get-ChildItem $base -Recurse -File | Sort-Object FullName) {
      $entry = $name + '/' + $f.FullName.Substring($base.Length + 1).Replace('\', '/')
      [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $f.FullName, $entry)
    }
  } finally { $archive.Dispose() }
  Write-Host "Built $zip"
} finally { if (Test-Path $work) { Remove-Item -Recurse -Force $work } }
