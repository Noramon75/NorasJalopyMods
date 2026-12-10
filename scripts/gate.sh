#!/usr/bin/env bash
# Gate: builds everything in Release and runs the tests.
#   - First the debug console build (-p:DevConsole=true, docs/dev-console.md), which only has to
#     compile; the Release build after it replaces its output, so the tests see the Release build.
#   - .NET 10 tests (tests/Core.Tests); the tests that need the original game DLL skip
#     without a copy of Jalopy_Data/Managed (GameManaged, default .local/data/Managed).
#   - On WSL with Windows and the game copy: tests/Windows (binding of the patched game DLL, the
#     app's windows), built here and run on Windows; with NJM_PICTURES=<folder> set, the window
#     tests also save pictures of the windows there.
# Usage: scripts/gate.sh [-p:GameManaged=<path>]
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet build src/Ui/NorasJalopyMods.csproj -c Release -p:DevConsole=true "$@"
dotnet build NorasJalopyMods.slnx -c Release "$@"
dotnet build tests/Windows/NorasJalopyMods.Windows.Tests.csproj -c Release "$@"
dotnet test --solution NorasJalopyMods.slnx -c Release --no-build "$@"

managed=$(dotnet msbuild src/Game/NorasJalopyMods.Game.csproj -getProperty:GameManaged "$@")
if command -v cmd.exe >/dev/null && command -v wslpath >/dev/null && [ -f "$managed/Assembly-UnityScript.dll" ]; then
  # Windows cannot replace files on \\wsl$ paths; the tests run from a copy in the Windows temp folder,
  # on the Windows .NET 10 runtime (dotnet on its PATH). WSLENV hands the paths over as Windows paths.
  win_tmp=$(wslpath "$(cmd.exe /d /c echo %TEMP% 2>/dev/null | tr -d '\r')")
  work="$win_tmp/njm-gate-$$"
  mkdir -p "$work"
  trap 'rm -rf "$work"' EXIT
  cp -r tests/Windows/bin/Release/net10.0-windows "$work/tests"
  cp -r "$managed" "$work/managed"
  (cd "$work/tests" && NJM_GAME_MANAGED="$work/managed" WSLENV="${WSLENV:+$WSLENV:}NJM_GAME_MANAGED/p:NJM_PICTURES/p" \
    cmd.exe /d /c dotnet NorasJalopyMods.Windows.Tests.dll)
else
  echo "Windows tests skipped (needs WSL with cmd.exe and the game copy in GameManaged)."
fi
