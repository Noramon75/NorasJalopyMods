# No Wear: replaces 80 arithmetic updates (sub, once add) of consumption and wear values with
# pop, so the value is written back unchanged. Dot-sourced by Mod.ps1; no user interface.
#
# Each site: absolute file offset in the original DLL (used to undo the old byte patcher),
# MethodDef row id and IL offset in the original DLL (used with Mono.Cecil), original opcode
# (89 = sub, 88 = add). The replacement is always 38 = pop.
$script:NoWearSites = @(
  ,@(57737,301,161,89) # condition: CarCollisions::ApplyDamage
  ,@(57966,301,390,89) # condition: CarCollisions::ApplyDamage
  ,@(58195,301,619,89) # condition: CarCollisions::ApplyDamage
  ,@(58424,301,848,89) # condition: CarCollisions::ApplyDamage
  ,@(58647,301,1071,89) # condition: CarCollisions::ApplyDamage
  ,@(58870,301,1294,89) # condition: CarCollisions::ApplyDamage
  ,@(59068,301,1492,89) # condition: CarCollisions::ApplyDamage
  ,@(59513,305,293,89) # charge: CarHorn::Update
  ,@(75523,357,1199,89) # charge: CarLogic::Update
  ,@(75813,357,1489,89) # charge: CarLogic::Update
  ,@(76126,357,1802,89) # charge: CarLogic::Update
  ,@(76416,357,2092,89) # charge: CarLogic::Update
  ,@(135390,439,58,89) # currentWaterCharges: CarPerformance::Minus1Water
  ,@(140564,455,124,89) # condition: CarPerformance::PotHoleHitFLWheel
  ,@(140780,456,124,89) # condition: CarPerformance::PotHoleHitFRWheel
  ,@(140996,457,124,89) # condition: CarPerformance::PotHoleHitRLWheel
  ,@(141212,458,124,89) # condition: CarPerformance::PotHoleHitRRWheel
  ,@(307057,686,125,89) # currentWaterCharges: EngineComponent::LeakWater
  ,@(310423,693,95,89) # currentFuelAmount: EngineComponent::LeakFuel
  ,@(310555,694,111,89) # condition: EngineComponent::CarburettorDurabilityLossCalc
  ,@(311307,695,111,89) # condition: EngineComponent::AirFilterDurabilityLossCalc
  ,@(312085,696,137,89) # condition: EngineComponent::EngineDurabilityLossCalc
  ,@(314058,698,1026,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(314124,698,1092,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(314145,698,1113,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(314997,698,1965,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(315063,698,2031,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(315084,698,2052,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(315930,698,2898,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(315989,698,2957,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(316019,698,2987,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(316527,698,3495,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(316585,698,3553,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(316615,698,3583,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(316703,698,3671,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(316773,698,3741,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(316831,698,3799,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(316915,698,3883,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(318275,698,5243,89) # condition: EngineComponent::TyreDurabilityLossCalc
  ,@(1412470,3112,2154,89) # charge: IgnitionLogic::Update
  ,@(1413009,3112,2693,89) # charge: IgnitionLogic::Update
  ,@(1413465,3112,3149,89) # charge: IgnitionLogic::Update
  ,@(1413922,3112,3606,89) # charge: IgnitionLogic::Update
  ,@(1414235,3112,3919,89) # charge: IgnitionLogic::Update
  ,@(1416319,3127,239,89) # currentFuelAmount: $::MoveNext
  ,@(1686059,4593,663,89) # currentFuelAmount: CarControleScript::Update
  ,@(1686880,4597,452,89) # currentFuelAmount: CarControleScript::CalculateSpeed
  ,@(1687094,4597,666,88) # currentFuelAmount: CarControleScript::CalculateSpeed
  ,@(1702440,4638,1848,89) # condition: SkiddingScript::Update
  ,@(1702616,4638,2024,89) # condition: SkiddingScript::Update
  ,@(1702792,4638,2200,89) # condition: SkiddingScript::Update
  ,@(1702967,4638,2375,89) # condition: SkiddingScript::Update
  ,@(1703143,4638,2551,89) # condition: SkiddingScript::Update
  ,@(1703319,4638,2727,89) # condition: SkiddingScript::Update
  ,@(1704044,4638,3452,89) # condition: SkiddingScript::Update
  ,@(1704220,4638,3628,89) # condition: SkiddingScript::Update
  ,@(1704396,4638,3804,89) # condition: SkiddingScript::Update
  ,@(1704571,4638,3979,89) # condition: SkiddingScript::Update
  ,@(1704747,4638,4155,89) # condition: SkiddingScript::Update
  ,@(1704923,4638,4331,89) # condition: SkiddingScript::Update
  ,@(1705957,4638,5365,89) # condition: SkiddingScript::Update
  ,@(1706133,4638,5541,89) # condition: SkiddingScript::Update
  ,@(1706309,4638,5717,89) # condition: SkiddingScript::Update
  ,@(1706484,4638,5892,89) # condition: SkiddingScript::Update
  ,@(1706660,4638,6068,89) # condition: SkiddingScript::Update
  ,@(1706836,4638,6244,89) # condition: SkiddingScript::Update
  ,@(1707561,4638,6969,89) # condition: SkiddingScript::Update
  ,@(1707737,4638,7145,89) # condition: SkiddingScript::Update
  ,@(1707913,4638,7321,89) # condition: SkiddingScript::Update
  ,@(1708088,4638,7496,89) # condition: SkiddingScript::Update
  ,@(1708264,4638,7672,89) # condition: SkiddingScript::Update
  ,@(1708440,4638,7848,89) # condition: SkiddingScript::Update
  ,@(1288337,2587,2765,89) # fuelMix: RefuelLogic::Update
  ,@(1288099,2587,2527,89) # fuelTillOilDown: RefuelLogic::Update
  ,@(427745,1146,385,89) # fuelMix: FuelSupplyRelay::PortableFuelActionNoOil
  ,@(427587,1146,227,89) # fuelTillOilDown: FuelSupplyRelay::PortableFuelActionNoOil
  ,@(428501,1147,385,89) # fuelMix: FuelSupplyRelay::PortableFuelActionLeanOil
  ,@(428343,1147,227,89) # fuelTillOilDown: FuelSupplyRelay::PortableFuelActionLeanOil
  ,@(429781,1148,385,89) # fuelMix: FuelSupplyRelay::PortableFuelActionOptimalOil
  ,@(429623,1148,227,89) # fuelTillOilDown: FuelSupplyRelay::PortableFuelActionOptimalOil
)
$script:NoWearPop = 38

# Finds the instruction of a site. Extra buttons inserts a prefix at the start of some Update
# methods (two of them contain No Wear sites); that prefix shifts the IL offsets.
function Find-NoWearInstruction($module, $site) {
  $token = New-Object Mono.Cecil.MetadataToken([Mono.Cecil.TokenType]::Method, [uint32]$site[1])
  $method = $module.LookupToken($token)
  if ($null -eq $method -or -not $method.HasBody) { throw "No Wear: method $($site[1]) not found." }
  $shift = Get-ExtraButtonsPrefixLength $method
  foreach ($ins in $method.Body.Instructions) {
    if ($ins.Offset -eq $site[2] + $shift) { return $ins }
  }
  throw "No Wear: no instruction at IL offset $($site[2]) in $($method.FullName)."
}

# Returns 'on', 'off', or 'mixed' for a module.
function Get-NoWearState($module) {
  $on = 0; $off = 0
  foreach ($site in $script:NoWearSites) {
    $code = [int](Find-NoWearInstruction $module $site).OpCode.Value
    if ($code -eq $script:NoWearPop) { $on++ } elseif ($code -eq $site[3]) { $off++ }
  }
  if ($on -eq $script:NoWearSites.Count) { return 'on' }
  if ($off -eq $script:NoWearSites.Count) { return 'off' }
  return 'mixed'
}

# Applies No Wear to a module read from the original DLL.
function Add-NoWear($module) {
  foreach ($site in $script:NoWearSites) {
    $ins = Find-NoWearInstruction $module $site
    if ([int]$ins.OpCode.Value -ne $site[3]) { throw "No Wear: unexpected instruction at $($site[2]) in method $($site[1])." }
    $ins.OpCode = [Mono.Cecil.Cil.OpCodes]::Pop
  }
}

# Undoes the old byte patcher (Jalopy 1.0 No Wear v1.1) on raw file bytes.
function Undo-NoWearBytePatch([byte[]]$bytes) {
  foreach ($site in $script:NoWearSites) {
    if ($bytes[$site[0]] -ne $script:NoWearPop) { throw 'No Wear byte check failed.' }
    $bytes[$site[0]] = [byte]$site[3]
  }
}
