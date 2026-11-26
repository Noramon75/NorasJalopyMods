# Jalopy mod patcher core: features, status detection, original DLL, build, install, and
# locating the game. Dot-sourced by JalopyMod.ps1 and the tests; no user interface.

. (Join-Path $PSScriptRoot 'CecilPatch.ps1')
. (Join-Path $PSScriptRoot 'NoWear.ps1')
. (Join-Path $PSScriptRoot 'PriceInfo.ps1')
. (Join-Path $PSScriptRoot 'ExtraButtons.ps1')
. (Join-Path $PSScriptRoot 'OpenDoors.ps1')
. (Join-Path $PSScriptRoot 'DoorIcons.ps1')
. (Join-Path $PSScriptRoot 'NoBorderSearch.ps1')

# C# mods (src/hooks), built by src/build/Build-Hooks.ps1.
$script:ModHooksPath = Join-Path $PSScriptRoot 'JalopyMod.Hooks.dll'

$script:ModOriginalHash = '806b95c905b517ceb7c82adc18e4e46f051c51afc55fa20b244350637a67ec9f' # game 1.0
$script:ModNoWearByteHash = '97b589e88922382f5524716c93ea2a4329f9bba02a714de7758e5a97812edbe2' # old byte patcher
# Build order; No Wear must stay first (it finds its sites by the original IL offsets).
$script:ModFeatures = @('NoWear', 'PriceInfo', 'ExtraButtons', 'OpenDoors', 'DoorIcons', 'NoBorderSearch')
$script:ModFeatureNames = @{ NoWear = 'No Wear'; PriceInfo = 'Price info'; ExtraButtons = 'Extra buttons'; OpenDoors = 'Open all doors'; DoorIcons = 'Door icons'; NoBorderSearch = 'No border search' }
# Menu layers in display order.
$script:ModGroups = [ordered]@{
  'Quality of Life' = @('PriceInfo', 'ExtraButtons', 'DoorIcons')
  'Cheats' = @('NoWear', 'OpenDoors', 'NoBorderSearch')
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
  'DoorIcons' = 'a5a631464a81901e2fc658df8676182c1a6868f19ae768e6712ef8fd6570e4d8'
  'NoWear+DoorIcons' = 'a22e0a92a6166dbf8fd52f750bf6ee255d8032dd057e8873eb024990b6d97cc0'
  'PriceInfo+DoorIcons' = 'a0cfd78d5ae68c7784ddfd449061dddc413b1364ac0f31dd2f207ee932b081a2'
  'NoWear+PriceInfo+DoorIcons' = '4536ea2b356e4e22baa08fd9dfc746d039591b5385ea2e0383faec440b215064'
  'ExtraButtons+DoorIcons' = '5061f5b9e13f8df549d0cb644a75bde0a66f47a9689e9cf87fd1bef0cd79a7bd'
  'NoWear+ExtraButtons+DoorIcons' = 'ab1d33a4c7f7b63b3423d8ccb6dc0109d14f25db6a9a240be278f659620825e2'
  'PriceInfo+ExtraButtons+DoorIcons' = '36920142460ea68badfb24c7546e735c44439996a49e6e6f5be6acf157280dcc'
  'NoWear+PriceInfo+ExtraButtons+DoorIcons' = '9db6a9f286828a05b130d7115ab1df088daebb58178e79a6f3908789588c64e9'
  'OpenDoors+DoorIcons' = 'd623a11f2a5c3d4e374d7fb5ce2d9fefc53178603e9bb92528c5f807bce8fc61'
  'NoWear+OpenDoors+DoorIcons' = 'fcf84fa495d3249206b9e26673c17410a4b8edf5fa18f3539717f9bc3befda77'
  'PriceInfo+OpenDoors+DoorIcons' = '5b42241b9a328653ca258e9c6df49949b76d5cff306f0b22a8b606dbdb215506'
  'NoWear+PriceInfo+OpenDoors+DoorIcons' = 'a0edb4ad1b2b63e286178fccccc307c9e6ca2c2e25944db053e9adf0b75e0e46'
  'ExtraButtons+OpenDoors+DoorIcons' = 'd4674da2f4999852dee2d9d4eb6e4e594c6fd44c25049ddb0b80408ef7f66117'
  'NoWear+ExtraButtons+OpenDoors+DoorIcons' = 'b1abc185aaa4413f51296d1f0b0aab1933d9a0a95823e91b421f51baea6d6284'
  'PriceInfo+ExtraButtons+OpenDoors+DoorIcons' = '138023c96b7523733597139884295f5fc39d5647485337a30cdd887df34c102d'
  'NoWear+PriceInfo+ExtraButtons+OpenDoors+DoorIcons' = 'b69e7f20c39f73689107bc989f522e69166e736f5fee42f5c28c2cb4a21175cb'
  'NoBorderSearch' = 'd1326e6f275385dd53cf144e8a569756e185d43fb8e4f6472ea02b50c9395c90'
  'NoWear+NoBorderSearch' = 'ce91c38eaaff9dd9e99137dd69546aa1c7a689e75a241e46e7e9cc0e7a4f6936'
  'PriceInfo+NoBorderSearch' = '27b98b74fc5c7a41bbed2a31f245e610337e8899498b64899f083e03e453fd58'
  'NoWear+PriceInfo+NoBorderSearch' = '82cdbf8448b3e094f23efb89317f64c59644944fa36aeb9fd35812420d0c40bc'
  'ExtraButtons+NoBorderSearch' = 'b7326dcd20494dbd08e2469129b9c750c6f0aee7f424365edb74a985612752d6'
  'NoWear+ExtraButtons+NoBorderSearch' = '7442b1d858e7122f3b0b26ac0a2c25734b5e66436535c87b691e41d01b74ce13'
  'PriceInfo+ExtraButtons+NoBorderSearch' = '7d93f3e1534f8f7f49abf29c7ce5e1442284c8668ee1f38636d7a5b70c4e2976'
  'NoWear+PriceInfo+ExtraButtons+NoBorderSearch' = '3b061316cc212227f499448cc5568a5f88b0da5f431a00b1aa6ae16945d5e492'
  'OpenDoors+NoBorderSearch' = '4f72b86dc8c59edbd0ac09de7da92cbf6821441185ad78dab2cf19879621efec'
  'NoWear+OpenDoors+NoBorderSearch' = '8489f51224bb00caf0373c787ecf8ca505a21abdfc123729fa42e85749ae840d'
  'PriceInfo+OpenDoors+NoBorderSearch' = '86a3045da8d47efe68c6db5b8690f63029be924549b9f363ed426eab4631e926'
  'NoWear+PriceInfo+OpenDoors+NoBorderSearch' = '6a7e58b41d8865929f7ead68319415bb33244ddbb2b2b4508a4180ebfaf7a1cb'
  'ExtraButtons+OpenDoors+NoBorderSearch' = 'e793dd6435dc1c5cb585cf09bbf78a2b7937e76fd7f0158c8799736383ea2a13'
  'NoWear+ExtraButtons+OpenDoors+NoBorderSearch' = '97b350082be61aefb26d2b82c8419619b72e65d1af170d086313b1d567ed7443'
  'PriceInfo+ExtraButtons+OpenDoors+NoBorderSearch' = '380375bb54fddd07d841dd1c28b6e82c6a762b9b793c08a5b80819295f068797'
  'NoWear+PriceInfo+ExtraButtons+OpenDoors+NoBorderSearch' = 'bf44ffee8e00d06355a6df0feb84f345e82bc5dcf9af80ef3e9b03b2847fa89d'
  'DoorIcons+NoBorderSearch' = 'b9fb214e8f8b3d3a5b1a52f1ba190c162554f1b6a2f63988b4684809d89fcb29'
  'NoWear+DoorIcons+NoBorderSearch' = '91d34a4f73afa9f571085adf4d4b570cff02a3016ffec8a18ea8e3175187396a'
  'PriceInfo+DoorIcons+NoBorderSearch' = 'fb42268082ac801cd7960c63d0519869818d6708dc2295816cfbb98a10dfc861'
  'NoWear+PriceInfo+DoorIcons+NoBorderSearch' = 'a563304e0a161f7bb2688f23e1e654f94ed7c80ad2c41529be9064cc97f9f5e7'
  'ExtraButtons+DoorIcons+NoBorderSearch' = '1abaa07d097a459216e3f6396e7873b2e5b3e7d557f44c7e2d65e69ce508fb26'
  'NoWear+ExtraButtons+DoorIcons+NoBorderSearch' = 'b10a706f8b014a3ac6e5e6498d041f57d24da8b75058676953bc3da2672366f0'
  'PriceInfo+ExtraButtons+DoorIcons+NoBorderSearch' = '5d3a00a8c5765cba25a99329c93bc36ab99153f47d5a8266094ab34b03d34a3a'
  'NoWear+PriceInfo+ExtraButtons+DoorIcons+NoBorderSearch' = '92d36c745c2c7dbdeb067b36dfe4798d3a22361636c34f31fc6fc853c799c919'
  'OpenDoors+DoorIcons+NoBorderSearch' = '63388476a99f4a15f5a4706e11f13db46381f39f02d9365352cbce52b2f969dc'
  'NoWear+OpenDoors+DoorIcons+NoBorderSearch' = '669354008d2d98bdaa329ac0794f26f10ab604c356517711bf1aab77757dbbcf'
  'PriceInfo+OpenDoors+DoorIcons+NoBorderSearch' = '48e38c1af9ef06897b431694d6fb4b2facb5b6163c05a80a08e83c096d967c88'
  'NoWear+PriceInfo+OpenDoors+DoorIcons+NoBorderSearch' = '71672b8b43a2d3856eee4b38fb1490cc4ab1cdfc9a37783f366f8fe43bdab325'
  'ExtraButtons+OpenDoors+DoorIcons+NoBorderSearch' = '54ed3fa2284f51eb53a7b5682ae57012fd8269476b6c43134be66d8f6eb0bdfb'
  'NoWear+ExtraButtons+OpenDoors+DoorIcons+NoBorderSearch' = '4d0616609c86fb056ff2f2031d080651373c00cec14f84dddddc316ddc2a7318'
  'PriceInfo+ExtraButtons+OpenDoors+DoorIcons+NoBorderSearch' = '4c9dc3a25d5c2325c9f4e64ca05f61e7f64992b0f52092053c9830c2921297a8'
  'NoWear+PriceInfo+ExtraButtons+OpenDoors+DoorIcons+NoBorderSearch' = '22ba6a71ba80d77c47ea1cb219e677e8e1eb96982f286e272777dd69b2e5cfc9'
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
    if ($Features -contains 'DoorIcons') { Add-DoorIcons $module $script:ModHooksPath ($Features -contains 'OpenDoors') }
    if ($Features -contains 'NoBorderSearch') { Add-NoBorderSearch $module }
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
      DoorIcons = (Test-DoorIcons $module)
      NoBorderSearch = (Test-NoBorderSearch $module)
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
