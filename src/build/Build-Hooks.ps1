# Compiles the C# hook sources (src\hooks\*.cs) into src\main\lib\JalopyMod.Hooks.dll with the
# .NET Framework 3.5 C# compiler (C# 3, CLR 2.0, the runtime of Unity 4). The game assemblies
# are only referenced; the patcher merges the hook types into Assembly-UnityScript.dll.
#   -ManagedDir  folder with UnityEngine.dll, Assembly-CSharp-firstpass.dll (NGUI), and the ORIGINAL
#                Assembly-UnityScript.dll (game 1.0)
param([Parameter(Mandatory)] [string]$ManagedDir)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$csc = Join-Path $env:windir 'Microsoft.NET\Framework\v3.5\csc.exe'
if (-not (Test-Path $csc)) { throw "C# 3 compiler not found: $csc (Windows feature .NET Framework 3.5)" }
$sources = @(Get-ChildItem (Join-Path $root 'src\hooks') -Filter *.cs | Sort-Object Name | ForEach-Object FullName)
$out = Join-Path $root 'src\main\lib\JalopyMod.Hooks.dll'
# The compiler runs on a local copy: it cannot read sources or references from \\wsl.localhost.
$work = Join-Path ([IO.Path]::GetTempPath()) ('jalopymod-hooks-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $work | Out-Null
try {
  foreach ($f in 'UnityEngine.dll', 'Assembly-UnityScript.dll', 'Assembly-CSharp-firstpass.dll') { Copy-Item (Join-Path $ManagedDir $f) $work }
  $local = @(); foreach ($s in $sources) { $t = Join-Path $work (Split-Path $s -Leaf); Copy-Item $s $t; $local += $t }
  $target = Join-Path $work 'JalopyMod.Hooks.dll'
  & $csc /nologo /target:library /optimize+ /warnaserror+ "/out:$target" "/reference:$(Join-Path $work 'UnityEngine.dll')" "/reference:$(Join-Path $work 'Assembly-UnityScript.dll')" "/reference:$(Join-Path $work 'Assembly-CSharp-firstpass.dll')" $local
  if ($LASTEXITCODE -ne 0) { throw "csc failed with exit code $LASTEXITCODE" }
  Copy-Item $target $out -Force
  Write-Host "Built $out"
} finally { Remove-Item -Recurse -Force $work }
