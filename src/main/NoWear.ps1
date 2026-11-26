$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$original = '806b95c905b517ceb7c82adc18e4e46f051c51afc55fa20b244350637a67ec9f'
$patched = '97b589e88922382f5524716c93ea2a4329f9bba02a714de7758e5a97812edbe2'
$edits = @(
  ,@(57737,89,38) # condition
  ,@(57966,89,38) # condition
  ,@(58195,89,38) # condition
  ,@(58424,89,38) # condition
  ,@(58647,89,38) # condition
  ,@(58870,89,38) # condition
  ,@(59068,89,38) # condition
  ,@(59513,89,38) # charge
  ,@(75523,89,38) # charge
  ,@(75813,89,38) # charge
  ,@(76126,89,38) # charge
  ,@(76416,89,38) # charge
  ,@(135390,89,38) # currentWaterCharges
  ,@(140564,89,38) # condition
  ,@(140780,89,38) # condition
  ,@(140996,89,38) # condition
  ,@(141212,89,38) # condition
  ,@(307057,89,38) # currentWaterCharges
  ,@(310423,89,38) # currentFuelAmount
  ,@(310555,89,38) # condition
  ,@(311307,89,38) # condition
  ,@(312085,89,38) # condition
  ,@(314058,89,38) # condition
  ,@(314124,89,38) # condition
  ,@(314145,89,38) # condition
  ,@(314997,89,38) # condition
  ,@(315063,89,38) # condition
  ,@(315084,89,38) # condition
  ,@(315930,89,38) # condition
  ,@(315989,89,38) # condition
  ,@(316019,89,38) # condition
  ,@(316527,89,38) # condition
  ,@(316585,89,38) # condition
  ,@(316615,89,38) # condition
  ,@(316703,89,38) # condition
  ,@(316773,89,38) # condition
  ,@(316831,89,38) # condition
  ,@(316915,89,38) # condition
  ,@(318275,89,38) # condition
  ,@(1412470,89,38) # charge
  ,@(1413009,89,38) # charge
  ,@(1413465,89,38) # charge
  ,@(1413922,89,38) # charge
  ,@(1414235,89,38) # charge
  ,@(1416319,89,38) # currentFuelAmount
  ,@(1686059,89,38) # currentFuelAmount
  ,@(1686880,89,38) # currentFuelAmount
  ,@(1687094,88,38) # currentFuelAmount
  ,@(1702440,89,38) # condition
  ,@(1702616,89,38) # condition
  ,@(1702792,89,38) # condition
  ,@(1702967,89,38) # condition
  ,@(1703143,89,38) # condition
  ,@(1703319,89,38) # condition
  ,@(1704044,89,38) # condition
  ,@(1704220,89,38) # condition
  ,@(1704396,89,38) # condition
  ,@(1704571,89,38) # condition
  ,@(1704747,89,38) # condition
  ,@(1704923,89,38) # condition
  ,@(1705957,89,38) # condition
  ,@(1706133,89,38) # condition
  ,@(1706309,89,38) # condition
  ,@(1706484,89,38) # condition
  ,@(1706660,89,38) # condition
  ,@(1706836,89,38) # condition
  ,@(1707561,89,38) # condition
  ,@(1707737,89,38) # condition
  ,@(1707913,89,38) # condition
  ,@(1708088,89,38) # condition
  ,@(1708264,89,38) # condition
  ,@(1708440,89,38) # condition
  ,@(1288337,89,38) # fuelMix
  ,@(1288099,89,38) # fuelTillOilDown
  ,@(427745,89,38) # fuelMix
  ,@(427587,89,38) # fuelTillOilDown
  ,@(428501,89,38) # fuelMix
  ,@(428343,89,38) # fuelTillOilDown
  ,@(429781,89,38) # fuelMix
  ,@(429623,89,38) # fuelTillOilDown
)
function Hash([string]$p) { (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant() }
function Say($s) { [void][System.Windows.Forms.MessageBox]::Show($s,'Jalopy 1.0 - No Wear') }
try {
 if (Get-Process -Name Jalopy -ErrorAction SilentlyContinue) { throw 'Bitte Jalopy zuerst beenden.' }
 $dlg = New-Object System.Windows.Forms.OpenFileDialog
 $dlg.Title = 'Assembly-UnityScript.dll im Jalopy_Data\Managed-Ordner auswaehlen'
 $dlg.Filter = 'Jalopy DLL|Assembly-UnityScript.dll'
 $candidate = Join-Path ${env:ProgramFiles(x86)} 'Steam\steamapps\common\Jalopy\Jalopy_Data\Managed'
 if (Test-Path $candidate) { $dlg.InitialDirectory = $candidate }
 if ($dlg.ShowDialog() -ne 'OK') { exit }
 $file = $dlg.FileName
 $backup = $file + '.nowear-original'
 $h = Hash $file
 if ($h -ne $original -and $h -ne $patched) { throw 'Unbekannte DLL-Version. Keine Aenderung vorgenommen.' }
 $enabled = $h -eq $patched
 $state = if ($enabled) { 'AN' } else { 'AUS' }
 $action = if ($enabled) { 'AUSSCHALTEN' } else { 'EINSCHALTEN' }
 if ([System.Windows.Forms.MessageBox]::Show("Status: $state`n`nMod $action ?",'Jalopy 1.0 - No Wear','YesNo','Question') -ne 'Yes') { exit }
 if (Test-Path $backup) { if ((Hash $backup) -ne $original) { throw 'Sicherung hat falschen Hash.' } }
 elseif (-not $enabled) { [System.IO.File]::Copy($file,$backup,$false) }
 $bytes = [System.IO.File]::ReadAllBytes($file)
 foreach ($e in $edits) {
   $p = [int]$e[0]; $old = [byte]$e[1]; $new = [byte]$e[2]
   if ($enabled) { $t=$old; $old=$new; $new=$t }
   if ($bytes[$p] -ne $old) { throw 'Byte-Pruefung fehlgeschlagen.' }
   $bytes[$p]=$new
 }
 $tmp = $file + '.nowear-tmp-' + [Guid]::NewGuid().ToString('N')
 try {
   [System.IO.File]::WriteAllBytes($tmp,$bytes)
   $expected = if ($enabled) { $original } else { $patched }
   if ((Hash $tmp) -ne $expected) { throw 'Ergebnispruefung fehlgeschlagen.' }
   $swapBackup = $tmp + '.previous'
   [System.IO.File]::Replace($tmp,$file,$swapBackup)
   if ((Hash $file) -ne $expected) { throw ('Dateipruefung fehlgeschlagen. Vorherige DLL: ' + $swapBackup) }
   Remove-Item -LiteralPath $swapBackup -ErrorAction SilentlyContinue
 } finally { if (Test-Path $tmp) { Remove-Item -LiteralPath $tmp } }
 if ((Hash $file) -ne $expected) { throw 'Dateipruefung nach Austausch fehlgeschlagen.' }
 if ($enabled) { Say 'Mod AUS. Original exakt wiederhergestellt.' } else { Say 'Mod AN. Viel Erfolg bei der Fahrt!' }
} catch { Say ('Fehler: ' + $_.Exception.Message); exit 1 }
