$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'lib\Mod.ps1')
$cecil = Join-Path $PSScriptRoot 'lib\Mono.Cecil.dll'
$Host.UI.RawUI.WindowTitle = 'Jalopy 1.0 mod patcher'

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
  $dll = Get-DllPath
  if (-not $dll) { exit }
  while ($true) {
    Clear-Host
    Write-Host 'Jalopy 1.0 mod patcher'
    Write-Host "DLL: $dll"
    Write-Host ''
    $status = $null
    try { $status = Get-ModStatus $dll $cecil } catch { Write-Error2 ('Status unknown: ' + $_.Exception.Message); Write-Host '' }
    $i = 1
    foreach ($f in $ModFeatures) {
      Write-Host ("  {0}  {1,-15}" -f $i, $ModFeatureNames[$f]) -NoNewline
      if ($null -eq $status) { Write-Host '[ ? ]' }
      elseif ($status[$f]) { Write-Host '[ON ]' -ForegroundColor Green }
      else { Write-Host '[OFF]' -ForegroundColor DarkGray }
      $i++
    }
    Write-Host '  0  Exit'
    Write-Host ''
    if ($status -and -not $status.Known) {
      Write-Host 'Note: this DLL is not a build of this patcher. Switching rebuilds it from the original.' -ForegroundColor Yellow
      Write-Host ''
    }
    Write-Host 'Choose 1-3 to switch, 0 to exit: ' -NoNewline
    $key = [Console]::ReadKey($true).KeyChar
    Write-Host $key
    if ("$key" -eq '0') { break }
    if ("$key" -notmatch '^[1-3]$') { continue }
    $feature = $ModFeatures[[int]"$key" - 1]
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
