$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'lib\Mod.ps1')
$cecil = Join-Path $PSScriptRoot 'lib\Mono.Cecil.dll'
$version = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'VERSION') -Raw).Trim()
$Host.UI.RawUI.WindowTitle = "Jalopy 1.0 mod patcher $version"

function Write-Error2([string]$Message) { Write-Host $Message -ForegroundColor Red }
function Wait-Key([string]$Message = 'Press any key to continue.') {
  Write-Host $Message
  [void][Console]::ReadKey($true)
}

# Remembered path, else the Steam libraries, else ask once for the DLL.
function Get-DllPath {
  $dll = Read-ModDllSetting
  if ($dll -and (Test-Path -LiteralPath $dll)) { return $dll }
  $dll = Find-JalopyDll
  if (-not $dll) {
    Add-Type -AssemblyName System.Windows.Forms
    $dlg = New-Object System.Windows.Forms.OpenFileDialog
    $dlg.Title = 'Select Assembly-UnityScript.dll in Jalopy_Data\Managed'
    $dlg.Filter = 'Jalopy DLL|Assembly-UnityScript.dll'
    if ($dlg.ShowDialog() -ne 'OK') { return $null }
    $dll = $dlg.FileName
  }
  Save-ModDllSetting $dll
  return $dll
}

try {
  if (-not (Test-Path -LiteralPath $cecil)) { throw 'lib\Mono.Cecil.dll is missing.' }
  if (-not (Test-Path -LiteralPath $ModHooksPath)) { throw 'lib\JalopyMod.Hooks.dll is missing.' }
  $dll = Get-DllPath
  if (-not $dll) { exit }
  $groups = @($ModGroups.Keys)
  $notes = @{ OpenDoors = 'Doors of buildings without an interior can lead into unbuilt parts of the world.' }
  $menu = $null  # $null = main menu, otherwise the name of a layer
  while ($true) {
    Clear-Host
    Write-Host "Jalopy 1.0 mod patcher $version"
    Write-Host "DLL: $dll"
    Write-Host ''
    $status = $null
    try { $status = Get-ModStatus $dll $cecil } catch { Write-Error2 ('Status unknown: ' + $_.Exception.Message); Write-Host '' }
    function Write-State([string]$Feature) {
      if ($null -eq $status) { Write-Host '[ ? ]' }
      elseif ($status[$Feature]) { Write-Host '[ON ]' -ForegroundColor Green }
      else { Write-Host '[OFF]' -ForegroundColor DarkGray }
    }
    if ($null -eq $menu) {
      for ($i = 0; $i -lt $groups.Count; $i++) {
        Write-Host ("  {0}  {1}" -f ($i + 1), $groups[$i])
        foreach ($f in $ModGroups[$groups[$i]]) {
          Write-Host ("       {0,-15}" -f $ModFeatureNames[$f]) -NoNewline
          Write-State $f
        }
      }
      Write-Host '  0  Exit'
      $choices = $groups.Count
    } else {
      Write-Host $menu
      $items = @($ModGroups[$menu])
      for ($i = 0; $i -lt $items.Count; $i++) {
        Write-Host ("  {0}  {1,-15}" -f ($i + 1), $ModFeatureNames[$items[$i]]) -NoNewline
        Write-State $items[$i]
      }
      Write-Host '  0  Back'
      foreach ($f in $items) { if ($notes[$f]) { Write-Host ''; Write-Host ("{0}: {1}" -f $ModFeatureNames[$f], $notes[$f]) -ForegroundColor Yellow } }
      $choices = $items.Count
    }
    Write-Host ''
    if ($status -and -not $status.Known) {
      Write-Host 'Note: this DLL is not a build of this patcher. Switching rebuilds it from the original.' -ForegroundColor Yellow
      Write-Host ''
    }
    Write-Host ("Choose 1-{0}, 0 to {1}: " -f $choices, $(if ($null -eq $menu) { 'exit' } else { 'go back' })) -NoNewline
    $key = "$([Console]::ReadKey($true).KeyChar)"
    Write-Host $key
    if ($key -eq '0') { if ($null -eq $menu) { break }; $menu = $null; continue }
    if ($key -notmatch '^[1-9]$' -or [int]$key -gt $choices) { continue }
    if ($null -eq $menu) { $menu = $groups[[int]$key - 1]; continue }
    $feature = $items[[int]$key - 1]
    try {
      if (Get-Process -Name Jalopy -ErrorAction SilentlyContinue) { throw 'Please quit Jalopy first.' }
      $selected = @($ModFeatures | Where-Object { $status -and $status[$_] })
      if ($selected -contains $feature) { $selected = @($selected | Where-Object { $_ -ne $feature }) }
      else { $selected += $feature }
      Write-Host 'Building...'
      Install-Mod $dll $selected $cecil
    } catch {
      Write-Error2 ('Error: ' + $_.Exception.Message)
      Wait-Key
    }
  }
} catch {
  Write-Error2 ('Error: ' + $_.Exception.Message)
  Wait-Key 'Press any key to close.'
  exit 1
}
