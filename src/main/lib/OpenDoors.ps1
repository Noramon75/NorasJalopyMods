# Open all doors (cheat): a click on any door with a lock (EnvironmentDoors) opens it as if it
# were unlocked. Doors whose building has no interior can lead into unbuilt parts of the world.
# Dot-sourced by Mod.ps1; no user interface.

# Prefix of EnvironmentDoors.Trigger(): this.isLocked = false. The click coroutine reads
# isLocked only after Trigger() returns, so the door opens without key or locked sound.
function Add-OpenDoors($module) {
  $doors = $module.GetType('EnvironmentDoors')
  $isLocked = $doors.Fields | Where-Object { $_.Name -eq 'isLocked' }
  $trigger = $doors.Methods | Where-Object { $_.Name -eq 'Trigger' -and $_.Parameters.Count -eq 0 }
  if ($null -eq $isLocked -or $null -eq $trigger) { throw 'Open all doors: EnvironmentDoors.isLocked or Trigger not found.' }
  $il = $trigger.Body.GetILProcessor()
  $first = $trigger.Body.Instructions[0]
  $op = [Mono.Cecil.Cil.OpCodes]
  foreach ($ins in @($il.Create($op::Ldarg_0), $il.Create($op::Ldc_I4_0), $il.Create($op::Stfld, $isLocked))) {
    $il.InsertBefore($first, $ins)
  }
}

function Test-OpenDoors($module) {
  $trigger = $module.GetType('EnvironmentDoors').Methods | Where-Object { $_.Name -eq 'Trigger' -and $_.Parameters.Count -eq 0 }
  $ins = $trigger.Body.Instructions
  return ($ins.Count -gt 3 -and $ins[0].OpCode.Code -eq 'Ldarg_0' -and $ins[1].OpCode.Code -eq 'Ldc_I4_0' -and
    $ins[2].OpCode.Code -eq 'Stfld' -and $ins[2].Operand.Name -eq 'isLocked')
}
