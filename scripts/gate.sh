#!/usr/bin/env bash
# Gate: builds everything in Release and runs the tests.
#   - First the debug console build (-p:DevConsole=true, docs/dev-console.md), which only has to
#     compile; the Release build after it replaces its output, so the tests see the Release build.
#   - .NET 10 tests (tests/Core.Tests); the tests that need the original game DLL skip
#     without a copy of Jalopy_Data/Managed (GameManaged, default .local/data/Managed).
#   - On WSL with Windows PowerShell and the game copy: tests/Windows/Test-Windows.ps1
#     (patch, binding, and windows on .NET Framework 4.8, the app's runtime).
# Usage: scripts/gate.sh [-p:GameManaged=<path>]
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet build src/Ui/NorasJalopyMods.csproj -c Release -p:DevConsole=true "$@"
dotnet build NorasJalopyMods.slnx -c Release "$@"
dotnet test --solution NorasJalopyMods.slnx -c Release --no-build "$@"

managed=$(dotnet msbuild src/Game/NorasJalopyMods.Game.csproj -getProperty:GameManaged "$@")
if command -v powershell.exe >/dev/null && command -v wslpath >/dev/null && [ -f "$managed/Assembly-UnityScript.dll" ]; then
  # Windows PowerShell cannot replace files on \\wsl$ paths; the test runs on a copy in the Windows temp folder.
  win_tmp=$(wslpath "$(powershell.exe -NoProfile -Command '[IO.Path]::GetTempPath()' | tr -d '\r')")
  work="$win_tmp/njm-gate-$$"
  mkdir -p "$work"
  trap 'rm -rf "$work"' EXIT
  cp -r src/Ui/bin/Release/net48 "$work/app"
  cp -r "$managed" "$work/managed"
  cp tests/Windows/Test-Windows.ps1 "$work/"
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$(wslpath -w "$work/Test-Windows.ps1")" \
    -AppDir "$(wslpath -w "$work/app")" -GameManaged "$(wslpath -w "$work/managed")" -WorkDir "$(wslpath -w "$work/test")"
else
  echo "Windows checks skipped (needs WSL with powershell.exe and the game copy in GameManaged)."
fi
