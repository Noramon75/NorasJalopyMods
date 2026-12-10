# Mono runtime

Apply installs a rebuild of Jalopy 1.0's own Mono runtime, `Jalopy_Data/Mono/mono.dll`, together with the patched game DLL; Restore original puts the original back byte for byte. The rebuild is Unity's Mono source at the state of Jalopy's runtime plus three patches in [`third-party/unity-mono`](../third-party/unity-mono). This document says why, what exactly was changed, and how to build the same file.

## Why

Jalopy 1.0 runs the 64-bit Windows player of Unity 4.5.3f3. Its Mono runtime compiles each method when it first runs. Two kinds of small code stubs (trampolines) that the runtime creates next to newly compiled code reach older code with a 32-bit displacement:

- **Specific trampolines** (`mono_arch_create_specific_trampoline`): one per method that is called before it is compiled. Each calls the generic trampoline, which the runtime creates at startup, with `call rel32`. The game's data fill almost 2 GiB between the startup code and code compiled after the game scene has loaded, so a trampoline created late can lie more than 2 GiB above the generic trampoline. The call then lands exactly 4 GiB too high, at `0x1_0xxx_0000`, and the game stops with an access violation (Unity's `error.log` shows the address cut to 32 bits, e.g. "Write to location 065f0000"). It hits whatever compiles at that moment, for example the pathfinding's graph loading when the save loads, the shops' setup, or the Mini Laika.
- **Static rgctx trampolines** (`mono_arch_get_static_rgctx_trampoline`): they reserve 16 bytes when the target lies below 4 GiB, but `amd64_jump_code` writes the long form `mov r11, imm64; jmp r11` when the target is more than 2 GiB away; the size assertion then fails and the runtime aborts the game.

How likely this is depends on where Windows places the game's memory, which changes with every Windows start: one Windows session can run for weeks without it, another crashes several starts in a row.

Unity fixed the first case in its fork after Jalopy's version: `mono_arch_create_specific_trampoline` checks the distance (commit `3488251348`), and the Windows build takes the far path since commit `b12f6bdfb3` ("Define MONO_ARCH_NOMAP32BIT on Windows for amd64", 2014-10-28), both on branch `unity-4.5`. Jalopy's runtime predates both.

## Source

- Repository: <https://github.com/Unity-Technologies/mono>, branch `unity-4.5`.
- Base commit: `74242f8238b` (2014-08-04, "Merge pull request #144 from Unity-Technologies/unity-4.5-staging").
- It matches Jalopy's runtime: Jalopy's `mono.dll` exports exactly the 765 names of `msvc/mono.def` at that commit, its `mono_arch_create_specific_trampoline` has no distance check (the far path entered the branch with `6e2b58723a4`, 2014-11-03), and `MONO_ARCH_IMT_REG` is `r11` (defined in `mono/mini/mini-amd64.c`).

Why not a later runtime from Unity:

- The end of branch `unity-4.5` (`d25e29018f8`, 2014-11-25), which has Unity's fix, also moves `MONO_ARCH_IMT_REG` to `r10` and changes the single-step and IMT thunk code; Jalopy's player crashes with it before the title screen (`mono_arch_get_this_arg_reg`).
- From branch `unity-4.6` on, and in Unity 5, the runtime lacks `mono_unity_liveness_has_parent_class` and `mono_unity_liveness_mark_classes_for_intptr_scanning`; Jalopy's player looks them up at start and refuses to run ("mono: function … not found").
- Unity's far path in `mono_arch_create_specific_trampoline` calls through `r11`, which in this runtime carries the method of an interface call (`MONO_ARCH_IMT_REG`).

## The patches

In [`third-party/unity-mono`](../third-party/unity-mono), made with `git format-patch` against the base commit; apply them in order. The folder also holds the runtime's license text, `COPYING.LIB`, as it is at the base commit.

| Patch | Files | Change |
|---|---|---|
| `0001-Build-mono.dll-with-Visual-Studio-2022-MSVC-v143.patch` | `mono/utils/mono-compiler.h`, `unity/unity_utils.c`, `msvc/build-njm-x64.bat` (new) | Builds with today's compiler, without changing the runtime's behavior. The Universal CRT declares `isnan`, `isinf`, `isnormal` and `trunc` in `math.h`: `mono-compiler.h` includes it first and keeps mono's own macros. The UCRT's `FILE` is opaque and a GUI process has no stdout descriptor: `unity_mono_redirect_output` gives stdout one (`freopen("NUL", "w", stdout)`) before `_dup2` points it at Unity's log handle, instead of setting `stdout->_file`. The build script (see Build). |
| `0002-amd64-specific-trampolines-reach-a-far-generic-tramp.patch` | `mono/mini/tramp-amd64.c` | `mono_arch_create_specific_trampoline` reserves 6 bytes, the argument and 8 bytes. When the generic trampoline is within reach it emits `E8 rel32` as before; otherwise `FF 15 <argument size>`, `call qword ptr [rip+disp32]`, with the generic trampoline's 8-byte address stored after the argument. That call clobbers no register, and the generic trampoline still finds the argument where it reads it (return address − 5, then + 5 and + 6). |
| `0003-amd64-static-rgctx-trampolines-always-reserve-room-f.patch` | `mono/mini/tramp-amd64.c` | `mono_arch_get_static_rgctx_trampoline` always reserves 32 bytes (as Unity's `MONO_ARCH_NOMAP32BIT` build does), room for the long jump. |

The other trampolines of `tramp-amd64.c` jump through full 64-bit addresses or reserve enough room for the long form.

## Build

Windows with:

- Build Tools for Visual Studio 2022 with the C++ workload (MSVC 14.44, toolset v143) in the default folder;
- Windows 10 SDK 10.0.19041.0;
- Git.

Steps, in a normal Windows command prompt:

```bat
git clone https://github.com/Unity-Technologies/mono.git unity-mono
cd unity-mono
git checkout 74242f8238b
git am <path to this repository>\third-party\unity-mono\*.patch
msvc\build-njm-x64.bat
```

The result is `builds\embedruntimes\win64\mono.dll`.

- `msvc\build-njm-x64.bat` builds `msvc\libmono.vcxproj` (with `eglib`, `libgc`, `genmdesc`) in the configuration `Release_eglib|x64` with toolset v143 and SDK 10.0.19041.0. It sets `_CL_=/WX- /Brepro /d1trimfile:<source root>\` (the projects treat warnings as errors and the newer compiler warns more; reproducible output; source paths in the DLL relative to the source root) and `_LINK_=/OPT:REF /Brepro /PDBALTPATH:%_PDB%` (unreferenced code removed, which `/DEBUG` turns off by default; only the PDB's file name in the DLL). The CRT is linked statically (`/MT`), as in Unity's build, so the DLL needs no Visual C++ redistributable.
- The batch files in `msvc` must have CRLF line endings, as Git for Windows checks them out by default; a copy made with `git archive`, or on Linux, keeps LF and the build events fail.
- Processes started from WSL have `NoDefaultCurrentDirectoryInExePath` set; the script clears it, because the projects' build events call `winsetup.bat` without a path.

## The files

| File | Size (bytes) | SHA-256 |
|---|---|---|
| `mono.dll` of Jalopy 1.0 (the original) | 2,597,376 | `2bc2efb8c067cb8b022d254c1d09f3ca53bf487820305c591110f1aefa96124f` |
| `mono.dll` of this build | 2,978,304 | `05a8dfd2d31d1e2a847e0a49f0670764247af6d6f0802f646e8e45065d3d955d` |

- Both export the same 765 functions and import the same 11 system libraries.
- The build is reproducible: the same patches and toolchain give the same file. A different compiler version gives different bytes.
- The rebuild is larger because MSVC 14.44 generates more code than the Visual Studio 2010 compiler of Unity's build and its static C runtime is larger; the source changes are the three patches.

## Release and app

- The file is not in the repository. The app's build copies it from the MSBuild property `MonoRuntime` (default `.local/data/mono-runtime/mono.dll`) to `v1.0/Mono/mono.dll` in the app's output when it exists (the app reads it from there); `scripts/package.sh` refuses to package without it or with another SHA-256 than `PatchInfo.RuntimeMonoHash`, and adds the license text as `v1.0/Mono/COPYING.LIB.txt`.
- Apply with at least one mod backs up the original to `%APPDATA%\NorasJalopyMods\backups\<id>\mono.dll` and installs the rebuild over `Jalopy_Data/Mono/mono.dll`; Apply with no mod and Restore original write the original back. The app replaces only a `mono.dll` with the original's hash and refuses to apply to a game with another one (`src/Core/GameFolder/Installer.cs`, hashes in `src/Core/Patching/PatchInfo.cs`).

## License

At the base commit the Mono runtime is licensed under the GNU Library General Public License, version 2 (`COPYING.LIB`; `LICENSE` lists the terms of the other parts of Mono). The source of the shipped `mono.dll` is that repository at the base commit plus the patches in this repository.
