# Uncle

Mods of the uncle (`src/Game/Uncle`): Uncle rides along. Facts are derived from the code and the scene data of game 1.0 unless a check in game is named.

## Uncle rides along

Source: `src/Game/Uncle/QolUncleRidesAlong.cs`, `src/Game/Uncle/QolUncleRidesAlong.Patch.cs`.

Quality of Life > Driving, switch `UncleRidesAlong`. After the story the uncle sits in the passenger seat of the player's car again; his suitcase, which lies there after the story, is hidden. Game behavior it relies on and its implementation, derived from the code of game 1.0 and checked in game (a save with the story finished: the uncle sits in the passenger seat, the suitcase is gone).

### Game behavior it relies on

- The story is over when `UncleLogic.uncleGoneForever` is set: in the night in Istanbul on the way out (`UncleLogic.SuitCaseOutOfBed`), saved as `uncleStoryCompleted` on the next wake-up and read back on every load (`mainMenu.LoadUncleDetails`). See [one-time-actions.md](../one-time-actions.md).
- After a load with the story over, `UncleLogic.UncleGoneForeverLogic` (3.5 s after the load) moves the uncle far below the map and his suitcase (`UncleLogic.suitcase`) to `CarLogic.suitcaseHolder` on the passenger seat. There the suitcase opens with the letter of the current `routeLevel` (`OpenBreifcaseLogic.CarTrigger`); clicking a letter fills its diary stamp and unlocks its Steam achievement (`mainMenu.UnlockLetter`, `stampSave0..5`).
- During the trip the uncle rides parented to `Frame/UncleCarTransform` and plays `Uncle_car_Stationary_idle` in the stopped car ([car.md](car.md#laika-driver)).

### Implementation

- `src/Game/Uncle/QolUncleRidesAlong.cs`, started from `SceneStart.Attach` (no patch site of its own), only in the game scene. A component on `FrameHolder` decides once: if `uncleGoneForever` is set within 20 s after the scene starts (so a finished story was loaded), the uncle rides along for this session; otherwise nothing changes, also not after the farewell later in the same session.
- The uncle shown is a copy of his model: his transforms (bones included) with his skinned and plain mesh renderers, without his billboard, navigation blocker, and suitcase, and without any script or collider. An Animator with his avatar and controller plays `Uncle_car_Stationary_idle` (root motion off). The real uncle is not touched, so his story, dialogue, and motel code cannot react; he does not talk and the story stays finished.
- The copy is a child of `FrameHolder` (positive scale; `Frame` is mirrored) at the position and rotation of `Frame/UncleCarTransform`, at the uncle's own size. The player can sit only in the driver's seat, so the passenger seat stays his.
- The suitcase's renderers and colliders are switched off (checked once a second), so it is neither seen nor clickable.
- Achievements: with diary stamps still missing, the letters of the countries can no longer be read after the story, so the letter achievements ("State Denial, August 1989" … "Goodbye") stay locked while the mod is on. The app shows an orange trophy ("May prevent").
- With debug messages on it logs, prefixed "uncle rides along:", the decision, the copy (transforms, renderers, seat), and the hidden suitcase.
