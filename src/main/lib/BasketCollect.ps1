# Basket collects goods: with a basket in hand 1, picked-up items go into the basket. The logic
# is the C# class JalopyMod.BasketCollect (src/hooks/BasketCollect.cs), copied from
# JalopyMod.Hooks.dll. Dot-sourced by Mod.ps1; no user interface.

$script:BasketCollectTypeName = 'JalopyMod.BasketCollect'

function Add-BasketCollect($module, [string]$HooksPath) {
  $types = Copy-HookTypes $module $HooksPath @($script:BasketCollectTypeName)
  $basket = $types[$script:BasketCollectTypeName]
  $op = [Mono.Cecil.Cil.OpCodes]
  # Prefixes: ObjectPickup.PickUp() -> BeforePickUp(this); DragRigidbody.Update() -> Tick(this).
  foreach ($hook in @(@('ObjectPickup', 'PickUp', 'BeforePickUp'), @('DragRigidbody', 'Update', 'Tick'))) {
    $target = $module.GetType($hook[0]).Methods | Where-Object { $_.Name -eq $hook[1] -and $_.Parameters.Count -eq 0 }
    $call = $basket.Methods | Where-Object { $_.Name -eq $hook[2] }
    if ($null -eq $target -or $null -eq $call) { throw "Basket: $($hook[0]).$($hook[1]) or $($hook[2]) not found." }
    $il = $target.Body.GetILProcessor()
    $first = $target.Body.Instructions[0]
    $il.InsertBefore($first, $il.Create($op::Ldarg_0))
    $il.InsertBefore($first, $il.Create($op::Call, $call))
  }
}

function Test-BasketCollect($module) { return $null -ne $module.GetType($script:BasketCollectTypeName) }
