# Extra buttons: keyboard keys for the dashboard controls, a run key, and a page for these keys on
# the game's key binding page. The logic is C# (src/hooks/ExtraButtons.cs, KeyBindings.cs,
# KeyNames.cs, KeyBindingsMenu.cs); this file copies it and hooks it in.
# Dot-sourced by Mod.ps1; no user interface.
#
# In the driver's seat, a key sends the same "Trigger" message to a dashboard control that a click
# sends (DragRigidbody), so the game's own rules apply (battery, seat, border checks).
# Walking speed is doubled while the run key (default Left Shift) is held.

$script:ExtraButtonsTypeName = 'JalopyMod.ExtraButtons'
# C# types (src/hooks): the key logic, the key storage, the key table, the options page.
$script:ExtraButtonsHookTypes = @('JalopyMod.ExtraButtons', 'JalopyMod.KeyBindings', 'JalopyMod.KeyNames', 'JalopyMod.KeyBindingsMenu')

# Dashboard control class -> action (JalopyMod.KeyBindings.Actions). The control's Update() gets
# a prefix that sends "Trigger" to its GameObject when the action's key goes down while the
# player is in the driver's seat. The keys are set on the game's key binding page.
$script:ExtraButtonsBindings = [ordered]@{
  HandbrakeLogic    = 'Handbrake'
  HazardsLogic      = 'HazardLights'
  CarHorn           = 'Horn'
  IgnitionLogic     = 'Ignition'
  WindowWipersLogic = 'Wipers'
  HeadlightLogic    = 'Lights'
  RadioFreqLogic    = 'Radio'
}

# Copies the C# types and returns their methods by name.
function Add-ExtraButtonsType($module, [string]$HooksPath) {
  $types = Copy-HookTypes $module $HooksPath $script:ExtraButtonsHookTypes
  $methods = @{}
  foreach ($m in $types[$script:ExtraButtonsTypeName].Methods) { $methods[$m.Name] = $m }
  $methods.TickPause = $types['JalopyMod.KeyBindingsMenu'].Methods | Where-Object { $_.Name -eq 'TickPause' }
  $methods.TickTitle = $types['JalopyMod.KeyBindingsMenu'].Methods | Where-Object { $_.Name -eq 'TickTitle' }
  return $methods
}

function Add-ExtraButtonsHooks($module, $methods) {
  $op = [Mono.Cecil.Cil.OpCodes]
  $getGameObject = Find-MethodReference $module 'UnityEngine.GameObject UnityEngine.Component::get_gameObject()'
  $sendMessage = Find-MethodReference $module 'System.Void UnityEngine.GameObject::SendMessage(System.String)'
  $count = @{ Prefix = 0; IgnitionHeld = 0; IgnitionReleased = 0; HornReleased = 0; WalkSpeed = 0; Menu = 0 }

  # Prefix in each control's Update(): if (ExtraButtons.Down(action)) gameObject.SendMessage("Trigger").
  foreach ($e in $script:ExtraButtonsBindings.GetEnumerator()) {
    $t = $module.GetType($e.Key)
    $update = $t.Methods | Where-Object { $_.Name -eq 'Update' -and $_.Parameters.Count -eq 0 }
    if ($null -eq $update) { throw "Extra buttons: $($e.Key).Update not found." }
    $il = $update.Body.GetILProcessor()
    $first = $update.Body.Instructions[0]
    foreach ($ins in @(
        $il.Create($op::Ldstr, $e.Value),
        $il.Create($op::Call, $methods.Down),
        $il.Create($op::Brfalse, $first),
        $il.Create($op::Ldarg_0),
        $il.Create($op::Callvirt, $getGameObject),
        $il.Create($op::Ldstr, 'Trigger'),
        $il.Create($op::Callvirt, $sendMessage))) {
      $il.InsertBefore($first, $ins)
    }
    $count.Prefix++
  }

  # Hold and release checks: swap the called method in place, the argument stays the same.
  function Swap($method, $from, $to, [string]$counter) {
    foreach ($ins in $method.Body.Instructions) {
      if ($ins.OpCode -eq $op::Call -and $ins.Operand.FullName -eq $from.FullName) {
        $ins.Operand = $to
        $count[$counter]++
      }
    }
  }
  $getKey = Find-MethodReference $module 'System.Boolean UnityEngine.Input::GetKey(System.String)'
  $getKeyUp = Find-MethodReference $module 'System.Boolean UnityEngine.Input::GetKeyUp(System.String)'
  $ignition = $module.GetType('IgnitionLogic')
  $ignitionUpdate = $ignition.Methods | Where-Object { $_.Name -eq 'Update' }
  # The ignition click is a coroutine; its state machine checks whether the button is still held.
  $ignitionTrigger = ($ignition.NestedTypes | Where-Object { $_.Name -like '$Trigger$*' }).NestedTypes |
    ForEach-Object { $_.Methods } | Where-Object { $_.Name -eq 'MoveNext' }
  if (@($ignitionTrigger).Count -ne 1) { throw 'Extra buttons: IgnitionLogic trigger coroutine not found.' }
  Swap $ignitionUpdate $getKey $methods.IgnitionHeld 'IgnitionHeld'
  Swap $ignitionUpdate $getKeyUp $methods.IgnitionReleased 'IgnitionReleased'
  Swap $ignitionTrigger $getKey $methods.IgnitionHeld 'IgnitionHeld'
  $hornUpdate = $module.GetType('CarHorn').Methods | Where-Object { $_.Name -eq 'Update' }
  Swap $hornUpdate $getKeyUp $methods.HornReleased 'HornReleased'

  # Options page: prefix in the menus' Update() for the mod's key binding page.
  foreach ($menu in @(@('mainMenu', $methods.TickPause), @('MainMenuBook', $methods.TickTitle))) {
    $update = $module.GetType($menu[0]).Methods | Where-Object { $_.Name -eq 'Update' -and $_.Parameters.Count -eq 0 }
    if ($null -eq $update) { throw "Extra buttons: $($menu[0]).Update not found." }
    $il = $update.Body.GetILProcessor()
    $first = $update.Body.Instructions[0]
    $il.InsertBefore($first, $il.Create($op::Ldarg_0))
    $il.InsertBefore($first, $il.Create($op::Call, $menu[1]))
    $count.Menu++
  }

  # Walking speed: RigidbodyController.FixedUpdate sets speed = 8 when standing.
  $fixed = $module.GetType('RigidbodyController').Methods | Where-Object { $_.Name -eq 'FixedUpdate' }
  $list = @($fixed.Body.Instructions)
  for ($i = 0; $i -lt $list.Count - 2; $i++) {
    if ($list[$i].OpCode -eq $op::Ldc_I4_8 -and $list[$i + 1].OpCode -eq $op::Conv_R4 -and
        $list[$i + 2].OpCode -eq $op::Stfld -and $list[$i + 2].Operand.Name -eq 'speed') {
      # conv.r4 on the float result is a no-op, so only the constant is replaced.
      $list[$i].OpCode = $op::Call
      $list[$i].Operand = $methods.WalkSpeed
      $count.WalkSpeed++
    }
  }
  return $count
}

# Expected hook counts in game version 1.0; any other count aborts the patch.
$script:ExtraButtonsExpected = @{ Prefix = 7; IgnitionHeld = 4; IgnitionReleased = 2; HornReleased = 2; WalkSpeed = 1; Menu = 2 }

# Applies extra buttons to a module.
function Add-ExtraButtons($module, [string]$HooksPath) {
  $methods = Add-ExtraButtonsType $module $HooksPath
  $count = Add-ExtraButtonsHooks $module $methods
  foreach ($k in $script:ExtraButtonsExpected.Keys) {
    if ($count[$k] -ne $script:ExtraButtonsExpected[$k]) {
      throw "Extra buttons: $($count[$k]) sites for $k instead of $($script:ExtraButtonsExpected[$k])."
    }
  }
}

function Test-ExtraButtons($module) { return $null -ne $module.GetType($script:ExtraButtonsTypeName) }

# Length in bytes of the prefix that Add-ExtraButtonsHooks puts in front of an Update method,
# 0 if there is none. The prefix is 7 instructions: ldstr, call Down, brfalse, ldarg.0,
# callvirt get_gameObject, ldstr "Trigger", callvirt SendMessage.
function Get-ExtraButtonsPrefixLength($method) {
  $ins = $method.Body.Instructions
  if ($ins.Count -gt 7 -and $ins[1].OpCode.Code -eq 'Call' -and $ins[1].Operand.DeclaringType.FullName -eq $script:ExtraButtonsTypeName -and $ins[1].Operand.Name -eq 'Down') {
    return $ins[7].Offset
  }
  return 0
}
