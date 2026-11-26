# Extra buttons: keyboard keys for the dashboard controls and a sprint key.
# Dot-sourced by Mod.ps1; no user interface.
#
# In the driver's seat, a key sends the same "Trigger" message to a dashboard control that a click
# sends (DragRigidbody), so the game's own rules apply (battery, seat, border checks).
# Walking speed is doubled while left shift is held.

$script:ExtraButtonsTypeName = 'JalopyMod.ExtraButtons'

# Dashboard control class -> key (Unity key name). The control's Update() gets a prefix that
# sends "Trigger" to its GameObject when the key goes down while the player is in the driver's seat.
$script:ExtraButtonsBindings = [ordered]@{
  HandbrakeLogic    = 'space'
  HazardsLogic      = 'f'
  CarHorn           = 'h'
  IgnitionLogic     = 'j'
  WindowWipersLogic = 'k'
  HeadlightLogic    = 'l'
  RadioFreqLogic    = 'r'
}
$script:ExtraButtonsSprintKey = 'left shift'
$script:ExtraButtonsWalkSpeed = 8.0
$script:ExtraButtonsSprintSpeed = 16.0

function Add-ExtraButtonsType($module) {
  $ts = $module.TypeSystem
  $op = [Mono.Cecil.Cil.OpCodes]
  $ref = @{
    GetKey          = Find-MethodReference $module 'System.Boolean UnityEngine.Input::GetKey(System.String)'
    GetKeyDown      = Find-MethodReference $module 'System.Boolean UnityEngine.Input::GetKeyDown(System.String)'
    GetKeyUp        = Find-MethodReference $module 'System.Boolean UnityEngine.Input::GetKeyUp(System.String)'
    FindObjectOfType = Find-MethodReference $module 'UnityEngine.Object UnityEngine.Object::FindObjectOfType(System.Type)'
    GetTypeFromHandle = Find-MethodReference $module 'System.Type System.Type::GetTypeFromHandle(System.RuntimeTypeHandle)'
    Implicit        = Find-MethodReference $module 'System.Boolean UnityEngine.Object::op_Implicit(UnityEngine.Object)'
    TimeScale       = Find-MethodReference $module 'System.Single UnityEngine.Time::get_timeScale()'
    GetComponent    = Find-MethodReference $module 'UnityEngine.Component UnityEngine.GameObject::GetComponent(System.Type)'
  }
  $controller = $module.GetType('RigidbodyController')
  $driving = $controller.Fields | Where-Object { $_.Name -eq 'driving' }
  $seatObj = $controller.Fields | Where-Object { $_.Name -eq 'seatObj' }
  $seatLogic = $module.GetType('SeatLogic')
  $isSat = $seatLogic.Fields | Where-Object { $_.Name -eq 'isSat' }
  if ($null -eq $driving -or $null -eq $seatObj -or $null -eq $isSat) { throw 'Extra buttons: seat or driving fields not found.' }

  $type = New-Object Mono.Cecil.TypeDefinition('JalopyMod', 'ExtraButtons', [Mono.Cecil.TypeAttributes]'Public, Abstract, Sealed, BeforeFieldInit', $ts.Object)
  $module.Types.Add($type)
  $player = New-Object Mono.Cecil.FieldDefinition('player', [Mono.Cecil.FieldAttributes]'Private, Static', $controller)
  $type.Fields.Add($player)
  $staticAttrs = [Mono.Cecil.MethodAttributes]'Public, Static, HideBySig'
  function NewMethod([string]$name, $returnType, [string[]]$stringParams) {
    $m = New-Object Mono.Cecil.MethodDefinition($name, $staticAttrs, $returnType)
    foreach ($p in $stringParams) { $m.Parameters.Add((New-Object Mono.Cecil.ParameterDefinition($p, [Mono.Cecil.ParameterAttributes]::None, $ts.String))) }
    $type.Methods.Add($m)
    return $m
  }
  $methods = @{}

  # bool InDriverSeat(): the player sits in the driver's seat (SeatLogic.isSat of the seat the
  # player controller uses) or drives (RigidbodyController.driving, set after a click on the
  # steering wheel), and the game is not paused.
  $m = NewMethod 'InDriverSeat' $ts.Boolean @()
  $seat = New-Object Mono.Cecil.Cil.VariableDefinition($seatLogic)
  $m.Body.Variables.Add($seat)
  $il = $m.Body.GetILProcessor()
  $no = $il.Create($op::Ldc_I4_0)
  $have = $il.Create($op::Ldsfld, $player)
  $notPaused = $il.Create($op::Call, $ref.TimeScale)
  $il.Append($il.Create($op::Ldsfld, $player))
  $il.Append($il.Create($op::Call, $ref.Implicit))
  $il.Append($il.Create($op::Brtrue, $have))
  $il.Append($il.Create($op::Ldtoken, $controller))
  $il.Append($il.Create($op::Call, $ref.GetTypeFromHandle))
  $il.Append($il.Create($op::Call, $ref.FindObjectOfType))
  $il.Append($il.Create($op::Isinst, $controller))
  $il.Append($il.Create($op::Stsfld, $player))
  $il.Append($il.Create($op::Ldsfld, $player))
  $il.Append($il.Create($op::Call, $ref.Implicit))
  $il.Append($il.Create($op::Brfalse, $no))
  $il.Append($have)
  $il.Append($il.Create($op::Ldfld, $driving))
  $il.Append($il.Create($op::Brtrue, $notPaused))
  $il.Append($il.Create($op::Ldsfld, $player))
  $il.Append($il.Create($op::Ldfld, $seatObj))
  $il.Append($il.Create($op::Call, $ref.Implicit))
  $il.Append($il.Create($op::Brfalse, $no))
  $il.Append($il.Create($op::Ldsfld, $player))
  $il.Append($il.Create($op::Ldfld, $seatObj))
  $il.Append($il.Create($op::Ldtoken, $seatLogic))
  $il.Append($il.Create($op::Call, $ref.GetTypeFromHandle))
  $il.Append($il.Create($op::Callvirt, $ref.GetComponent))
  $il.Append($il.Create($op::Isinst, $seatLogic))
  $il.Append($il.Create($op::Stloc, $seat))
  $il.Append($il.Create($op::Ldloc, $seat))
  $il.Append($il.Create($op::Call, $ref.Implicit))
  $il.Append($il.Create($op::Brfalse, $no))
  $il.Append($il.Create($op::Ldloc, $seat))
  $il.Append($il.Create($op::Ldfld, $isSat))
  $il.Append($il.Create($op::Brfalse, $no))
  $il.Append($notPaused)
  $il.Append($il.Create($op::Ldc_R4, [single]0))
  $il.Append($il.Create($op::Ble_Un, $no))
  $il.Append($il.Create($op::Ldc_I4_1))
  $il.Append($il.Create($op::Ret))
  $il.Append($no)
  $il.Append($il.Create($op::Ret))
  $methods.InDriverSeat = $m

  # bool Down(string key): key went down this frame while in the driver's seat.
  $m = NewMethod 'Down' $ts.Boolean @('key')
  $il = $m.Body.GetILProcessor()
  $no = $il.Create($op::Ldc_I4_0)
  $il.Append($il.Create($op::Ldarg_0))
  $il.Append($il.Create($op::Call, $ref.GetKeyDown))
  $il.Append($il.Create($op::Brfalse, $no))
  $il.Append($il.Create($op::Call, $methods.InDriverSeat))
  $il.Append($il.Create($op::Ret))
  $il.Append($no)
  $il.Append($il.Create($op::Ret))
  $methods.Down = $m

  # Replacements for Input.GetKey/GetKeyUp(string) inside the horn and ignition code, so that
  # holding and releasing the bound key behaves like holding and releasing the mouse button.
  foreach ($spec in @(
      @{ Name = 'IgnitionHeld'; Input = $ref.GetKey; Key = $script:ExtraButtonsBindings.IgnitionLogic },
      @{ Name = 'IgnitionReleased'; Input = $ref.GetKeyUp; Key = $script:ExtraButtonsBindings.IgnitionLogic },
      @{ Name = 'HornReleased'; Input = $ref.GetKeyUp; Key = $script:ExtraButtonsBindings.CarHorn })) {
    $m = NewMethod $spec.Name $ts.Boolean @('key')
    $il = $m.Body.GetILProcessor()
    $yes = $il.Create($op::Ldc_I4_1)
    $il.Append($il.Create($op::Ldarg_0))
    $il.Append($il.Create($op::Call, $spec.Input))
    $il.Append($il.Create($op::Brtrue, $yes))
    $il.Append($il.Create($op::Ldstr, $spec.Key))
    $il.Append($il.Create($op::Call, $spec.Input))
    $il.Append($il.Create($op::Ret))
    $il.Append($yes)
    $il.Append($il.Create($op::Ret))
    $methods[$spec.Name] = $m
  }

  # float WalkSpeed(): sprint speed while the sprint key is held, else the game's walk speed.
  $m = NewMethod 'WalkSpeed' $ts.Single @()
  $il = $m.Body.GetILProcessor()
  $walk = $il.Create($op::Ldc_R4, [single]$script:ExtraButtonsWalkSpeed)
  $il.Append($il.Create($op::Ldstr, $script:ExtraButtonsSprintKey))
  $il.Append($il.Create($op::Call, $ref.GetKey))
  $il.Append($il.Create($op::Brfalse, $walk))
  $il.Append($il.Create($op::Ldc_R4, [single]$script:ExtraButtonsSprintSpeed))
  $il.Append($il.Create($op::Ret))
  $il.Append($walk)
  $il.Append($il.Create($op::Ret))
  $methods.WalkSpeed = $m
  return $methods
}

function Add-ExtraButtonsHooks($module, $methods) {
  $op = [Mono.Cecil.Cil.OpCodes]
  $getGameObject = Find-MethodReference $module 'UnityEngine.GameObject UnityEngine.Component::get_gameObject()'
  $sendMessage = Find-MethodReference $module 'System.Void UnityEngine.GameObject::SendMessage(System.String)'
  $count = @{ Prefix = 0; IgnitionHeld = 0; IgnitionReleased = 0; HornReleased = 0; WalkSpeed = 0 }

  # Prefix in each control's Update(): if (ExtraButtons.Down(key)) gameObject.SendMessage("Trigger").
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
$script:ExtraButtonsExpected = @{ Prefix = 7; IgnitionHeld = 4; IgnitionReleased = 2; HornReleased = 2; WalkSpeed = 1 }

# Applies extra buttons to a module.
function Add-ExtraButtons($module) {
  $methods = Add-ExtraButtonsType $module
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
