#!/usr/bin/env bash
# Builds the release package dist/NorasJalopyMods-<version>.zip: the app, its libraries,
# the game-side mod assembly, the rebuilt Mono runtime (Mono/mono.dll, docs/mono-runtime.md), and
# the texts in src/Ui/package plus LICENSE.
# Every run counts the build number up (local file .local/data/build-number, not tracked); the
# app shows it in its title.
# The runtime is built outside this repository; the build copies it from the MSBuild property
# MonoRuntime (default .local/data/mono-runtime/mono.dll), and the package refuses a missing one or
# one whose SHA-256 is not PatchInfo.RuntimeMonoHash.
# Run scripts/gate.sh first. Usage: scripts/package.sh [-p:GameManaged=<path>] [-p:MonoRuntime=<path>]
set -euo pipefail
cd "$(dirname "$0")/.."
counter=.local/data/build-number
build=$(( $(cat "$counter" 2>/dev/null || echo 0) + 1 ))
mkdir -p "$(dirname "$counter")"
echo "$build" > "$counter"
dotnet build src/Ui/NorasJalopyMods.csproj -c Release -p:BuildNumber="$build" "$@"
version=$(dotnet msbuild src/Ui/NorasJalopyMods.csproj -getProperty:Version)
out=src/Ui/bin/Release/net48
name="NorasJalopyMods-$version"
stage="dist/$name"
rm -rf "$stage" "dist/$name.zip"
mkdir -p "$stage"
cp "$out/NorasJalopyMods.exe" "$out/NorasJalopyMods.exe.config" "$out/NorasJalopyMods.Core.dll" \
   "$out/NorasJalopyMods.Game.dll" "$out/Mono.Cecil.dll" "$stage/"
expected=$(sed -n 's/.*RuntimeMonoHash = "\([0-9a-f]*\)".*/\1/p' src/Core/Patching/PatchInfo.cs)
if [ ! -f "$out/Mono/mono.dll" ]; then echo "package: Mono/mono.dll missing (MonoRuntime, docs/mono-runtime.md)" >&2; exit 1; fi
actual=$(sha256sum "$out/Mono/mono.dll" | cut -d' ' -f1)
if [ "$actual" != "$expected" ]; then echo "package: Mono/mono.dll has SHA-256 $actual, expected $expected" >&2; exit 1; fi
mkdir -p "$stage/Mono"
cp "$out/Mono/mono.dll" "$stage/Mono/"
cp third-party/unity-mono/COPYING.LIB "$stage/Mono/COPYING.LIB.txt"
cp src/Ui/package/README.txt src/Ui/package/THIRD-PARTY-NOTICES.txt "$stage/"
cp LICENSE "$stage/LICENSE.txt"
# Text files with Windows line endings for Notepad.
for f in "$stage"/*.txt "$stage"/Mono/*.txt; do sed -i 's/\r*$/\r/' "$f"; done
python3 - "$stage" "dist/$name.zip" <<'PY'
import os, sys, zipfile
stage, target = sys.argv[1], sys.argv[2]
root = os.path.basename(stage)
with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as z:
    for folder, dirs, files in sorted(os.walk(stage)):
        dirs.sort()
        for name in sorted(files):
            path = os.path.join(folder, name)
            z.write(path, root + "/" + os.path.relpath(path, stage).replace(os.sep, "/"))
PY
echo "dist/$name.zip"
