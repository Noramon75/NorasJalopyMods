# Open all doors

Cheat: a click on any door with a lock opens it as if it were unlocked, without key and without the locked sound.

## How it works

- Lockable doors in the world use `EnvironmentDoors`. A click (`Trigger`) starts a coroutine that checks `isLocked`: a locked door opens only when the player holds the matching key (`keyName`), otherwise it plays `lockedAudio`.
- The cheat puts `this.isLocked = false` in front of `EnvironmentDoors.Trigger()`. The coroutine runs after that, so every door opens normally. The patcher detects the cheat by this prefix.
- Doors of buildings without an interior can lead into unbuilt parts of the world; the patcher menu shows this note.

## Verification status (2026-11-26)

- `src/test/Test-JalopyMod.ps1`: the prefix is in place, and the status is detected in every combination.
- Not checked in game.
