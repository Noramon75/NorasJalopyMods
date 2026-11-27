# No border search

> Describes the game behavior behind this mod and its implementation in version 1.2.1 (PowerShell patcher; the paths below refer to commit `5a1e2d9`). Version 2.0 reimplements the mod; its hook is listed in [architecture.md](architecture.md#hooks).

Cheat: the border guard never searches the boot or the crates and always lets the car through with the game's "all OK", even with contraband or stolen goods.

## How it works

- After reading the papers, `BorderLogic.ReadThroughPapers` (a coroutine) decides by chance whether the guard searches the boot (`searchState` 1) or the crates (2) and starts `GuardToBoot`; otherwise it starts `NoSearch`. When the guard reaches the boot, `GuardArrivedAtBoot` runs `PerformBootSearch` or `PerformCrateSearch`, which find banned goods (`bannedNumber`) and unpaid, stolen goods (`isPurchased` false).
- The cheat replaces all six `StartCoroutine("GuardToBoot")` in the coroutine with `StartCoroutine("NoSearch")`. The guard stays put and the game's no-search path runs: it opens the gate (`OpenGate`) and runs `WineAchievementCheck`.
- Contraband and stolen goods are detected only by the two searches, so they pass. Unpaid fines and driving fines are separate border steps and stay unchanged.
- The patcher detects the cheat by the absence of `"GuardToBoot"` in that coroutine.

## Achievements

The achievement logic is unchanged. `WineAchievementCheck` runs on the no-search path as in the game, so with this cheat every border passage counts as unchecked.

## Verification status (2026-11-26)

- `src/test/Test-JalopyMod.ps1`: all nine starts in the papers check are `NoSearch`, and all combinations build with known hashes.
- In game (user report, 2026-11-26, version 1.2.0): not verifiable; the search is random, so a passage without search does not show whether the cheat acted.
