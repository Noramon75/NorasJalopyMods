# Open all doors

> Describes the game behavior behind this mod and its implementation in version 1.2.1 (PowerShell patcher; the paths below refer to commit `5a1e2d9`). Version 2.0 reimplements the mod; its hook is listed in [architecture.md](architecture.md#hooks).

Cheat: a click on any door with a lock opens it as if it were unlocked, without key and without the locked sound.

## How it works

- Lockable doors in the world use `EnvironmentDoors`. A click (`Trigger`) starts a coroutine that checks `isLocked`: a locked door opens only when the player holds the matching key (`keyName`), otherwise it plays `lockedAudio`.
- The cheat puts `this.isLocked = false` in front of `EnvironmentDoors.Trigger()`. The coroutine runs after that, so every door opens normally. The patcher detects the cheat by this prefix.
- Doors of buildings without an interior can lead into unbuilt parts of the world; the patcher menu shows this note.

## Verification status (2026-11-26)

- `src/test/Test-JalopyMod.ps1`: the prefix is in place, and the status is detected in every combination.
- In game (user report, 2026-11-26, version 1.2.0): works for almost all doors. The black doors at the Laika dealer and in the petrol station still do not open (not `EnvironmentDoors`, or locked another way). Doors the player is not meant to pass have an invisible wall behind them, which keeps the player from falling out of the world.
