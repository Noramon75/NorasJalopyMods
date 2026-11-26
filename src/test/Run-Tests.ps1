# Gate: static checks always; with local copies of the game files also the hook build and the
# full patcher test (Test-JalopyMod.ps1).
#   -ManagedDir  copy of Jalopy_Data\Managed with the ORIGINAL Assembly-UnityScript.dll (game 1.0)
#   -NoWearDll   Assembly-UnityScript.dll patched by the old No Wear byte patcher
# Both default to the environment variables JALOPYMOD_MANAGED and JALOPYMOD_NOWEAR.
param([string]$ManagedDir = $env:JALOPYMOD_MANAGED, [string]$NoWearDll = $env:JALOPYMOD_NOWEAR)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$failures = 0
function Check([bool]$ok, [string]$what) {
  if ($ok) { Write-Host "ok   $what" } else { Write-Host "FAIL $what"; $script:failures++ }
}

# Every PowerShell file parses and starts with a UTF-8 BOM (Windows PowerShell 5.1 reads files
# without BOM as ANSI).
foreach ($f in Get-ChildItem (Join-Path $root 'src') -Recurse -Include *.ps1, *.psm1, *.psd1) {
  $errors = $null
  [void][System.Management.Automation.Language.Parser]::ParseFile($f.FullName, [ref]$null, [ref]$errors)
  $rel = $f.FullName.Substring($root.Length + 1)
  Check (-not $errors) "parses: $rel"
  $head = [IO.File]::ReadAllBytes($f.FullName) | Select-Object -First 3
  Check ($head.Count -eq 3 -and $head[0] -eq 0xEF -and $head[1] -eq 0xBB -and $head[2] -eq 0xBF) "UTF-8 BOM: $rel"
}

# Hook sources avoid constructs the merge cannot copy (see docs/patcher.md).
foreach ($f in Get-ChildItem (Join-Path $root 'src\hooks') -Filter *.cs) {
  $code = Get-Content -LiteralPath $f.FullName -Raw
  Check ($code -notmatch 'new\s+(int|float|long|short|byte|double|bool)\s*\[\s*\]\s*\{') "no numeric array initializer: $($f.Name)"
  Check ($code -notmatch '=>|\byield\b|\bdelegate\s*\(') "no lambdas, iterators, anonymous methods: $($f.Name)"
}

# The package contents exist (Build-Package.ps1 uses the same list).
. (Join-Path $root 'src\build\Package.ps1')
foreach ($e in (Get-PackageFiles $root)) {
  if ($e.Source -like '*Mono.Cecil.dll' -or $e.Source -like '*JalopyMod.Hooks.dll') { continue }  # not tracked
  Check (Test-Path -LiteralPath $e.Source) "package source exists: $($e.Target)"
}

if ($ManagedDir -and $NoWearDll) {
  & (Join-Path $root 'src\build\Build-Hooks.ps1') -ManagedDir $ManagedDir
  $cecil = Join-Path $root 'src\main\lib\Mono.Cecil.dll'
  & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-JalopyMod.ps1') -ManagedDir $ManagedDir -NoWearDll $NoWearDll -CecilPath $cecil
  Check ($LASTEXITCODE -eq 0) 'Test-JalopyMod.ps1'
} else {
  Write-Host 'skip Test-JalopyMod.ps1 (no -ManagedDir/-NoWearDll or JALOPYMOD_MANAGED/JALOPYMOD_NOWEAR)'
}

if ($failures) { Write-Host "$failures failure(s)"; exit 1 }
Write-Host 'gate passed'
