#!/usr/bin/env bash
# Builds the release package dist/NorasJalopyMods-<version>.zip:
#   NorasJalopyMods.exe   the app as one framework-dependent file for win-x64 (app and Core inside;
#                         needs the .NET 10 Desktop Runtime)
#   Mono.Cecil.dll        the patcher's library, beside the exe
#   README.txt, THIRD-PARTY-NOTICES.txt (src/Ui/package), LICENSE.txt
#   v1.0/                 the files the app copies into game 1.0: NorasJalopyMods.Game.dll and the
#                         rebuilt Mono runtime Mono/mono.dll with its license text (docs/mono-runtime.md)
# Every run counts the build number up (local file .local/data/build-number, not tracked); the
# app shows it at App Version for a version with a suffix.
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
version=$(dotnet msbuild src/Ui/NorasJalopyMods.csproj -getProperty:Version)
name="NorasJalopyMods-$version"
stage="dist/$name"
rm -rf "$stage" "dist/$name.zip"
dotnet publish src/Ui/NorasJalopyMods.csproj -c Release -r win-x64 -p:BuildNumber="$build" -o "$stage" "$@"
expected=$(sed -n 's/.*RuntimeMonoHash = "\([0-9a-f]*\)".*/\1/p' src/Core/Patching/PatchInfo.cs)
if [ ! -f "$stage/v1.0/Mono/mono.dll" ]; then echo "package: v1.0/Mono/mono.dll missing (MonoRuntime, docs/mono-runtime.md)" >&2; exit 1; fi
actual=$(sha256sum "$stage/v1.0/Mono/mono.dll" | cut -d' ' -f1)
if [ "$actual" != "$expected" ]; then echo "package: v1.0/Mono/mono.dll has SHA-256 $actual, expected $expected" >&2; exit 1; fi
cp third-party/unity-mono/COPYING.LIB "$stage/v1.0/Mono/COPYING.LIB.txt"
cp src/Ui/package/README.txt src/Ui/package/THIRD-PARTY-NOTICES.txt "$stage/"
cp LICENSE "$stage/LICENSE.txt"
# Exactly these files; anything else the publish adds is an error in the project file.
listing=$(cd "$stage" && find . -type f | sed 's|^\./||' | sort | tr '\n' ' ')
wanted="LICENSE.txt Mono.Cecil.dll NorasJalopyMods.exe README.txt THIRD-PARTY-NOTICES.txt v1.0/Mono/COPYING.LIB.txt v1.0/Mono/mono.dll v1.0/NorasJalopyMods.Game.dll "
if [ "$listing" != "$wanted" ]; then echo "package: unexpected files: $listing" >&2; exit 1; fi
# Text files with Windows line endings for Notepad.
for f in "$stage"/*.txt "$stage"/v1.0/Mono/*.txt; do sed -i 's/\r*$/\r/' "$f"; done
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
