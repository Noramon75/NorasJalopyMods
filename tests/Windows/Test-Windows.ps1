# Checks on Windows with .NET Framework 4.8, the runtime of the app (Windows PowerShell 5.1):
#   1. the app's Core patches the original game DLL to PatchInfo.PatchedHash (same as the .NET 10 tests);
#   2. the patched DLL binds to NorasJalopyMods.Game.dll in its folder, as the game's Mono loads it
#      from Jalopy_Data\Managed, and the hooks behave per settings (engine-free parts only);
#   3. the app's windows build with all controls; pictures of them go to -PictureDir.
# Nothing outside a temporary folder is touched; %APPDATA% is not used.
#   -AppDir      build output of src/Ui (bin\<Configuration>\net48)
#   -GameManaged copy of Jalopy_Data\Managed with the ORIGINAL game 1.0 DLLs
#   -WorkDir     the temporary folder (default: a new one in %TEMP%). The assemblies this script
#                loads stay locked until PowerShell exits, so its own cleanup cannot remove them;
#                the gate passes a folder inside its work folder, which it deletes afterwards.
param(
  [Parameter(Mandatory)] [string]$AppDir,
  [Parameter(Mandatory)] [string]$GameManaged,
  [string]$PictureDir,
  [string]$WorkDir
)
$ErrorActionPreference = 'Stop'
$failures = 0
function Check([bool]$ok, [string]$what) {
  if ($ok) { Write-Output "ok   $what" } else { Write-Output "FAIL $what"; $script:failures++ }
}

$work = if ($WorkDir) { $WorkDir } else { Join-Path ([IO.Path]::GetTempPath()) ('njm-test-' + [Guid]::NewGuid().ToString('N')) }
New-Item -ItemType Directory $work | Out-Null
try {
  # Copies, so nothing locks the build output or the game data.
  $app = Join-Path $work 'app'
  Copy-Item -Recurse $AppDir $app
  $game = Join-Path $work 'steamapps\common\Jalopy'
  $managed = Join-Path $game 'Jalopy_Data\Managed'
  New-Item -ItemType Directory $managed | Out-Null
  Get-ChildItem $GameManaged -Filter *.dll | Copy-Item -Destination $managed
  [IO.File]::WriteAllBytes((Join-Path $game 'Jalopy.exe'), [byte[]](0x4d, 0x5a))

  Add-Type -Path (Join-Path $app 'Mono.Cecil.dll')
  Add-Type -Path (Join-Path $app 'NorasJalopyMods.Core.dll')
  $info = [NorasJalopyMods.Core.PatchInfo]
  $dll = Join-Path $managed $info::GameDllName
  $modSource = Join-Path $app $info::ModAssemblyFile

  # 1. Patch with the app's runtime.
  $original = [IO.File]::ReadAllBytes($dll)
  Check ([NorasJalopyMods.Core.Hashes]::Sha256($original) -eq $info::OriginalHash) 'game data holds the original game 1.0 DLL'
  $patched = [NorasJalopyMods.Core.GamePatcher]::Patch($original, $modSource)
  $hash = [NorasJalopyMods.Core.Hashes]::Sha256($patched)
  Check ($hash -eq $info::PatchedHash) "patch on .NET Framework gives PatchInfo.PatchedHash ($hash)"

  # 2. Binding and hook behavior. A separate folder, so the original stays for step 3.
  $bind = Join-Path $work 'bind'
  New-Item -ItemType Directory $bind | Out-Null
  Get-ChildItem $managed -Filter *.dll | Where-Object { $_.Name -ne $info::GameDllName } | Copy-Item -Destination $bind
  [IO.File]::WriteAllBytes((Join-Path $bind $info::GameDllName), $patched)
  Copy-Item $modSource $bind
  $gameAsm = [Reflection.Assembly]::LoadFrom((Join-Path $bind $info::GameDllName))
  $found = @{}
  for ($rid = 1; $rid -lt 20000; $rid++) {
    try { $m = $gameAsm.ManifestModule.ResolveMethod(0x0A000000 + $rid) } catch [ArgumentOutOfRangeException] { break } catch { continue }
    if ($m.DeclaringType.Assembly.GetName().Name -eq $info::ModAssemblyName) { $found[$m.DeclaringType.Name + '.' + $m.Name] = $m }
  }
  # Every method reference into the mod assembly (listed with Cecil) must resolve at runtime.
  $cecil = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((New-Object IO.MemoryStream (, $patched)))
  $expected = @($cecil.MainModule.GetMemberReferences() | Where-Object { $_ -is [Mono.Cecil.MethodReference] -and $_.DeclaringType.Scope.Name -eq $info::ModAssemblyName } |
    ForEach-Object { $_.DeclaringType.Name + '.' + $_.Name } | Sort-Object -Unique)
  $cecil.Dispose()
  Check ($found.Count -eq $expected.Count -and $expected.Count -gt 0) "patched DLL resolves all $($expected.Count) hook methods: $(($found.Keys | Sort-Object) -join ', ')"
  $mods = $found['WearSites.SubF'].DeclaringType.Assembly
  Check ($mods.Location -like "$bind*") 'NorasJalopyMods.Game.dll is loaded from the game folder'

  # Settings injected; the real mods.ini is not read.
  $dict = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::OrdinalIgnoreCase)
  $dict['NoDrain.FuelAndOil'] = '1'; $dict['NoDrain.Battery'] = '1'; $dict['PriceInfo'] = '1'; $dict['NoBorderSearch'] = '1'
  $dict['OpenDoors'] = '1'; $dict['DebugMessages'] = '1'
  foreach ($k in 'SpongeUnlimited', 'SuperCleaner', 'RepairKitUnlimited', 'CarNeverDirty', 'NoBorderFines', 'NoIllegalGoods', 'InfiniteMoney', 'IgnoreStolenGoods') { $dict[$k] = '1' }
  $mods.GetType('NorasJalopyMods.Settings').GetField('values', [Reflection.BindingFlags]'NonPublic,Static').SetValue($null, $dict)
  $noWear = $mods.GetType('NorasJalopyMods.CheatNoWearAndDrain')
  $subF = $mods.GetType('NorasJalopyMods.WearSites').GetMethod('SubF'); $subI = $noWear.GetMethod('SubI'); $addF = $noWear.GetMethod('AddF')
  # With DebugMessages on, the engine calls of the message fail outside Unity and must be swallowed.
  Check ($subF.Invoke($null, @([single]10, [single]3, 1)) -eq 10) 'No Wear fuel and oil on: value stays (debug message outside Unity ignored)'
  Check ($subF.Invoke($null, @([single]10, [single]3, 0)) -eq 7) 'No Wear tyres off: value drops'
  Check ($subF.Invoke($null, @([single]10, [single]3, 4)) -eq 10) 'No Wear battery on'
  Check ($subI.Invoke($null, @(10, 3, 2)) -eq 7) 'No Wear water off (int)'
  Check ($addF.Invoke($null, @([single]10, [single]3, 3)) -eq 13) 'No Wear engine parts off (add site)'

  $guard = $mods.GetType('NorasJalopyMods.CheatNoBorderSearch').GetMethod('Guard')
  Check ($guard.Invoke($null, @('GuardToBoot')) -eq 'NoSearch') 'No border search on: guard takes the NoSearch path'
  Check ($guard.Invoke($null, @('Other')) -eq 'Other') 'No border search leaves other coroutines alone'

  function Call([string]$type, [string]$method, [object[]]$arguments) { $mods.GetType('NorasJalopyMods.' + $type).GetMethod($method).Invoke($null, $arguments) }
  Check ((Call 'CheatSpongeUnlimited' 'SpongeCost' @()) -eq 0) 'Sponge never runs out: a wipe costs nothing'
  Check ((Call 'CheatSuperCleaner' 'Alpha' @([single]0.66)) -eq 0) 'Super cleaner: one wipe cleans'
  Check ((Call 'RepairKitSites' 'Use' @([single]1, [single]0.5)) -eq 1) 'Repair kit unlimited: the budget stays'
  Check ((Call 'CheatCarNeverDirty' 'Rate' @([single]0.02)) -eq 0 -and (Call 'CheatCarNeverDirty' 'Level' @([single]0.4)) -eq 0 -and (Call 'CheatCarNeverDirty' 'Skip' @())) 'Car never dirty: no dirt rate, clean load, puddles skipped'
  Check ((Call 'CheatNoBorderFines' 'Penalty' @(20)) -eq 0) 'No border fines: driving fine dropped'
  Check ((Call 'CheatNoIllegalGoods' 'BannedNumber' @(3)) -eq -1) 'No illegal goods: nothing banned'
  Check ((Call 'CheatInfiniteMoney' 'Add' @(250, -40)) -eq 10000) 'Infinite money: the wallet stays at 10000'
  Check ((Call 'CheatIgnoreStolenGoods' 'Purchased' @($false)) -and (Call 'CheatIgnoreStolenGoods' 'Purchased' @($true))) 'Ignore stolen goods: an unpaid item counts as paid in the search'
  Check ((Call 'CheatTyreKitAlwaysRepairs' 'InEngine' @(0)) -eq 0) 'Tyre repair kit always repairs off: loose tyres refused'
  $borderType = $gameAsm.GetType('BorderLogic')
  $border = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($borderType)
  $borderType.GetField('bannedGoodsFound').SetValue($border, 2); $borderType.GetField('stolenGoodsFound').SetValue($border, 1)
  Call 'CheatNoBorderFines' 'Search' @($border) | Out-Null
  Check ($borderType.GetField('bannedGoodsFound').GetValue($border) + $borderType.GetField('stolenGoodsFound').GetValue($border) -eq 0) 'No border fines: nothing to charge for found goods'

  $doorType = $gameAsm.GetType('EnvironmentDoors')
  $door = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($doorType)
  $doorType.GetField('isLocked').SetValue($door, $true)
  $mods.GetType('NorasJalopyMods.CheatOpenDoors').GetMethod('Trigger').Invoke($null, @($door)) | Out-Null
  Check (-not $doorType.GetField('isLocked').GetValue($door)) 'Open all doors unlocks a locked door'

  $pickupType = $gameAsm.GetType('ObjectPickup')
  # The notepad text itself is tested in Core.Tests (QolPriceInfoRules); the game's labels need Unity.
  $p = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($pickupType)
  $pickupType.GetField('isTradeGood').SetValue($p, $false)
  Check ((Call 'QolPriceInfo' 'Text' @('Einkaufswert : 3', $p)) -eq 'Einkaufswert : 3') 'price info leaves the notepad of other objects alone'


  # 3. The app's windows, built offscreen.
  Add-Type -AssemblyName System.Windows.Forms, System.Drawing
  $exe = [Reflection.Assembly]::LoadFrom((Join-Path $app 'NorasJalopyMods.exe'))
  $paths = New-Object NorasJalopyMods.Core.AppPaths (Join-Path $work 'appdata')
  $folder = [NorasJalopyMods.Core.GameFolder]::Inspect($game, $paths)
  Check ($folder.State -eq 'Original') "test game folder is recognized as original ($($folder.State))"
  # Internal types: the single constructor is called directly (PowerShell wraps arguments for Activator).
  function New-Internal([string]$type, [object[]]$arguments) {
    $plain = New-Object object[] $arguments.Length
    for ($i = 0; $i -lt $arguments.Length; $i++) {
      $a = $arguments[$i]
      # Assigned in the branches: an if expression would enumerate a list argument.
      if ($a -is [Management.Automation.PSObject]) { $plain[$i] = $a.psobject.BaseObject } else { $plain[$i] = $a }
    }
    $exe.GetType($type).GetConstructors([Reflection.BindingFlags]'Public,NonPublic,Instance')[0].Invoke($plain)
  }
  $main = New-Internal 'NorasJalopyMods.App.MainForm' @($paths, $folder)
  $installs = New-Object 'Collections.Generic.List[string]'
  $installs.Add('C:\Program Files (x86)\Steam\steamapps\common\Jalopy')
  $pathArgs = New-Object object[] 2
  $pathArgs[0] = $installs
  $pathForm = New-Internal 'NorasJalopyMods.App.GamePathForm' $pathArgs
  function All($c) { $c; foreach ($child in $c.Controls) { All $child } }
  $modChecks = @(All $main | Where-Object { $_ -is [Windows.Forms.CheckBox] -and $_.Tag -is [NorasJalopyMods.ModInfo] })
  $catalogMods = @([NorasJalopyMods.ModCatalog]::Current.Mods)
  $switchMods = @($catalogMods | Where-Object { -not $_.HasOptions })
  # The fixes have no switch of their own: one switch "S.C.R.E.W. Bugs" in the group Bugs, and a
  # bug symbol whose dialog lists them by area, names as labels.
  $fixKeys = @([NorasJalopyMods.ModCatalog]::Current.FixKeys)
  $fixNames = @($catalogMods | Where-Object { $fixKeys -contains $_.Key } | ForEach-Object { $_.Name })
  Check ($modChecks.Count -eq $switchMods.Count - $fixKeys.Count -and $fixKeys.Count -gt 0) "main window has one switch per on/off mod except the fixes ($($modChecks.Count))"
  $mainFixLabels = @(All $main | Where-Object { $_ -is [Windows.Forms.Label] -and $fixNames -contains $_.Text })
  Check ($mainFixLabels.Count -eq 0) "the main window does not list the fixes ($($mainFixLabels.Count))"
  # Crossed swords after every mod that cannot be on together with another (either direction).
  $swords = @(All $main | Where-Object { $_ -is [Windows.Forms.Label] -and $_.Text -eq [string][char]0x2694 })
  $conflicting = @($catalogMods | Where-Object { [NorasJalopyMods.ModCatalog]::Current.ConflictsWith($_.Key).Count -gt 0 })
  Check ($swords.Count -eq $conflicting.Count -and $conflicting.Count -gt 0) "every mod with a conflict shows crossed swords ($($swords.Count) of $($conflicting.Count))"
  $bugButtons = @(All $main | Where-Object { $_ -is [Windows.Forms.Button] -and $_.AccessibleName -eq 'List of the bug fixes' })
  Check ($bugButtons.Count -eq 1 -and $bugButtons[0].Tag -is [Windows.Forms.Form]) 'the group Bugs has one bug symbol with its dialog'
  $bugDialog = $bugButtons[0].Tag
  $areas = @(All $bugDialog | Where-Object { $_ -is [Windows.Forms.GroupBox] } | ForEach-Object { $_.Text })
  $fixLabels = @(All $bugDialog | Where-Object { $_ -is [Windows.Forms.Label] -and $fixNames -contains $_.Text })
  $areaOrder = @('Save, menus, and story', 'Car, driving, and parts', 'Remaining', 'Economy, items, and motel', 'World, routes, and borders')
  Check (($areas -join '|') -eq (@($areaOrder | Where-Object { $areas -contains $_ }) -join '|') -and $areas.Count -ge 3) "the bug list has its areas in the order S, C, R, E, W ($($areas -join ', '))"
  Check ($fixLabels.Count -eq $fixKeys.Count) "the bug list names each fix once without a switch ($($fixLabels.Count))"
  Check (@(All $bugDialog | Where-Object { $_ -is [Windows.Forms.CheckBox] }).Count -eq 0) 'the bug list has no switches'
  # Opened, the list stands at its start (the focus is on the anchor at the top, not on the first
  # "?" further down), and scrolled to its end the last box shows its bottom line.
  $bugDialog.StartPosition = 'Manual'; $bugDialog.Location = New-Object Drawing.Point -5000, -5000
  $bugDialog.Show(); [Windows.Forms.Application]::DoEvents()
  $bugFlow = @(All $bugDialog | Where-Object { $_ -is [Windows.Forms.FlowLayoutPanel] -and $_.AutoScroll })[0]
  Check ($bugFlow.VerticalScroll.Value -eq 0) "the bug list opens at its start (scrolled $($bugFlow.VerticalScroll.Value))"
  $bugFlow.AutoScrollPosition = New-Object Drawing.Point 0, $bugFlow.DisplayRectangle.Height
  [Windows.Forms.Application]::DoEvents()
  $lastBox = @($bugFlow.Controls | Where-Object { $_ -is [Windows.Forms.GroupBox] })[-1]
  Check ($lastBox.Bottom -lt $bugFlow.ClientSize.Height) "the bug list's last box ends inside the list ($($lastBox.Bottom) of $($bugFlow.ClientSize.Height))"
  $bugDialog.Hide()
  # The town list of Port to city is not a mod: it carries no mod tag.
  $choices = @(All $main | Where-Object { $_ -is [Windows.Forms.ComboBox] -and $_.Tag -ne $null })
  $threeWays = @(All $main | Where-Object { $_.GetType().Name -eq 'ThreeWaySwitch' -and $_.Tag -ne $null })
  # Own radio music (MusicSource) has three options but shows as two switches, checked below.
  $threeWayMods = @($catalogMods | Where-Object { $_.ThreeWay -and -not $_.MusicSource })
  $musicMods = @($catalogMods | Where-Object { $_.MusicSource })
  Check ($threeWays.Count -eq $threeWayMods.Count -and $threeWays.Count -gt 0) "one three-way switch per three-way mod ($($threeWays.Count))"
  Check ($choices.Count -eq $catalogMods.Count - $switchMods.Count - $threeWayMods.Count - $musicMods.Count) "one drop-down list per other mod with options ($($choices.Count))"
  $guests = @($threeWays | Where-Object { $_.Tag.Key -eq 'MotelGuestMoney' })[0]
  Check ($guests.Text -eq 'Motel guests give money: at random') "a three-way switch starts at the game's option ($($guests.Text))"
  $guests.SelectedIndex = 2
  Check ($guests.Text -eq 'Motel guests give money: never') "a three-way switch shows the chosen option ($($guests.Text))"
  $guests.SelectedIndex = 0
  # Select all covers on/off mods and three-way mods with an "on" option, without inverted and
  # keep-one switches (Weather), and without mods usable only with another one (Uncle knows it all).
  $allMods = @($catalogMods | Where-Object { (-not $_.HasOptions -or @($_.Options | Where-Object { "$($_.Tone)" -eq 'On' }).Count -gt 0) -and -not $_.Inverted -and -not $_.KeepOne -and -not $_.OnlyWith -and $fixKeys -notcontains $_.Key })
  $multi = @($allMods | Group-Object { "$($_.Tab)/$($_.Category)" } | Where-Object { $_.Count -gt 1 })
  $allSwitches = @(All $main | Where-Object { $_ -is [Windows.Forms.CheckBox] -and $_.Text -eq 'Select all' })
  # A category whose mods are all three-way switches (Shop stock) has a three-way Select all.
  $allThreeWays = @(All $main | Where-Object { $_.GetType().Name -eq 'ThreeWaySwitch' -and $_.Text -eq 'Select all' })
  $multiThreeWay = @($multi | Where-Object { $name = $_.Name; @($catalogMods | Where-Object { "$($_.Tab)/$($_.Category)" -eq $name -and -not $_.ThreeWay }).Count -eq 0 })
  Check ($allSwitches.Count + $allThreeWays.Count -eq $multi.Count -and $allThreeWays.Count -eq $multiThreeWay.Count -and $allThreeWays.Count -gt 0) "one Select all per category with several mods ($($allSwitches.Count) + $($allThreeWays.Count) three-way)"
  # The category Car of the tab Cheat: Car never dirty and the five no-wear switches.
  function GroupOf($c) { while ($c -ne $null -and -not ($c -is [Windows.Forms.GroupBox])) { $c = $c.Parent }; $c }
  $noWear = @($modChecks | Where-Object { "$($_.Tag.Tab)" -eq 'Cheats' -and $_.Tag.Category -eq 'Car' })
  $selectAll = @($allSwitches | Where-Object { (GroupOf $_) -eq (GroupOf $noWear[0]) })
  $noWear[0].Checked = $true
  Check ($selectAll[0].CheckState -eq 'Indeterminate') 'Select all shows a partial selection'
  # A check box has no PerformClick; its OnClick raises the Click event like a mouse click.
  $onClick = [Windows.Forms.Control].GetMethod('OnClick', [Reflection.BindingFlags]'NonPublic,Instance')
  $onClick.Invoke($selectAll[0], @([EventArgs]::Empty)) | Out-Null
  Check (@($noWear | Where-Object { $_.Checked }).Count -eq $noWear.Count -and $selectAll[0].CheckState -eq 'Checked') 'Select all switches all mods of Cheat > Car on'
  $onClick.Invoke($selectAll[0], @([EventArgs]::Empty)) | Out-Null
  Check (@($noWear | Where-Object { $_.Checked }).Count -eq 0 -and $selectAll[0].CheckState -eq 'Unchecked') 'a second click switches them all off'
  $scrapyard = @($threeWays | Where-Object { $_.Tag.Key -eq 'ScrapyardParts' })[0]
  $partsAll = @($allSwitches | Where-Object { (GroupOf $_) -eq (GroupOf $scrapyard) })[0]
  Check ($partsAll -ne $null -and $partsAll.Font.Bold) 'Cheat > Loot has a bold Select all'
  $onClick.Invoke($partsAll, @([EventArgs]::Empty)) | Out-Null
  Check ($scrapyard.SelectedIndex -eq 2 -and $partsAll.CheckState -eq 'Checked') "Select all puts a three-way switch on its 'on' option ($($scrapyard.Text))"
  $onClick.Invoke($partsAll, @([EventArgs]::Empty)) | Out-Null
  Check ($scrapyard.SelectedIndex -eq 0 -and $partsAll.CheckState -eq 'Unchecked') 'a second click puts it back to the game'
  # Shop stock: the three-way Select all shows left or right only when all agree, else the middle;
  # a picked position sets every shop, the middle too while it is shown for a mix.
  $shops = @($threeWays | Where-Object { $_.Tag.Key -like 'Shop*' -and "$($_.Tag.Tab)" -eq 'QualityOfLife' })
  $shopsAll = @($allThreeWays | Where-Object { (GroupOf $_) -eq (GroupOf $shops[0]) })[0]
  $pick = $shopsAll.GetType().GetMethod('Pick', [Reflection.BindingFlags]'NonPublic,Instance')
  function ShopPositions { ($shops | ForEach-Object { $_.Tag.Options[$_.SelectedIndex].Position }) -join ',' }
  Check ($shopsAll -ne $null -and $shopsAll.Font.Bold -and $shopsAll.SelectedIndex -eq 0 -and $shops.Count -gt 1) "QoL > Shops has a bold three-way Select all, at the left while all shops are ($($shops.Count) shops)"
  $shops[0].SelectedIndex = [NorasJalopyMods.ModView]::PositionIndex($shops[0].Tag, 2)
  Check ($shopsAll.SelectedIndex -eq 1) 'one shop on puts the three-way Select all in the middle'
  $pick.Invoke($shopsAll, @(2)) | Out-Null
  Check ((ShopPositions) -eq ((@(2) * $shops.Count) -join ',') -and $shopsAll.SelectedIndex -eq 2) "the right position puts every shop on ($(ShopPositions))"
  $shops[0].SelectedIndex = 0
  Check ($shopsAll.SelectedIndex -eq 1) 'a mix shows the middle'
  $pick.Invoke($shopsAll, @(1)) | Out-Null
  Check ((ShopPositions) -eq ((@(1) * $shops.Count) -join ',') -and $shopsAll.SelectedIndex -eq 1) "the middle picked during a mix puts every shop in the middle ($(ShopPositions))"
  $pick.Invoke($shopsAll, @(0)) | Out-Null
  Check ((ShopPositions) -eq ((@(0) * $shops.Count) -join ',') -and $shopsAll.SelectedIndex -eq 0) "the left position puts every shop back to the game ($(ShopPositions))"
  $weather = @($modChecks | Where-Object { $_.Tag.KeepOne -and $_.Tag.Key -like 'Weather.*' })
  Check ($weather.Count -eq 4 -and @($weather | Where-Object { $_.Checked }).Count -eq 4) 'all four weathers are on by default'
  for ($i = 0; $i -lt 3; $i++) { $weather[$i].Checked = $false }
  $onClick.Invoke($weather[3], @([EventArgs]::Empty)) | Out-Null
  Check ($weather[3].Blocked -and $weather[3].Checked) 'the last weather that is on is blocked and a click does not switch it off'
  $weather[0].Checked = $true
  Check (-not $weather[3].Blocked) 'with two weathers on both can be switched off again'
  for ($i = 1; $i -lt 3; $i++) { $weather[$i].Checked = $true }
  # Road is a keep-one group of its own in the same category: the last road quality is blocked, the weathers are not.
  $road = @($modChecks | Where-Object { $_.Tag.KeepOne -and $_.Tag.Key -like 'Road.*' })
  Check ($road.Count -eq 3 -and @($road | Where-Object { $_.Checked }).Count -eq 3) 'all three road qualities are on by default'
  for ($i = 0; $i -lt 2; $i++) { $road[$i].Checked = $false }
  $onClick.Invoke($road[2], @([EventArgs]::Empty)) | Out-Null
  Check ($road[2].Blocked -and $road[2].Checked -and -not $weather[3].Blocked) 'the last road quality that is on is blocked, the weathers stay free'
  for ($i = 0; $i -lt 2; $i++) { $road[$i].Checked = $true }
  # Time trial locks the mods that block a record: with none of them on it switches on without a
  # question, and they stay blocked (and off) until it is off again.
  $trial = @($modChecks | Where-Object { $_.Tag.Key -eq 'TimeTrial' })[0]
  $trial.Checked = $true
  Check ($trial.Checked -and $noWear[1].Blocked -and -not $noWear[1].Checked) 'Time trial on locks No wear and drain'
  $trial.Checked = $false
  Check (-not $noWear[1].Blocked -and -not $noWear[1].Checked) 'Time trial off unlocks them, they stay off'
  # Own radio music: a switch with a Shuffle switch, Uncle knows it all, and the source panel below
  # it in Sound > Radio; the two switches give the values game, shuffle, and list.
  $radio = @(All $main | Where-Object { $_ -is [Windows.Forms.CheckBox] -and $_.Text -eq 'Own radio music' })[0]
  $shuffle = @(All $main | Where-Object { $_ -is [Windows.Forms.CheckBox] -and $_.Text -eq 'Shuffle' })[0]
  $sourcePanel = @(All $main | Where-Object { $_.GetType().Name -eq 'MusicSourcePanel' })[0]
  Check ($radio -ne $null -and $shuffle -ne $null -and $sourcePanel -ne $null -and (GroupOf $radio).Text -eq 'Radio' -and (GroupOf $sourcePanel) -eq (GroupOf $radio) -and -not $radio.Checked -and -not $shuffle.Enabled) 'Own radio music: switch, Shuffle below it (off while the mod is off), music source in Sound > Radio'
  $radio.Checked = $true
  $radioMod = $catalogMods | Where-Object { $_.Key -eq 'RadioMusic' }
  Check ($shuffle.Enabled -and $shuffle.Checked -and $main.GetType().GetMethod('Current', [Reflection.BindingFlags]'NonPublic,Instance').Invoke($main, @()).Choice($radioMod) -eq 'shuffle') 'switched on, Own radio music shuffles by default'
  $shuffle.Checked = $false
  Check ($main.GetType().GetMethod('Current', [Reflection.BindingFlags]'NonPublic,Instance').Invoke($main, @()).Choice($radioMod) -eq 'list') 'Shuffle off plays in the list order'
  # Uncle knows it all: below Shuffle, usable only with own music, and off again with it.
  $uncle = @(All $main | Where-Object { $_ -is [Windows.Forms.CheckBox] -and $_.Text -eq 'Uncle knows it all' })[0]
  Check ($uncle -ne $null -and (GroupOf $uncle) -eq (GroupOf $radio) -and -not $uncle.Blocked) 'Uncle knows it all is free while own music plays'
  $uncle.Checked = $true
  $shuffle.Checked = $true
  $radio.Checked = $false
  Check (-not $uncle.Checked -and $uncle.Blocked) 'switching Own radio music off switches Uncle knows it all off and blocks it'
  $fixedCombo = @($choices | Where-Object { $_.Tag.Key -eq 'FixedTime' })[0]
  $fixedSwitch = @(All $main | Where-Object { $_ -is [Windows.Forms.CheckBox] -and $_.Text -eq 'Fixed time of day' })[0]
  Check ($fixedCombo -ne $null -and $fixedSwitch -ne $null -and $fixedCombo.Items.Count -eq 24 -and -not $fixedCombo.Enabled) "Fixed time of day: switch plus a list of 24 hours, the list off while the switch is off ($($fixedCombo.Text))"
  $fixedSwitch.Checked = $true
  Check ($fixedCombo.Enabled -and $fixedCombo.Text -eq '12:00') "switching Fixed time of day on enables the hour list ($($fixedCombo.Text))"
  # The fixes' one switch, in the group Bugs.
  $fixesAll = @(All $main | Where-Object { $_ -is [Windows.Forms.CheckBox] -and $_.Text -eq 'S.C.R.E.W. Bugs' })[0]
  Check ($fixesAll -ne $null -and (GroupOf $fixesAll).Text -eq 'Bugs' -and $fixesAll.Font.Bold) 'the group Bugs has the bold switch S.C.R.E.W. Bugs' 
  # Cheat > Loot's Select all above switched Fully stocked wrecks on and off: it requires the
  # wreck fix, which brought all fixes, and they stay on.
  Check ($fixesAll -ne $null -and $fixesAll.CheckState -eq 'Checked') 'a required fix brought all fixes on'
  $onClick.Invoke($fixesAll, @([EventArgs]::Empty)) | Out-Null
  Check ($fixesAll.CheckState -eq 'Unchecked') 'S.C.R.E.W. Bugs switches all fixes off'
  $onClick.Invoke($fixesAll, @([EventArgs]::Empty)) | Out-Null
  Check ($fixesAll.CheckState -eq 'Checked') 'a second click switches all fixes on'
  $onClick.Invoke($fixesAll, @([EventArgs]::Empty)) | Out-Null
  # Fully stocked wrecks requires the wreck fix, and so all fixes.
  $wrecks = @($modChecks | Where-Object { $_.Tag.Key -eq 'WreckParts' })[0]
  $wrecks.Checked = $true
  Check ($fixesAll.CheckState -eq 'Checked') 'Fully stocked wrecks switches all fixes on'
  $onClick.Invoke($fixesAll, @([EventArgs]::Empty)) | Out-Null
  Check ($fixesAll.CheckState -eq 'Checked') 'while Fully stocked wrecks is on the fixes stay on'
  $wrecks.Checked = $false
  $onClick.Invoke($fixesAll, @([EventArgs]::Empty)) | Out-Null
  Check ($fixesAll.CheckState -eq 'Unchecked') 'without Fully stocked wrecks the fixes can be switched off again'
  $reset = @(All $main | Where-Object { $_ -is [Windows.Forms.Button] -and $_.AccessibleName -eq 'Reset story' })
  Check ($reset.Count -eq 1 -and $reset[0].Parent.Parent.Parent.Text -eq 'One time actions') 'Cheat has a Reset story button in the group One time actions'
  $port = @(All $main | Where-Object { $_ -is [Windows.Forms.Button] -and $_.AccessibleName -eq 'Port to city' })
  $towns = @(All $main | Where-Object { $_ -is [Windows.Forms.ComboBox] -and $_.AccessibleName -eq 'Town' })
  Check ($port.Count -eq 1 -and $port[0].Parent.Parent.Parent.Text -eq 'One time actions') 'Cheat has a Port to city button in the group One time actions'
  Check ($towns.Count -eq 1 -and $towns[0].Items.Count -eq 7 -and $towns[0].Text -eq 'Berlin (home)' -and $towns[0].Parent -eq $port[0].Parent) "Port to city has a list of home and the six towns next to it ($($towns[0].Text))"
  $helps = @(All $main | Where-Object { $_ -is [Windows.Forms.Button] -and ($_.AccessibleName -eq 'Help for Reset story' -or $_.AccessibleName -eq 'Help for Port to city') })
  Check ($helps.Count -eq 2) 'Reset story and Port to city each have a "?"'
  $noWear[1].Checked = $true   # one selected for the picture
  $tabControl = @(All $main | Where-Object { $_ -is [Windows.Forms.TabControl] })[0]
  Check ($tabControl.TabPages[0].Text -eq 'Game' -and $tabControl.TabPages[1].Text -eq 'Mod') "the first tabs are Game and Mod ($($tabControl.TabPages[0].Text), $($tabControl.TabPages[1].Text))"
  $gameTitles = @(All $tabControl.TabPages[0] | Where-Object { $_ -is [Windows.Forms.Label] } | ForEach-Object { $_.Text })
  $modTitles = @(All $tabControl.TabPages[1] | Where-Object { $_ -is [Windows.Forms.Label] } | ForEach-Object { $_.Text })
  Check (($gameTitles -contains 'Save folder') -and ($gameTitles -contains 'Game file') -and -not ($gameTitles -contains 'Mods active')) 'the tab Game holds the game and the save'
  Check (($modTitles -contains 'Mod file') -and ($modTitles -contains 'Backup') -and ($modTitles -contains 'Mods active') -and -not ($modTitles -contains 'Save folder')) 'the tab Mod holds the mod file, the backup, the settings, and Mods active'
  # The save editor on a synthetic save folder (never the user's save).
  $saveDir = Join-Path $work 'save'
  New-Item -ItemType Directory -Force $saveDir | Out-Null
  $rec = [NorasJalopyMods.Core.Es2Record]
  [IO.File]::WriteAllBytes((Join-Path $saveDir 'moneyAmount'), $rec::Create('', [int]923).ToBytes())
  [IO.File]::WriteAllBytes((Join-Path $saveDir 'carEngineCondition'), $rec::Create('', [single]2.5).ToBytes())
  [IO.File]::WriteAllBytes((Join-Path $saveDir 'routeLevel'), $rec::Create('', [int]3).ToBytes())
  [IO.File]::WriteAllBytes((Join-Path $saveDir 'norasMoneyInCents'), $rec::Create('', [int]92345).ToBytes())
  $saveBackups = Join-Path $work 'save-backups'
  $editorArgs = New-Object object[] 5
  $editorArgs[0] = $saveDir; $editorArgs[1] = $saveBackups; $editorArgs[2] = $null; $editorArgs[3] = $true; $editorArgs[4] = [Func[bool]]{ $false }
  $editor = New-Internal 'NorasJalopyMods.App.SaveEditorForm' $editorArgs
  $editorTabs = @(All $editor | Where-Object { $_ -is [Windows.Forms.TabControl] })[0]
  Check ($editorTabs.TabPages.Count -eq 2 -and $editorTabs.TabPages[0].Text -eq 'Original values' -and $editorTabs.TabPages[1].Text -eq 'Mod values') 'the save editor has the tabs Original values and Mod values'
  Check (@(All $editor | Where-Object { $_ -is [Windows.Forms.Label] -and $_.Text -like '*unlock achievements*' }).Count -eq 1) 'the save editor warns about broken saves and achievements'
  $numbers = @(All $editorTabs.TabPages[0] | Where-Object { $_ -is [Windows.Forms.NumericUpDown] })
  $money = @($numbers | Where-Object { $_.Value -eq 923 })
  Check ($money.Count -eq 1) 'the money is an editable number'
  Check (@(All $editorTabs.TabPages[0] | Where-Object { $_ -is [Windows.Forms.Label] -and $_.Text -eq 'Letenye' }).Count -eq 1) 'the route position is shown read only by its town before the tutorial'
  Check (@(All $editorTabs.TabPages[0] | Where-Object { $_ -is [Windows.Forms.ComboBox] }).Count -eq 0 -and @(All $editorTabs.TabPages[0] | Where-Object { $_ -is [Windows.Forms.Label] -and $_.Text -eq 'Roof rack: fitted' }).Count -eq 1) 'without the game data the extras are listed but the car is not changed'
  $cents = @(All $editorTabs.TabPages[1] | Where-Object { $_ -is [Windows.Forms.NumericUpDown] })
  Check ($cents.Count -eq 1 -and $cents[0].Value -eq 45) "the cents of Money with cents are on the tab Mod values ($($cents[0].Value))"
  # The part lists' tier headings: not chosen by a click, stepped over by the arrow keys.
  $tiers = New-Internal 'NorasJalopyMods.App.HeadingComboBox' @()
  $tierForm = New-Object Windows.Forms.Form; $tierForm.Controls.Add($tiers)
  $tiers.AddEntry('None (0)'); $tiers.AddHeading('Tier 1'); $tiers.AddEntry('Stock (1)'); $tiers.AddHeading('Tier 2'); $tiers.AddEntry('Naked (8)')
  $tierChanges = New-Object Collections.ArrayList
  $tiers.SelectedIndex = 2
  $tiers.add_SelectedIndexChanged({ [void]$tierChanges.Add($tiers.SelectedIndex) })
  $tiers.SelectedIndex = 3
  Check ($tiers.SelectedIndex -eq 2 -and $tierChanges.Count -eq 0) "a click on a tier heading keeps the part ($($tiers.SelectedIndex))"
  $keyDown = $tiers.GetType().GetMethod('OnKeyDown', [Reflection.BindingFlags]'NonPublic,Instance')
  $keyDown.Invoke($tiers, [object[]]@([Windows.Forms.KeyEventArgs]::new([Windows.Forms.Keys]::Down))) | Out-Null
  $tiers.SelectedIndex = 3
  Check ($tiers.SelectedIndex -eq 4 -and ($tierChanges -join ',') -eq '4') "the arrow key steps over a tier heading ($($tiers.SelectedIndex), $($tierChanges -join ','))"
  $keyDown.Invoke($tiers, [object[]]@([Windows.Forms.KeyEventArgs]::new([Windows.Forms.Keys]::Up))) | Out-Null
  $tiers.SelectedIndex = 3
  Check ($tiers.SelectedIndex -eq 2) "the arrow key steps back over a tier heading ($($tiers.SelectedIndex))"
  $tierForm.Dispose()
  $saveChanges = @(All $editor | Where-Object { $_ -is [Windows.Forms.Button] -and $_.Text -like 'Save changes*' })[0]
  Check (-not $saveChanges.Enabled) 'Save changes is off without a change'
  # A button clicks only on a shown form; shown off the screen.
  $editor.StartPosition = 'Manual'; $editor.Location = New-Object Drawing.Point -5000, -5000; $editor.ShowInTaskbar = $false
  $editor.Show(); [Windows.Forms.Application]::DoEvents()
  $money[0].Value = 5000
  # The money keeps its cents, so the value of Money with cents changes with it: two values.
  Check ($saveChanges.Enabled -and $saveChanges.Text -eq 'Save changes (2)') "a change enables Save changes and counts the values it changes ($($saveChanges.Text))"
  $saveChanges.PerformClick()
  $written = [NorasJalopyMods.Core.Es2File]::Parse([IO.File]::ReadAllBytes((Join-Path $saveDir 'moneyAmount'))).Records[0].AsInt()
  $centsNow = [NorasJalopyMods.Core.Es2File]::Parse([IO.File]::ReadAllBytes((Join-Path $saveDir 'norasMoneyInCents'))).Records[0].AsInt()
  Check ($written -eq 5000 -and $centsNow -eq 500045) "Save changes writes the money and keeps its cents ($written, $centsNow)"
  Check ([NorasJalopyMods.Core.SaveBackup]::List($saveBackups).Count -eq 2) 'Save changes made a backup first (and the permanent first one)'
  $editor.Hide()
  Check ($main.Text -match '^Noras Jalopy Mods v\d+\.\d+') "title: $($main.Text)"
  if ($PictureDir) {
    New-Item -ItemType Directory -Force $PictureDir | Out-Null
    $tabs = @(All $main | Where-Object { $_ -is [Windows.Forms.TabControl] })[0]
    # Shown off the screen: a hidden form draws no child controls.
    foreach ($form in @($main, $pathForm)) {
      $form.StartPosition = 'Manual'; $form.Location = New-Object Drawing.Point -5000, -5000; $form.ShowInTaskbar = $false
      $form.Show(); [Windows.Forms.Application]::DoEvents()
    }
    for ($i = 0; $i -lt $tabs.TabPages.Count; $i++) {
      $tabs.SelectedIndex = $i
      [Windows.Forms.Application]::DoEvents()
      $bmp = New-Object Drawing.Bitmap $main.Width, $main.Height
      $main.DrawToBitmap($bmp, (New-Object Drawing.Rectangle 0, 0, $main.Width, $main.Height))
      $bmp.Save((Join-Path $PictureDir "main-tab$i.png"))
      $bmp.Dispose()
      # A tab longer than the window gets a second picture scrolled to its end.
      $flow = @($tabs.TabPages[$i].Controls | Where-Object { $_ -is [Windows.Forms.FlowLayoutPanel] })
      if ($flow.Count -gt 0 -and $flow[0].VerticalScroll.Visible) {
        $flow[0].AutoScrollPosition = New-Object Drawing.Point 0, $flow[0].DisplayRectangle.Height
        [Windows.Forms.Application]::DoEvents()
        $bmp = New-Object Drawing.Bitmap $main.Width, $main.Height
        $main.DrawToBitmap($bmp, (New-Object Drawing.Rectangle 0, 0, $main.Width, $main.Height))
        $bmp.Save((Join-Path $PictureDir "main-tab$i-end.png"))
        $bmp.Dispose()
      }
    }
    $editor.StartPosition = 'Manual'; $editor.Location = New-Object Drawing.Point -5000, -5000; $editor.ShowInTaskbar = $false
    $editor.Show(); [Windows.Forms.Application]::DoEvents()
    for ($i = 0; $i -lt $editorTabs.TabPages.Count; $i++) {
      $editorTabs.SelectedIndex = $i
      [Windows.Forms.Application]::DoEvents()
      $bmp = New-Object Drawing.Bitmap $editor.Width, $editor.Height
      $editor.DrawToBitmap($bmp, (New-Object Drawing.Rectangle 0, 0, $editor.Width, $editor.Height))
      $bmp.Save((Join-Path $PictureDir "save-editor-tab$i.png"))
      $bmp.Dispose()
    }
    $editor.Hide()
    $bugDialog.Show(); [Windows.Forms.Application]::DoEvents()
    $bmp = New-Object Drawing.Bitmap $bugDialog.Width, $bugDialog.Height
    $bugDialog.DrawToBitmap($bmp, (New-Object Drawing.Rectangle 0, 0, $bugDialog.Width, $bugDialog.Height))
    $bmp.Save((Join-Path $PictureDir 'bug-list.png'))
    $bmp.Dispose()
    $bugDialog.Hide()
    $bmp = New-Object Drawing.Bitmap $pathForm.Width, $pathForm.Height
    $pathForm.DrawToBitmap($bmp, (New-Object Drawing.Rectangle 0, 0, $pathForm.Width, $pathForm.Height))
    $bmp.Save((Join-Path $PictureDir 'game-path.png'))
    $bmp.Dispose()
    Write-Output "pictures in $PictureDir"
  }
  $bugDialog.Dispose(); $main.Close(); $pathForm.Close(); $main.Dispose(); $pathForm.Dispose()
} finally {
  Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}
if ($failures) { Write-Output "$failures failure(s)"; exit 1 }
Write-Output 'all checks passed'
