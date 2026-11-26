# Door icons: the game's animated exit sign above every door that can be opened. The logic is
# the C# class JalopyMod.DoorIcons (src/hooks/DoorIcons.cs), copied from JalopyMod.Hooks.dll.
# Dot-sourced by Mod.ps1; no user interface.

$script:DoorIconsTypeName = 'JalopyMod.DoorIcons'

# $ShowLocked: Open all doors is in the same build, so locked doors get an icon too.
function Add-DoorIcons($module, [string]$HooksPath, [bool]$ShowLocked) {
  $types = Copy-HookTypes $module $HooksPath @($script:DoorIconsTypeName)
  $icons = $types[$script:DoorIconsTypeName]
  $op = [Mono.Cecil.Cil.OpCodes]
  if ($ShowLocked) {
    # ShowLockedDoors() compiles to "ldc.i4.0; ret"; the constant becomes true.
    $flag = $icons.Methods | Where-Object { $_.Name -eq 'ShowLockedDoors' }
    $first = $flag.Body.Instructions[0]
    if ($first.OpCode -ne $op::Ldc_I4_0) { throw 'Door icons: unexpected ShowLockedDoors body.' }
    $first.OpCode = $op::Ldc_I4_1
  }
  # Prefix of EnvironmentDoors.Update(): JalopyMod.DoorIcons.Tick(this).
  $tick = $icons.Methods | Where-Object { $_.Name -eq 'Tick' }
  $update = $module.GetType('EnvironmentDoors').Methods | Where-Object { $_.Name -eq 'Update' -and $_.Parameters.Count -eq 0 }
  if ($null -eq $tick -or $null -eq $update) { throw 'Door icons: Tick or EnvironmentDoors.Update not found.' }
  $il = $update.Body.GetILProcessor()
  $first = $update.Body.Instructions[0]
  $il.InsertBefore($first, $il.Create($op::Ldarg_0))
  $il.InsertBefore($first, $il.Create($op::Call, $tick))
}

function Test-DoorIcons($module) { return $null -ne $module.GetType($script:DoorIconsTypeName) }
