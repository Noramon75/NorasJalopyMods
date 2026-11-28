#!/usr/bin/env bash
# Builds the release package dist/NorasJalopyMods-<version>.zip: the app, its libraries,
# the game-side mod assembly, and the texts in src/App/package plus LICENSE.
# Every run counts the build number up (local file .local/data/build-number, not tracked); the
# app shows it in its title.
# Run scripts/gate.sh first. Usage: scripts/package.sh [-p:GameManaged=<path>]
set -euo pipefail
cd "$(dirname "$0")/.."
counter=.local/data/build-number
build=$(( $(cat "$counter" 2>/dev/null || echo 0) + 1 ))
mkdir -p "$(dirname "$counter")"
echo "$build" > "$counter"
dotnet build src/App/NorasJalopyMods.csproj -c Release -p:BuildNumber="$build" "$@"
version=$(dotnet msbuild src/App/NorasJalopyMods.csproj -getProperty:Version)
out=src/App/bin/Release/net48
name="NorasJalopyMods-$version"
stage="dist/$name"
rm -rf "$stage" "dist/$name.zip"
mkdir -p "$stage"
cp "$out/NorasJalopyMods.exe" "$out/NorasJalopyMods.exe.config" "$out/NorasJalopyMods.Core.dll" \
   "$out/NorasJalopyMods.Game.dll" "$out/Mono.Cecil.dll" "$stage/"
cp src/App/package/README.txt src/App/package/THIRD-PARTY-NOTICES.txt "$stage/"
cp LICENSE "$stage/LICENSE.txt"
# Text files with Windows line endings for Notepad.
for f in "$stage"/*.txt; do sed -i 's/\r*$/\r/' "$f"; done
python3 - "$stage" "dist/$name.zip" <<'PY'
import os, sys, zipfile
stage, target = sys.argv[1], sys.argv[2]
root = os.path.basename(stage)
with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as z:
    for name in sorted(os.listdir(stage)):
        z.write(os.path.join(stage, name), root + "/" + name)
PY
echo "dist/$name.zip"
