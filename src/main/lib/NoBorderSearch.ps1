# No border search (cheat): the border guard never walks to the boot. Where the papers check
# (BorderLogic.ReadThroughPapers) starts the guard with StartCoroutine("GuardToBoot"), it starts
# "NoSearch" instead: the game's own "all OK" path, which opens the gate. Contraband and stolen
# goods are only found by the boot and crate searches, so they pass. Unpaid fines are handled
# separately by the game. Dot-sourced by Mod.ps1; no user interface.

function Get-BorderPapersMoveNext($module) {
  $border = $module.GetType('BorderLogic')
  $m = $border.NestedTypes | Where-Object { $_.Name -like '$ReadThroughPapers$*' } |
    ForEach-Object { $_.NestedTypes } | ForEach-Object { $_.Methods } | Where-Object { $_.Name -eq 'MoveNext' }
  if (@($m).Count -ne 1) { throw 'No border search: ReadThroughPapers coroutine not found.' }
  return $m
}

function Add-NoBorderSearch($module) {
  $moveNext = Get-BorderPapersMoveNext $module
  $count = 0
  foreach ($ins in $moveNext.Body.Instructions) {
    if ($ins.OpCode.Code -eq 'Ldstr' -and $ins.Operand -eq 'GuardToBoot') { $ins.Operand = 'NoSearch'; $count++ }
  }
  if ($count -ne 6) { throw "No border search: $count guard starts instead of 6." }
}

function Test-NoBorderSearch($module) {
  $moveNext = Get-BorderPapersMoveNext $module
  return -not ($moveNext.Body.Instructions | Where-Object { $_.OpCode.Code -eq 'Ldstr' -and $_.Operand -eq 'GuardToBoot' })
}
