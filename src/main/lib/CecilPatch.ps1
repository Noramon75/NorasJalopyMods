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

# Copies the given types of the compiled hook assembly (src\hooks, JalopyMod.Hooks.dll) into
# $module. References to Assembly-UnityScript map to the module's own definitions, references
# to the copied types to the copies, all others are imported (they resolve to the module's
# existing UnityEngine and mscorlib references). Unsupported: nested types, generic
# parameters, generic methods, function pointers. Returns the copied TypeDefinitions by name.
function Copy-HookTypes($module, [string]$HooksPath, [string[]]$TypeNames) {
  $rp = New-Object Mono.Cecil.ReaderParameters
  $rp.InMemory = $true
  $src = [Mono.Cecil.ModuleDefinition]::ReadModule($HooksPath, $rp)
  $gameScope = $module.Assembly.Name.Name
  $types = @{}; $fields = @{}; $methods = @{}
  $op = [Mono.Cecil.Cil.OpCodes]

  function Map-Type($t) {
    if ($null -eq $t) { return $null }
    if ($t -is [Mono.Cecil.ArrayType]) { return New-Object Mono.Cecil.ArrayType((Map-Type $t.ElementType), $t.Rank) }
    if ($t -is [Mono.Cecil.ByReferenceType]) { return New-Object Mono.Cecil.ByReferenceType((Map-Type $t.ElementType)) }
    if ($t -is [Mono.Cecil.GenericInstanceType]) {
      $g = New-Object Mono.Cecil.GenericInstanceType((Map-Type $t.ElementType))
      foreach ($a in $t.GenericArguments) { $g.GenericArguments.Add((Map-Type $a)) }
      return $g
    }
    if ($t -is [Mono.Cecil.GenericParameter]) { throw "Hooks: generic parameters are not supported ($($t.FullName))." }
    if ($types.ContainsKey($t.FullName)) { return $types[$t.FullName] }
    if ($t.Scope.Name -eq $gameScope) {
      $d = $module.GetType($t.FullName)
      if ($null -eq $d) { throw "Hooks: game type $($t.FullName) not found." }
      return $d
    }
    if ($t -is [Mono.Cecil.TypeDefinition] -and $t.Module -eq $src) { throw "Hooks: type $($t.FullName) is not in the copied set." }
    return $module.ImportReference($t)
  }
  function Same-Signature($a, $b) {
    if ($a.Parameters.Count -ne $b.Parameters.Count) { return $false }
    for ($i = 0; $i -lt $a.Parameters.Count; $i++) {
      if ($a.Parameters[$i].ParameterType.FullName -ne $b.Parameters[$i].ParameterType.FullName) { return $false }
    }
    return $true
  }
  function Map-Field($f) {
    if ($fields.ContainsKey($f.FullName)) { return $fields[$f.FullName] }
    $dt = Map-Type $f.DeclaringType
    if ($dt -is [Mono.Cecil.TypeDefinition] -and $dt.Module -eq $module) {
      $d = $dt.Fields | Where-Object { $_.Name -eq $f.Name }
      if ($null -eq $d) { throw "Hooks: field $($f.FullName) not found." }
      return $d
    }
    return $module.ImportReference($f)
  }
  function Map-Method($m) {
    if ($m -is [Mono.Cecil.GenericInstanceMethod]) { throw "Hooks: generic methods are not supported ($($m.FullName))." }
    if ($methods.ContainsKey($m.FullName)) { return $methods[$m.FullName] }
    $dt = Map-Type $m.DeclaringType
    if ($dt -is [Mono.Cecil.TypeDefinition] -and $dt.Module -eq $module) {
      $d = $dt.Methods | Where-Object { $_.Name -eq $m.Name -and (Same-Signature $_ $m) } | Select-Object -First 1
      if ($null -eq $d) { throw "Hooks: method $($m.FullName) not found." }
      return $d
    }
    return $module.ImportReference($m)
  }

  # Shells first, so that the copies can refer to each other.
  $pairs = @()
  foreach ($name in $TypeNames) {
    $st = $src.GetType($name)
    if ($null -eq $st) { throw "Hooks: type $name not found in $HooksPath." }
    if ($st.HasNestedTypes) { throw "Hooks: nested types are not supported ($name)." }
    if ($st.HasGenericParameters) { throw "Hooks: generic types are not supported ($name)." }
    if ($null -ne $module.GetType($name)) { throw "Hooks: $name is already in the DLL." }
    $nt = New-Object Mono.Cecil.TypeDefinition($st.Namespace, $st.Name, $st.Attributes)
    $module.Types.Add($nt)
    $types[$st.FullName] = $nt
    $pairs += , @($st, $nt)
  }
  foreach ($p in $pairs) {
    $st = $p[0]; $nt = $p[1]
    $nt.BaseType = Map-Type $st.BaseType
    foreach ($f in $st.Fields) {
      $nf = New-Object Mono.Cecil.FieldDefinition($f.Name, $f.Attributes, (Map-Type $f.FieldType))
      if ($f.HasConstant) { $nf.Constant = $f.Constant }
      $nt.Fields.Add($nf); $fields[$f.FullName] = $nf
    }
    foreach ($m in $st.Methods) {
      if ($m.HasGenericParameters) { throw "Hooks: generic methods are not supported ($($m.FullName))." }
      $nm = New-Object Mono.Cecil.MethodDefinition($m.Name, $m.Attributes, (Map-Type $m.ReturnType))
      $nm.ImplAttributes = $m.ImplAttributes
      foreach ($pa in $m.Parameters) { $nm.Parameters.Add((New-Object Mono.Cecil.ParameterDefinition($pa.Name, $pa.Attributes, (Map-Type $pa.ParameterType)))) }
      $nt.Methods.Add($nm); $methods[$m.FullName] = $nm
    }
  }
  # Bodies.
  foreach ($p in $pairs) {
    $st = $p[0]; $nt = $p[1]
    foreach ($m in $st.Methods) {
      if (-not $m.HasBody) { continue }
      $nm = $methods[$m.FullName]
      $body = $nm.Body
      $body.InitLocals = $m.Body.InitLocals
      foreach ($v in $m.Body.Variables) { $body.Variables.Add((New-Object Mono.Cecil.Cil.VariableDefinition((Map-Type $v.VariableType)))) }
      $il = $body.GetILProcessor()
      $copy = @{}
      $placeholder = $il.Create($op::Nop)
      foreach ($ins in $m.Body.Instructions) {
        $o = $ins.Operand
        if ($null -eq $o) { $c = $il.Create($ins.OpCode) }
        elseif ($o -is [Mono.Cecil.Cil.Instruction]) { $c = $il.Create($ins.OpCode, $placeholder) }
        elseif ($o -is [Mono.Cecil.Cil.Instruction[]]) { $c = $il.Create($ins.OpCode, [Mono.Cecil.Cil.Instruction[]]@($placeholder)) }
        elseif ($o -is [Mono.Cecil.Cil.VariableDefinition]) { $c = $il.Create($ins.OpCode, $body.Variables[$o.Index]) }
        elseif ($o -is [Mono.Cecil.ParameterDefinition]) {
          if ($o.Index -lt 0) { throw "Hooks: 'this' as explicit operand is not supported ($($m.FullName))." }
          $c = $il.Create($ins.OpCode, $nm.Parameters[$o.Index])
        }
        elseif ($o -is [Mono.Cecil.FieldReference]) { $c = $il.Create($ins.OpCode, (Map-Field $o)) }
        elseif ($o -is [Mono.Cecil.MethodReference]) { $c = $il.Create($ins.OpCode, (Map-Method $o)) }
        elseif ($o -is [Mono.Cecil.TypeReference]) { $c = $il.Create($ins.OpCode, (Map-Type $o)) }
        elseif ($o -is [string]) { $c = $il.Create($ins.OpCode, [string]$o) }
        elseif ($o -is [sbyte]) { $c = $il.Create($ins.OpCode, [sbyte]$o) }
        elseif ($o -is [int]) { $c = $il.Create($ins.OpCode, [int]$o) }
        elseif ($o -is [long]) { $c = $il.Create($ins.OpCode, [long]$o) }
        elseif ($o -is [single]) { $c = $il.Create($ins.OpCode, [single]$o) }
        elseif ($o -is [double]) { $c = $il.Create($ins.OpCode, [double]$o) }
        elseif ($o -is [byte]) { $c = $il.Create($ins.OpCode, [byte]$o) }
        else { throw "Hooks: unsupported operand $($o.GetType().Name) in $($m.FullName)." }
        $il.Append($c)
        $copy[$ins] = $c
      }
      foreach ($ins in $m.Body.Instructions) {
        $o = $ins.Operand
        if ($o -is [Mono.Cecil.Cil.Instruction]) { $copy[$ins].Operand = $copy[$o] }
        elseif ($o -is [Mono.Cecil.Cil.Instruction[]]) { $copy[$ins].Operand = [Mono.Cecil.Cil.Instruction[]]@($o | ForEach-Object { $copy[$_] }) }
      }
      foreach ($h in $m.Body.ExceptionHandlers) {
        $nh = New-Object Mono.Cecil.Cil.ExceptionHandler($h.HandlerType)
        $nh.TryStart = $copy[$h.TryStart]; $nh.TryEnd = if ($h.TryEnd) { $copy[$h.TryEnd] } else { $null }
        $nh.HandlerStart = $copy[$h.HandlerStart]; $nh.HandlerEnd = if ($h.HandlerEnd) { $copy[$h.HandlerEnd] } else { $null }
        if ($h.FilterStart) { $nh.FilterStart = $copy[$h.FilterStart] }
        if ($h.CatchType) { $nh.CatchType = Map-Type $h.CatchType }
        $body.ExceptionHandlers.Add($nh)
      }
    }
  }
  $src.Dispose()
  return $types
}
