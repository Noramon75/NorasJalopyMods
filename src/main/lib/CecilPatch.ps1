# Shared helpers for the patches that rewrite Assembly-UnityScript.dll with Mono.Cecil.
# Dot-sourced by Mod.ps1; no user interface.

function Get-FileSha256([string]$p) { (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant() }

function Import-Cecil([string]$CecilPath) {
  if (-not ('Mono.Cecil.ModuleDefinition' -as [type])) {
    # Loading from bytes avoids the load refusal for files from network paths or with a
    # download mark (Zone.Identifier), which Add-Type -Path would hit.
    [void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes($CecilPath))
  }
}

# Reads $InputPath, lets $Modify change the main module, and writes the result to $OutputPath.
# References are resolved from the input's folder.
function Invoke-CecilRewrite([string]$InputPath, [string]$OutputPath, [string]$CecilPath, [scriptblock]$Modify) {
  Import-Cecil $CecilPath
  $resolver = New-Object Mono.Cecil.DefaultAssemblyResolver
  $resolver.AddSearchDirectory([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($InputPath)))
  $rp = New-Object Mono.Cecil.ReaderParameters
  $rp.AssemblyResolver = $resolver
  $rp.InMemory = $true
  $asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($InputPath, $rp)
  try {
    & $Modify $asm.MainModule
    $asm.Write($OutputPath)
  } finally { $asm.Dispose() }
}

# Finds a method reference the module already uses, so that injected code calls the game's own
# mscorlib and UnityEngine versions instead of importing the host's.
function Find-MethodReference($module, [string]$FullName) {
  if ($script:CecilRefModule -ne $module) {
    # One pass over all method bodies (nested coroutine types included), cached per module.
    $script:CecilRefModule = $module
    $script:CecilRefs = @{}
    foreach ($t in $module.GetTypes()) {
      foreach ($m in $t.Methods) {
        if (-not $m.HasBody) { continue }
        foreach ($ins in $m.Body.Instructions) {
          $op = $ins.Operand
          if ($op -is [Mono.Cecil.MethodReference] -and -not $script:CecilRefs.ContainsKey($op.FullName)) { $script:CecilRefs[$op.FullName] = $op }
        }
      }
    }
  }
  if ($script:CecilRefs.ContainsKey($FullName)) { return $script:CecilRefs[$FullName] }
  throw "Method reference not found: $FullName"
}

# Replaces $File by the temporary file $Tmp after checking its hash; File.Replace keeps a
# swap backup that is deleted only after the result hash is confirmed.
function Install-CheckedFile([string]$File, [string]$Tmp, [string]$Expected) {
  try {
    if ((Get-FileSha256 $Tmp) -ne $Expected) { throw 'Check of the new DLL failed.' }
    $swapBackup = $Tmp + '.previous'
    [System.IO.File]::Replace($Tmp, $File, $swapBackup)
    if ((Get-FileSha256 $File) -ne $Expected) { throw ('Check after replacing the DLL failed. Previous DLL: ' + $swapBackup) }
    Remove-Item -LiteralPath $swapBackup -ErrorAction SilentlyContinue
  } finally { if (Test-Path $Tmp) { Remove-Item -LiteralPath $Tmp } }
}
