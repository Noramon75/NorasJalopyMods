# Opt-in test of the mod patcher against real game files, which are not in the repository.
#   -ManagedDir  copy of Jalopy_Data\Managed with the ORIGINAL Assembly-UnityScript.dll (game 1.0)
#   -NoWearDll   Assembly-UnityScript.dll patched by the old No Wear byte patcher
#   -CecilPath   Mono.Cecil.dll 0.11.6 (net40)
#   -HooksPath   JalopyMod.Hooks.dll built by src\build\Build-Hooks.ps1 (default: src\main\lib)
# Prints the build hash per feature combination; these are the values of $ModBuildHashes.
param(
  [Parameter(Mandatory)] [string]$ManagedDir,
  [Parameter(Mandatory)] [string]$NoWearDll,
  [Parameter(Mandatory)] [string]$CecilPath,
  [string]$HooksPath
)
$ErrorActionPreference = 'Stop'
# $PSScriptRoot is empty in parameter defaults of Windows PowerShell 5.1.
if (-not $HooksPath) { $HooksPath = Join-Path $PSScriptRoot '..\main\lib\JalopyMod.Hooks.dll' }
$libDir = Join-Path $PSScriptRoot '..\main\lib'
. (Join-Path $libDir 'Mod.ps1')
$ModHooksPath = $HooksPath

$failures = 0
function Check([bool]$ok, [string]$what) {
  if ($ok) { Write-Host "ok   $what" } else { Write-Host "FAIL $what"; $script:failures++ }
}

# Every library in lib\ is dot-sourced by Mod.ps1 and vice versa.
$sourced = @([regex]::Matches((Get-Content (Join-Path $libDir 'Mod.ps1') -Raw), "Join-Path \`$PSScriptRoot '([^']+\.ps1)'") | ForEach-Object { $_.Groups[1].Value }) + 'Mod.ps1'
$present = @(Get-ChildItem $libDir -Filter *.ps1 | ForEach-Object Name)
Check (@(Compare-Object ($sourced | Sort-Object) ($present | Sort-Object)).Count -eq 0) 'lib\*.ps1 matches the libraries Mod.ps1 loads'

# Every feature appears in exactly one menu layer.
$inLayers = @($ModGroups.Values | ForEach-Object { $_ })
Check (@(Compare-Object ($inLayers | Sort-Object) ($ModFeatures | Sort-Object)).Count -eq 0 -and $inLayers.Count -eq $ModFeatures.Count) 'every feature is in exactly one menu layer'

# Local temporary folder with the references; File.Replace is not supported on \\wsl.localhost.
$work = Join-Path ([IO.Path]::GetTempPath()) ('jalopymod-test-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $work | Out-Null
$env:APPDATA = Join-Path $work 'appdata'
try {
  Get-ChildItem $ManagedDir -Filter *.dll | Where-Object { $_.Name -ne 'Assembly-UnityScript.dll' } | Copy-Item -Destination $work
  $original = Join-Path $work 'original.dll'
  Copy-Item (Join-Path $ManagedDir 'Assembly-UnityScript.dll') $original
  $byteNoWear = Join-Path $work 'nowear-byte.dll'
  Copy-Item $NoWearDll $byteNoWear
  Check ((Get-FileSha256 $original) -eq $ModOriginalHash) 'input is the original game 1.0 DLL'
  Check ((Get-FileSha256 $byteNoWear) -eq $ModNoWearByteHash) 'input is the old No Wear byte patch'

  # Every status flag must equal whether the feature is in the set.
  function Test-Status($s, [string[]]$set) {
    foreach ($f in $ModFeatures) { if ([bool]$s[$f] -ne ($set -contains $f)) { return $false } }
    return $true
  }
  # Status of the inputs.
  $s = Get-ModStatus $original $CecilPath
  Check ((Test-Status $s @()) -and $s.Known) 'status of the original: all off, known'
  $s = Get-ModStatus $byteNoWear $CecilPath
  Check ((Test-Status $s @('NoWear')) -and $s.Known) 'status of the byte patch: No Wear on, known'

  # No Wear with Cecil gives the same instructions as the old byte patch in all 23 methods.
  # (File hashes differ: Cecil re-encodes the headers of method bodies it has read.)
  $a = Join-Path $work 'nowear-cecil.dll'
  Invoke-ModTransform $original $a @('NoWear') $CecilPath
  $ma = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($a)
  $mb = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($byteNoWear)
  $differences = 0
  foreach ($rid in @($NoWearSites | ForEach-Object { $_[1] } | Sort-Object -Unique)) {
    $token = New-Object Mono.Cecil.MetadataToken([Mono.Cecil.TokenType]::Method, [uint32]$rid)
    $ia = @($ma.MainModule.LookupToken($token).Body.Instructions | ForEach-Object { $_.ToString() })
    $ib = @($mb.MainModule.LookupToken($token).Body.Instructions | ForEach-Object { $_.ToString() })
    if (@(Compare-Object $ia $ib -SyncWindow 0).Count -ne 0) { $differences++ }
  }
  $ma.Dispose(); $mb.Dispose()
  Check ($differences -eq 0) 'No Wear via Cecil has the same instructions as the old byte patch'

  # All combinations: deterministic, known hash, detected status.
  $combos = @()
  for ($mask = 1; $mask -lt [math]::Pow(2, $ModFeatures.Count); $mask++) {
    $combos += , @(for ($i = 0; $i -lt $ModFeatures.Count; $i++) { if ($mask -band (1 -shl $i)) { $ModFeatures[$i] } })
  }
  # Each combination is built once and checked against its known hash; building the full
  # combination twice checks that the output is deterministic.
  foreach ($c in $combos) {
    $key = Get-ModKey $c
    $o1 = Join-Path $work 'b1.dll'
    Invoke-ModTransform $original $o1 $c $CecilPath
    $h = Get-FileSha256 $o1
    Write-Host "     '$key' = '$h'"
    Check ($ModBuildHashes[$key] -eq $h) "${key}: matches the known build hash"
    $s = Get-ModStatus $o1 $CecilPath
    Check (Test-Status $s $c) "${key}: status detected"
    if ($c.Count -eq $ModFeatures.Count) {
      Copy-Item $o1 (Join-Path $work 'all.dll')
      $o2 = Join-Path $work 'b2.dll'
      Invoke-ModTransform $original $o2 $c $CecilPath
      Check ($h -eq (Get-FileSha256 $o2)) "${key}: deterministic"
      Remove-Item $o2
    }
    Remove-Item $o1
  }

  # Extra buttons structure.
  $asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $work 'all.dll'))
  $module = $asm.MainModule
  foreach ($e in $ExtraButtonsBindings.GetEnumerator()) {
    $u = $module.GetType($e.Key).Methods | Where-Object { $_.Name -eq 'Update' }
    $ins = @($u.Body.Instructions)
    Check ($ins[0].Operand -eq $e.Value -and $ins[1].Operand.Name -eq 'Down' -and $ins[5].Operand -eq 'Trigger') "$($e.Key).Update starts with the '$($e.Value)' prefix"
  }
  $calls = @{}
  foreach ($t in $module.GetTypes()) {
    foreach ($m in $t.Methods) {
      if (-not $m.HasBody) { continue }
      foreach ($i in $m.Body.Instructions) {
        if ($i.Operand -is [Mono.Cecil.MethodReference] -and $i.Operand.DeclaringType.Namespace -eq 'JalopyMod') {
          $k = $i.Operand.DeclaringType.Name + '.' + $i.Operand.Name
          $calls[$k] = 1 + [int]$calls[$k]
        }
      }
    }
  }
  $asm.Dispose()
  Check (Test-OpenDoors $module) 'EnvironmentDoors.Trigger starts with isLocked = false'
  $doorUpdate = @(($module.GetType('EnvironmentDoors').Methods | Where-Object { $_.Name -eq 'Update' }).Body.Instructions)
  Check ($doorUpdate[0].OpCode.Code -eq 'Ldarg_0' -and $doorUpdate[1].Operand.FullName -like '*JalopyMod.DoorIcons::Tick*') 'EnvironmentDoors.Update starts with DoorIcons.Tick(this)'
  $flag = ($module.GetType('JalopyMod.DoorIcons').Methods | Where-Object { $_.Name -eq 'ShowLockedDoors' }).Body.Instructions[0]
  Check ($flag.OpCode.Code -eq 'Ldc_I4_1') 'door icons show locked doors when Open all doors is in the build'
  $papers = @((Get-BorderPapersMoveNext $module).Body.Instructions | Where-Object { $_.OpCode.Code -eq 'Ldstr' -and $_.Operand -eq 'NoSearch' })
  Check ($papers.Count -eq 9) "border papers check starts NoSearch in all 9 places ($($papers.Count))"
  foreach ($hook in @(@('ObjectPickup', 'PickUp', 'BeforePickUp'), @('DragRigidbody', 'Update', 'Tick'))) {
    $ins = @(($module.GetType($hook[0]).Methods | Where-Object { $_.Name -eq $hook[1] -and $_.Parameters.Count -eq 0 }).Body.Instructions)
    Check ($ins[0].OpCode.Code -eq 'Ldarg_0' -and $ins[1].Operand.FullName -like "*JalopyMod.BasketCollect::$($hook[2])*") "$($hook[0]).$($hook[1]) starts with BasketCollect.$($hook[2])(this)"
  }
  foreach ($menu in @(@('mainMenu', 'TickPause'), @('MainMenuBook', 'TickTitle'))) {
    $ins = @(($module.GetType($menu[0]).Methods | Where-Object { $_.Name -eq 'Update' -and $_.Parameters.Count -eq 0 }).Body.Instructions)
    Check ($ins[0].OpCode.Code -eq 'Ldarg_0' -and $ins[1].Operand.FullName -like "*JalopyMod.KeyBindingsMenu::$($menu[1])*") "$($menu[0]).Update starts with KeyBindingsMenu.$($menu[1])(this)"
  }
  foreach ($e in @{ 'BasketCollect.BeforePickUp' = 1; 'BasketCollect.Tick' = 1; 'DoorIcons.Tick' = 1; 'ExtraButtons.Down' = 7; 'ExtraButtons.IgnitionHeld' = 4; 'ExtraButtons.IgnitionReleased' = 2; 'ExtraButtons.HornReleased' = 2; 'ExtraButtons.WalkSpeed' = 1; 'ExtraButtons.InDriverSeat' = 1; 'PriceInfo.Suffix' = 4 }.GetEnumerator()) {
    Check ($calls[$e.Key] -eq $e.Value) "$($e.Key) called $($e.Value) times ($($calls[$e.Key]))"
  }

  # Price info behavior: run the injected method by reflection on an uninitialized ObjectPickup.
  $pi = Join-Path $work 'priceinfo.dll'
  Invoke-ModTransform $original $pi @('PriceInfo') $CecilPath
  $refDir = $work
  [AppDomain]::CurrentDomain.add_AssemblyResolve([ResolveEventHandler] {
    param($sender, $e)
    $p = Join-Path $refDir ((New-Object Reflection.AssemblyName($e.Name)).Name + '.dll')
    if (Test-Path $p) { return [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($p)) }
    return $null
  })
  $game = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($pi))
  $pickupType = $game.GetType('ObjectPickup')
  $suffix = $game.GetType('JalopyMod.PriceInfo').GetMethod('Suffix')
  function Rate([bool]$trade, [int]$good, [single]$buyValue, [single]$sellValue, [bool]$buy) {
    $p = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($pickupType)
    $pickupType.GetField('isTradeGood').SetValue($p, $trade)
    $pickupType.GetField('supplyNumber').SetValue($p, $good)
    $pickupType.GetField('buyValue').SetValue($p, $buyValue)
    $pickupType.GetField('sellValue').SetValue($p, $sellValue)
    return $suffix.Invoke($null, @($p, $buy))
  }
  $red = 'c02020'; $green = '208020'
  Check ((Rate $true 4 7.3 3.6 $true) -eq " [$green](---)[-]") 'tobacco buy 7.3 -> green (---): cheap to buy is good'
  Check ((Rate $true 4 7.3 3.6 $false) -eq " [$red](---)[-]") 'tobacco sell 3.6 -> red (---): low sell price is bad'
  Check ((Rate $true 0 20.0 0 $true) -eq " [$green](---)[-]") 'alcohol buy at minimum -> green (---)'
  Check ((Rate $true 0 51.2 0 $true) -eq (' (' + [char]0x00D8 + ')')) 'alcohol buy at midpoint -> (O with stroke)'
  Check ((Rate $true 0 0 57.0 $false) -eq (' (' + [char]0x00D8 + ')')) 'alcohol sell at midpoint -> (O with stroke)'
  Check ((Rate $true 0 82.5 0 $true) -eq " [$red](+++)[-]") 'alcohol buy at maximum -> red (+++)'
  Check ((Rate $true 0 60.0 0 $true) -eq " [$red](+)[-]") 'alcohol buy 60 -> red (+)'
  Check ((Rate $true 0 0.4 0 $true) -eq " [$green](---)[-]") 'alcohol bug price below range -> green (---)'
  Check ((Rate $true 0 0 110.0 $false) -eq " [$green](+++)[-]") 'alcohol sell 110 -> green (+++)'
  Check ((Rate $true 2 0 4.5 $false) -eq " [$green](+++)[-]") 'coffee sell uses buy range 0.75-4.5'
  Check ((Rate $true 5 0 0 $true) -eq '') 'price 0 -> no suffix'
  Check ((Rate $false 4 7.3 3.6 $true) -eq '') 'not a trade good -> no suffix'
  Check ((Rate $true 9 7.3 3.6 $true) -eq '') 'unknown good -> no suffix'

  # Hook merge: a C# self-test type copied into the game DLL runs like compiled game code.
  $merged = Join-Path $work 'merged.dll'
  $merged2 = Join-Path $work 'merged2.dll'
  foreach ($out in $merged, $merged2) {
    Invoke-CecilRewrite $original $out $CecilPath { param($m) Copy-HookTypes $m $HooksPath @('JalopyMod.MergeSelfTest') | Out-Null }
  }
  Check ((Get-FileSha256 $merged) -eq (Get-FileSha256 $merged2)) 'hook merge is deterministic'
  $mergedAsm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($merged))
  $doorType = $mergedAsm.GetType('EnvironmentDoors')
  $describe = $mergedAsm.GetType('JalopyMod.MergeSelfTest').GetMethod('Describe')
  $door = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($doorType)
  $doorType.GetField('isLocked').SetValue($door, $true)
  Check ($describe.Invoke($null, @($door, 2)) -eq 'two/2/1/locked/1') 'merged code: game field, switch, list, static counter'
  Check ($describe.Invoke($null, @($null, 4)) -eq 'many/4/14/none/2') 'merged code: exception handler'

  # Original backup: reconstructed from an old byte patch, and from the old patchers' backups.
  $dll = Join-Path $work 'Assembly-UnityScript.dll'
  Copy-Item $byteNoWear $dll
  Check ((Get-FileSha256 (Get-ModOriginal $dll)) -eq $ModOriginalHash) 'original reconstructed from the byte patch'
  Remove-Item "$dll.jalopymod-original"
  Copy-Item $original "$dll.nowear-original"
  Check ((Get-FileSha256 (Get-ModOriginal $dll)) -eq $ModOriginalHash) 'original taken from .nowear-original'
  Remove-Item "$dll.jalopymod-original", "$dll.nowear-original"
  Copy-Item $byteNoWear "$dll.pricerating-previous"
  Copy-Item (Join-Path $work 'all.dll') $dll -Force
  Check ((Get-FileSha256 (Get-ModOriginal $dll)) -eq $ModOriginalHash) 'original reconstructed from .pricerating-previous'
  Remove-Item "$dll.pricerating-previous"

  # Switching through the menu logic: toggle one feature at a time from the byte patch.
  Copy-Item $byteNoWear $dll -Force
  foreach ($set in @(@('NoWear', 'PriceInfo'), @('NoWear', 'PriceInfo', 'ExtraButtons', 'OpenDoors'), @('PriceInfo', 'ExtraButtons'), @('OpenDoors'), @())) {
    Install-Mod $dll $set $CecilPath
    $s = Get-ModStatus $dll $CecilPath
    $name = if ($set.Count) { Get-ModKey $set } else { 'none' }
    Check ($s.Known -and (Test-Status $s $set)) "install ${name}: status matches"
  }
  Check ((Get-FileSha256 $dll) -eq $ModOriginalHash) 'all off restores the exact original'
  Check (@(Get-ChildItem $work | Where-Object { $_.Name -like 'Assembly-UnityScript.dll?*' -and $_.Name -ne 'Assembly-UnityScript.dll.jalopymod-original' }).Count -eq 0) 'no temporary files left'

  # Settings round trip (APPDATA points into the work folder).
  Save-ModDllSetting 'C:\x\Assembly-UnityScript.dll'
  Check ((Read-ModDllSetting) -eq 'C:\x\Assembly-UnityScript.dll') 'settings remember the DLL path'
  Write-Host "     Steam search on this machine: $(Find-JalopyDll)"
} finally { Remove-Item -Recurse -Force $work }

if ($failures) { Write-Host "$failures failure(s)"; exit 1 }
Write-Host 'all checks passed'
