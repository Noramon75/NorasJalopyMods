# The user package: source file -> path in the zip. Dot-sourced by Build-Package.ps1 and the gate.

function Get-PackageFiles([string]$Root) {
  $main = Join-Path $Root 'src\main'
  $files = @(
    @{ Source = Join-Path $main 'JalopyMod.bat'; Target = 'JalopyMod.bat' },
    @{ Source = Join-Path $main 'JalopyMod.ps1'; Target = 'JalopyMod.ps1' },
    @{ Source = Join-Path $main 'README.txt'; Target = 'README.txt' },
    @{ Source = Join-Path $main 'VERSION'; Target = 'VERSION' },
    @{ Source = Join-Path $main 'lib\JalopyMod.Hooks.dll'; Target = 'lib\JalopyMod.Hooks.dll' },
    @{ Source = Join-Path $main 'lib\Mono.Cecil.dll'; Target = 'lib\Mono.Cecil.dll' }
  )
  foreach ($f in Get-ChildItem (Join-Path $main 'lib') -Filter *.ps1 | Sort-Object Name) {
    $files += @{ Source = $f.FullName; Target = 'lib\' + $f.Name }
  }
  return $files
}
