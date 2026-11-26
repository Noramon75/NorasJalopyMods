# Jalopy mod patcher core: features, status detection, original DLL, build, install, and
# locating the game. Dot-sourced by JalopyMod.ps1 and the tests; no user interface.

. (Join-Path $PSScriptRoot 'CecilPatch.ps1')
. (Join-Path $PSScriptRoot 'NoWear.ps1')
. (Join-Path $PSScriptRoot 'PriceInfo.ps1')
. (Join-Path $PSScriptRoot 'ExtraButtons.ps1')
. (Join-Path $PSScriptRoot 'OpenDoors.ps1')

$script:ModOriginalHash = '806b95c905b517ceb7c82adc18e4e46f051c51afc55fa20b244350637a67ec9f' # game 1.0
$script:ModNoWearByteHash = '97b589e88922382f5524716c93ea2a4329f9bba02a714de7758e5a97812edbe2' # old byte patcher
# Build order; No Wear must stay first (it finds its sites by the original IL offsets).
$script:ModFeatures = @('NoWear', 'PriceInfo', 'ExtraButtons', 'OpenDoors')
$script:ModFeatureNames = @{ NoWear = 'No Wear'; PriceInfo = 'Price info'; ExtraButtons = 'Extra buttons'; OpenDoors = 'Open all doors' }
# Menu layers in display order.
$script:ModGroups = [ordered]@{
  'Quality of Life' = @('PriceInfo', 'ExtraButtons')
  'Cheats' = @('NoWear', 'OpenDoors')
}

# Expected SHA-256 of each build (built from the original with Mono.Cecil 0.11.6), keyed by
# the feature names in fixed order joined with '+'. A build whose hash differs is not installed.
$script:ModBuildHashes = @{
  'NoWear' = 'd3a65296ff54d46e568048bd0835a047014e68b1b5b76bf7ef3c0cbcef77473c'
  'PriceInfo' = 'd1188c21e128e6819818cf292a995130e26a6196fe7e434552a6f549262e2695'
  'ExtraButtons' = '89f69d426c8be9a187f01d1b010480aef6fd276ff15552482ea232b607ce042f'
  'NoWear+PriceInfo' = '50f4fc946a766cd23ae4ffbc1abcdfb33609c9bdba9103324cb7fec0936631a7'
  'NoWear+ExtraButtons' = '9f20c9b678f07a597dfdae0cd4cc0f91cbb7a1d1606288fdde3a4c51bc4fa134'
  'PriceInfo+ExtraButtons' = 'b23753ded060359419c329d5ceb919d72295a3600827b933013829d404c690a7'
  'NoWear+PriceInfo+ExtraButtons' = 'bb390ead2d35ac6c066d215cb05d8c8ddff90e21af81efb396bd313df62f6c83'
  'OpenDoors' = 'cc991a04a21b00fa09ff44c8f5a753cbbcb546fe62586fb93cf7684e8ff12ddf'
  'NoWear+OpenDoors' = '76a4aca78ffa60a2dd299c9ab7c238f0203cf2f1ea065a8b17b4f250e4ec0d0e'
  'PriceInfo+OpenDoors' = '80762a69823a0dfeae1f0510dc4b337649b1adac005cdc0179483d8d6fb89f50'
  'NoWear+PriceInfo+OpenDoors' = '5027900679e59a49805ff71eda2f13ed8cbf743ccf9f013fd69cd8a4e0cb210f'
  'ExtraButtons+OpenDoors' = 'e9e7a99f1a2550fde4df7dcefe2803a3a1270af3e946c9db2a883b2a0622792b'
  'NoWear+ExtraButtons+OpenDoors' = '9290f81907bab71e339570327f6f78809badab996fbaff67209cc88f8e15eee4'
  'PriceInfo+ExtraButtons+OpenDoors' = '5a67f3242e4af1221caf519130cf10abb8821df81029d590977c274d9dc71acb'
  'NoWear+PriceInfo+ExtraButtons+OpenDoors' = '977fded333ec0cd9bcf307491c266b78d0ad87432876b5b60dbb70603615d2d2'
}

# Builds of earlier versions of this patcher; recognized as known, never built.
$script:ModPreviousBuildHashes = @(
  '24153c7e487b34e52b1533a94114a51a83b784655c3b02c1695cad5052f69755' # ExtraButtons, keys only while driving
  'edf88e3a43361499a4f2e9ab89ae7fc54b5c3f3516f40a6f6f17c5ec57d115ec' # NoWear+ExtraButtons, keys only while driving
  '26322fd48e8fa1e4005ca9dd06a07605806ac8618d261d11d585c6986ca59be0' # PriceInfo+ExtraButtons, keys only while driving
  '66f4c4c2a3956a3342d57a41ac6463bb51e3a586f3fee7991851b1d8dc65119a' # NoWear+PriceInfo+ExtraButtons, keys only while driving
)

function Get-ModKey([string[]]$Features) { ($script:ModFeatures | Where-Object { $Features -contains $_ }) -join '+' }

# Builds the given features from $OriginalPath into $OutputPath without any hash check.
# No Wear goes first: it finds its sites by the original IL offsets.
function Invoke-ModTransform([string]$OriginalPath, [string]$OutputPath, [string[]]$Features, [string]$CecilPath) {
  Invoke-CecilRewrite $OriginalPath $OutputPath $CecilPath {
    param($module)
    if ($Features -contains 'NoWear') { Add-NoWear $module }
    if ($Features -contains 'PriceInfo') { Add-PriceInfo $module }
    if ($Features -contains 'ExtraButtons') { Add-ExtraButtons $module }
    if ($Features -contains 'OpenDoors') { Add-OpenDoors $module }
  }  # runs inside Invoke-CecilRewrite; $Features resolves through the caller's scope
}

# Reads which features the DLL contains, from its code: the No Wear sites, and the types that
# price info and extra buttons add. Known: the DLL is the original, an old No Wear byte patch,
# or a build of this patcher.
function Get-ModStatus([string]$Dll, [string]$CecilPath) {
  Import-Cecil $CecilPath
  $hash = Get-FileSha256 $Dll
  $resolver = New-Object Mono.Cecil.DefaultAssemblyResolver
  $resolver.AddSearchDirectory([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($Dll)))
  $rp = New-Object Mono.Cecil.ReaderParameters
  $rp.AssemblyResolver = $resolver
  $rp.InMemory = $true
  $asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($Dll, $rp)
  try {
    $module = $asm.MainModule
    $noWear = Get-NoWearState $module
    if ($noWear -eq 'mixed') { throw 'No Wear is only partly present; the DLL is in an unknown state.' }
    return @{
      NoWear = ($noWear -eq 'on')
      PriceInfo = (Test-PriceInfo $module)
      ExtraButtons = (Test-ExtraButtons $module)
      OpenDoors = (Test-OpenDoors $module)
      Known = ($hash -eq $script:ModOriginalHash -or $hash -eq $script:ModNoWearByteHash -or $script:ModBuildHashes.Values -contains $hash -or $script:ModPreviousBuildHashes -contains $hash)
    }
  } finally { $asm.Dispose() }
}

# Returns the path of the original DLL backup next to $Dll, creating it when needed from the
# DLL itself or from backups of the old patchers. The old No Wear byte patch is undone in memory.
function Get-ModOriginal([string]$Dll) {
  $target = $Dll + '.jalopymod-original'
  if (Test-Path -LiteralPath $target) {
    if ((Get-FileSha256 $target) -ne $script:ModOriginalHash) { throw "The backup $target has an unexpected hash." }
    return $target
  }
  foreach ($candidate in @($Dll, ($Dll + '.nowear-original'), ($Dll + '.pricerating-previous'), ($Dll + '.carkeys-previous'))) {
    if (-not (Test-Path -LiteralPath $candidate)) { continue }
    $h = Get-FileSha256 $candidate
    $tmp = $target + '.tmp'
    if ($h -eq $script:ModOriginalHash) {
      [IO.File]::Copy($candidate, $tmp, $true)
    } elseif ($h -eq $script:ModNoWearByteHash) {
      $bytes = [IO.File]::ReadAllBytes($candidate)
      Undo-NoWearBytePatch $bytes
      [IO.File]::WriteAllBytes($tmp, $bytes)
    } else { continue }
    if ((Get-FileSha256 $tmp) -ne $script:ModOriginalHash) { Remove-Item -LiteralPath $tmp; throw 'Restoring the original DLL failed.' }
    [IO.File]::Move($tmp, $target)
    return $target
  }
  throw 'The original Assembly-UnityScript.dll of Jalopy 1.0 was not found. Restore it and start again.'
}

# Rebuilds $Dll from the original with exactly the given features and installs it.
function Install-Mod([string]$Dll, [string[]]$Features, [string]$CecilPath) {
  $original = Get-ModOriginal $Dll
  $key = Get-ModKey $Features
  $tmp = $Dll + '.jalopymod-tmp-' + [Guid]::NewGuid().ToString('N')
  try {
    if ($key -eq '') {
      $expected = $script:ModOriginalHash
      [IO.File]::Copy($original, $tmp, $false)
    } else {
      $expected = $script:ModBuildHashes[$key]
      if (-not $expected) { throw "No known build for $key." }
      Invoke-ModTransform $original $tmp $Features $CecilPath
    }
  } catch { if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp }; throw }
  Install-CheckedFile $Dll $tmp $expected
}

# Settings: the remembered DLL path, in %APPDATA%\JalopyMod\settings.json.
function Get-ModSettingsPath { Join-Path $env:APPDATA 'JalopyMod\settings.json' }

function Read-ModDllSetting {
  $p = Get-ModSettingsPath
  if (-not (Test-Path -LiteralPath $p)) { return $null }
  try { return (Get-Content -LiteralPath $p -Raw | ConvertFrom-Json).dll } catch { return $null }
}

function Save-ModDllSetting([string]$Dll) {
  $p = Get-ModSettingsPath
  New-Item -ItemType Directory -Force (Split-Path $p) | Out-Null
  @{ dll = $Dll } | ConvertTo-Json | Set-Content -LiteralPath $p -Encoding UTF8
}

# Looks for Jalopy in all Steam libraries; returns the DLL path or $null.
function Find-JalopyDll {
  $roots = New-Object System.Collections.Generic.List[string]
  try { $roots.Add((Get-ItemProperty 'HKCU:\Software\Valve\Steam' -Name SteamPath -ErrorAction Stop).SteamPath) } catch { }
  if (${env:ProgramFiles(x86)}) { $roots.Add((Join-Path ${env:ProgramFiles(x86)} 'Steam')) }
  $libraries = New-Object System.Collections.Generic.List[string]
  foreach ($root in $roots) {
    $libraries.Add($root)
    $vdf = Join-Path $root 'steamapps\libraryfolders.vdf'
    if (Test-Path -LiteralPath $vdf) {
      foreach ($m in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"')) {
        $libraries.Add($m.Groups[1].Value.Replace('\\', '\'))
      }
    }
  }
  foreach ($lib in $libraries) {
    $dll = Join-Path $lib 'steamapps\common\Jalopy\Jalopy_Data\Managed\Assembly-UnityScript.dll'
    if (Test-Path -LiteralPath $dll) { return $dll }
  }
  return $null
}
