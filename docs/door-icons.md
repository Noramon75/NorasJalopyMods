# Door icons

> Describes the game behavior behind this mod and its implementation in version 1.2.1 (PowerShell patcher; the paths below refer to commit `5a1e2d9`). Version 2.0 reimplements the mod; its hook is listed in [architecture.md](architecture.md#hooks).

Shows the game's animated exit sign (the running-man sign above the car door when you can get out) above every door that can be opened.

## Behavior

- Icons appear above closed, unlocked doors (`EnvironmentDoors` with `open` and `isLocked` false) within 30 m of the camera. With [Open all doors](open-doors.md) in the same build, locked doors get one too.
- The icon sits 0.3 m above the top of the door's collider (2.2 m above the door's origin without collider), turns to the camera, and plays the sign's frames.
- Version 2.0: `EnvironmentDoors` sits on the door handle, in the plane of the door, so the frame or the wall could hide the icon (user, 2026-11-28). The icon is pulled 0.4 m toward the camera horizontally (at most half the distance).
- Doors without `EnvironmentDoors` cannot be opened in the game and get no icon.

## How it works

- The logic is the C# class `JalopyMod.DoorIcons` (`src/hooks/DoorIcons.cs`), copied into the game DLL (see `docs/patcher.md` in version 1.2.1). A prefix `JalopyMod.DoorIcons.Tick(this)` at the start of `EnvironmentDoors.Update()` runs it for each door.
- The sign is the sprite object `DoorExitLogic.spriteTarget` of the car's exit trigger (`DoorExit`), animated by `DoorExitLogic` with `sprites` and `spriteTimerCheck`. `DoorExit` is inactive most of the time, so the template is searched with `Resources.FindObjectsOfTypeAll` (at most every 2 s until found).
- Each icon is a clone named `JalopyModDoorIcon`, a child of its door, so it disappears with the building. It copies the sign's orientation trick (`LookAt` with down as up, negative y scale) and compensates the door's scale.
- `ShowLockedDoors()` returns false in the hook source; the patcher sets it to true when Open all doors is in the build.

## Verification status (2026-11-26)

- `src/test/Test-JalopyMod.ps1`: the prefix and the flag are in place, and all combinations build with known hashes.
- In game (user report, 2026-11-26, version 1.2.0): works.
