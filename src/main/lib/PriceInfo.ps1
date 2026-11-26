# Price info: appends a rating (---) to (+++) to the buy and sell value of trade goods on the
# inspector notepad. Dot-sourced by Mod.ps1; no user interface.

$script:PriceInfoTypeName = 'JalopyMod.PriceInfo'
# Type name of the prototype builds, recognized when reading the status.
$script:PriceInfoLegacyTypeName = 'JalopyMod.PriceRating'

# Base price range per trade good (ObjectPickup.supplyNumber), from Store.RandomizeBasePrices
# of game version 1.0. Index: 0 Alcohol, 1 Pharmaceuticals, 2 Coffee, 3 Textiles, 4 Tobacco, 5 Meat.
$script:PriceInfoBase = @(
  @(40.0, 55.0), @(15.0, 20.0), @(1.5, 3.0), @(0.5, 1.25), @(10.0, 15.0), @(3.0, 5.5)
)

# Labels from cheapest to most expensive band; the range is split into equal bands. The color
# says whether the price is good for the player: when buying low is green and high is red,
# when selling the other way round. [rrggbb]...[-] is NGUI's inline color markup, which the
# notepad label renders. The middle band uses U+00D8 (O with stroke), written as [char] to
# keep this file ASCII.
$script:PriceInfoBands = 7
$script:PriceInfoMiddle = ' (' + [char]0x00D8 + ')'
$script:PriceInfoRed = 'c02020'
$script:PriceInfoGreen = '208020'
function Get-PriceInfoLabels([bool]$Buy) {
  $low = if ($Buy) { $script:PriceInfoGreen } else { $script:PriceInfoRed }
  $high = if ($Buy) { $script:PriceInfoRed } else { $script:PriceInfoGreen }
  return @(
    " [$low](---)[-]", " [$low](--)[-]", " [$low](-)[-]", $script:PriceInfoMiddle,
    " [$high](+)[-]", " [$high](++)[-]", " [$high](+++)[-]"
  )
}

function Get-PriceInfoRange([int]$Good, [bool]$Buy) {
  # Regular price range over all countries and economy states 1-5: buy factors 0.5-1.5,
  # sell factors 0.25-2.0. Store.PriceRounding sets the coffee sell price to its buy price.
  $lo = [double]$script:PriceInfoBase[$Good][0]
  $hi = [double]$script:PriceInfoBase[$Good][1]
  if ($Buy -or $Good -eq 2) { return @((0.5 * $lo), (1.5 * $hi)) }
  return @((0.25 * $lo), (2.0 * $hi))
}

function Add-PriceInfoMethod($module) {
  $ts = $module.TypeSystem
  $pickup = $module.GetType('ObjectPickup')
  if ($null -eq $pickup) { throw 'Price info: type ObjectPickup not found.' }
  $field = @{}
  foreach ($n in 'isTradeGood', 'supplyNumber', 'buyValue', 'sellValue') {
    $f = $pickup.Fields | Where-Object { $_.Name -eq $n }
    if ($null -eq $f) { throw "Price info: field ObjectPickup.$n not found." }
    $field[$n] = $f
  }

  $typeAttrs = [Mono.Cecil.TypeAttributes]'Public, Abstract, Sealed, BeforeFieldInit'
  $type = New-Object Mono.Cecil.TypeDefinition('JalopyMod', 'PriceInfo', $typeAttrs, $ts.Object)
  $module.Types.Add($type)

  $methodAttrs = [Mono.Cecil.MethodAttributes]'Public, Static, HideBySig'
  $method = New-Object Mono.Cecil.MethodDefinition('Suffix', $methodAttrs, $ts.String)
  $method.Parameters.Add((New-Object Mono.Cecil.ParameterDefinition('pickup', [Mono.Cecil.ParameterAttributes]::None, $pickup)))
  $method.Parameters.Add((New-Object Mono.Cecil.ParameterDefinition('buy', [Mono.Cecil.ParameterAttributes]::None, $ts.Boolean)))
  $type.Methods.Add($method)

  $body = $method.Body
  $body.InitLocals = $true
  $vValue = New-Object Mono.Cecil.Cil.VariableDefinition($ts.Single)
  $vLo = New-Object Mono.Cecil.Cil.VariableDefinition($ts.Single)
  $vHi = New-Object Mono.Cecil.Cil.VariableDefinition($ts.Single)
  $vBand = New-Object Mono.Cecil.Cil.VariableDefinition($ts.Int32)
  foreach ($v in $vValue, $vLo, $vHi, $vBand) { $body.Variables.Add($v) }

  $il = $body.GetILProcessor()
  $op = [Mono.Cecil.Cil.OpCodes]
  $empty = $il.Create($op::Ldstr, '')
  $calc = $il.Create($op::Ldloc, $vValue)
  $readSell = $il.Create($op::Ldarg_0)
  $haveValue = $il.Create($op::Ldloc, $vValue)

  # Not a trade good: no suffix.
  $il.Append($il.Create($op::Ldarg_0))
  $il.Append($il.Create($op::Ldfld, $field.isTradeGood))
  $il.Append($il.Create($op::Brfalse, $empty))
  # value = buy ? pickup.buyValue : pickup.sellValue
  $il.Append($il.Create($op::Ldarg_1))
  $il.Append($il.Create($op::Brfalse, $readSell))
  $il.Append($il.Create($op::Ldarg_0))
  $il.Append($il.Create($op::Ldfld, $field.buyValue))
  $il.Append($il.Create($op::Stloc, $vValue))
  $il.Append($il.Create($op::Br, $haveValue))
  $il.Append($readSell)
  $il.Append($il.Create($op::Ldfld, $field.sellValue))
  $il.Append($il.Create($op::Stloc, $vValue))
  # A price of 0 means not for sale (or a game bug): no suffix.
  $il.Append($haveValue)
  $il.Append($il.Create($op::Ldc_R4, [single]0))
  $il.Append($il.Create($op::Ble_Un, $empty))

  # Select the range by good and direction.
  for ($good = 0; $good -lt $script:PriceInfoBase.Count; $good++) {
    $next = $il.Create($op::Nop)
    $sellRange = $il.Create($op::Nop)
    $buyRange = Get-PriceInfoRange $good $true
    $sellRangeValues = Get-PriceInfoRange $good $false
    $il.Append($il.Create($op::Ldarg_0))
    $il.Append($il.Create($op::Ldfld, $field.supplyNumber))
    $il.Append($il.Create($op::Ldc_I4, [int]$good))
    $il.Append($il.Create($op::Bne_Un, $next))
    $il.Append($il.Create($op::Ldarg_1))
    $il.Append($il.Create($op::Brfalse, $sellRange))
    $il.Append($il.Create($op::Ldc_R4, [single]$buyRange[0]))
    $il.Append($il.Create($op::Stloc, $vLo))
    $il.Append($il.Create($op::Ldc_R4, [single]$buyRange[1]))
    $il.Append($il.Create($op::Stloc, $vHi))
    $il.Append($il.Create($op::Br, $calc))
    $il.Append($sellRange)
    $il.Append($il.Create($op::Ldc_R4, [single]$sellRangeValues[0]))
    $il.Append($il.Create($op::Stloc, $vLo))
    $il.Append($il.Create($op::Ldc_R4, [single]$sellRangeValues[1]))
    $il.Append($il.Create($op::Stloc, $vHi))
    $il.Append($il.Create($op::Br, $calc))
    $il.Append($next)
  }
  $il.Append($il.Create($op::Br, $empty))

  # band = (int)((value - lo) / (hi - lo) * 7), clamped to 0..6
  $il.Append($calc)
  $il.Append($il.Create($op::Ldloc, $vLo))
  $il.Append($il.Create($op::Sub))
  $il.Append($il.Create($op::Ldloc, $vHi))
  $il.Append($il.Create($op::Ldloc, $vLo))
  $il.Append($il.Create($op::Sub))
  $il.Append($il.Create($op::Div))
  $il.Append($il.Create($op::Ldc_R4, [single]$script:PriceInfoBands))
  $il.Append($il.Create($op::Mul))
  $il.Append($il.Create($op::Conv_I4))
  $il.Append($il.Create($op::Stloc, $vBand))
  $notBelow = $il.Create($op::Ldloc, $vBand)
  $il.Append($il.Create($op::Ldloc, $vBand))
  $il.Append($il.Create($op::Ldc_I4_0))
  $il.Append($il.Create($op::Bge, $notBelow))
  $il.Append($il.Create($op::Ldc_I4_0))
  $il.Append($il.Create($op::Stloc, $vBand))
  $il.Append($notBelow)
  $notAbove = $il.Create($op::Ldloc, $vBand)
  $il.Append($il.Create($op::Ldc_I4, [int]($script:PriceInfoBands - 1)))
  $il.Append($il.Create($op::Ble, $notAbove))
  $il.Append($il.Create($op::Ldc_I4, [int]($script:PriceInfoBands - 1)))
  $il.Append($il.Create($op::Stloc, $vBand))
  $il.Append($notAbove)
  # Labels 0-6 are the sell labels, 7-13 the buy labels: index = band + (buy ? 7 : 0).
  $labels = @(Get-PriceInfoLabels $false) + @(Get-PriceInfoLabels $true)
  $targets = New-Object 'Mono.Cecil.Cil.Instruction[]' $labels.Count
  for ($i = 0; $i -lt $targets.Length; $i++) { $targets[$i] = $il.Create($op::Ldstr, $labels[$i]) }
  $switch = $il.Create($op::Switch, $targets)
  $il.Append($il.Create($op::Ldarg_1))
  $il.Append($il.Create($op::Brfalse, $switch))
  $il.Append($il.Create($op::Ldc_I4, [int]$script:PriceInfoBands))
  $il.Append($il.Create($op::Add))
  $il.Append($switch)
  $il.Append($il.Create($op::Br, $empty))
  foreach ($t in $targets) {
    $il.Append($t)
    $il.Append($il.Create($op::Ret))
  }
  $il.Append($empty)
  $il.Append($il.Create($op::Ret))
  return $method
}

function Add-PriceInfoCalls($module, $suffix) {
  # Appends the suffix wherever the inspector notepad (DragRigidbody) prints a buy or sell value:
  #   <load pickup>; ldflda ObjectPickup::<value>; call Single::ToString; call op_Addition
  # becomes the same followed by <load pickup>; ldc.i4 buy; call Suffix; call op_Addition.
  $drag = $module.GetType('DragRigidbody')
  if ($null -eq $drag) { throw 'Price info: type DragRigidbody not found.' }
  $op = [Mono.Cecil.Cil.OpCodes]
  $count = 0
  foreach ($m in $drag.Methods) {
    if (-not $m.HasBody) { continue }
    $il = $m.Body.GetILProcessor()
    $list = @($m.Body.Instructions)
    for ($i = 1; $i -lt $list.Count - 2; $i++) {
      $ins = $list[$i]
      if ($ins.OpCode -ne $op::Ldflda) { continue }
      if ($ins.Operand.DeclaringType.Name -ne 'ObjectPickup') { continue }
      $name = $ins.Operand.Name
      if ($name -ne 'buyValue' -and $name -ne 'sellValue') { continue }
      $toString = $list[$i + 1]
      $concat = $list[$i + 2]
      if ($toString.OpCode -ne $op::Call -or $toString.Operand.Name -ne 'ToString') { continue }
      if ($concat.OpCode -ne $op::Call -or $concat.Operand.Name -ne 'op_Addition') { continue }
      $load = $list[$i - 1]
      if ($load.OpCode.Code -notmatch '^(Ldloc|Ldarg)') { throw "Price info: unexpected load instruction in $($m.Name)." }
      $loadCopy = if ($null -eq $load.Operand) { $il.Create($load.OpCode) } else { $il.Create($load.OpCode, $load.Operand) }
      $flag = if ($name -eq 'buyValue') { $il.Create($op::Ldc_I4_1) } else { $il.Create($op::Ldc_I4_0) }
      $callSuffix = $il.Create($op::Call, $suffix)
      $concat2 = $il.Create($op::Call, $concat.Operand)
      $il.InsertAfter($concat, $loadCopy)
      $il.InsertAfter($loadCopy, $flag)
      $il.InsertAfter($flag, $callSuffix)
      $il.InsertAfter($callSuffix, $concat2)
      $count++
    }
  }
  return $count
}

# Applies price info to a module.
function Add-PriceInfo($module) {
  $suffix = Add-PriceInfoMethod $module
  $sites = Add-PriceInfoCalls $module $suffix
  if ($sites -ne 4) { throw "Price info: expected 4 text sites, found $sites." }
}

function Test-PriceInfo($module) {
  return ($null -ne $module.GetType($script:PriceInfoTypeName)) -or ($null -ne $module.GetType($script:PriceInfoLegacyTypeName))
}
