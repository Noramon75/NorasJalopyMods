# Uncle

Mods of the uncle (`src/Game/Uncle`): Uncle rides along, Fix: Uncle back at home after the story, Fix: Uncle keeps looking at the player while driving. Facts are derived from the code and the scene data of game 1.0.

## Uncle rides along

Source: `src/Game/Uncle/QolUncleRidesAlong.cs`, `src/Game/Uncle/QolUncleRidesAlong.Info.cs`.

QoL > Uncle, switch `UncleRidesAlong`. After the story the uncle sits in the passenger seat of the player's car again; his suitcase, which lies there after the story, is hidden. Game behavior it relies on and its implementation, derived from the code of game 1.0.

### Game behavior it relies on

- The story is over when `UncleLogic.uncleGoneForever` is set: in the night in Istanbul on the way out (`UncleLogic.SuitCaseOutOfBed`), saved as `uncleStoryCompleted` on the next wake-up and read back on every load (`mainMenu.LoadUncleDetails`). See [one-time-actions.md](../one-time-actions.md).
- After a load with the story over, `UncleLogic.UncleGoneForeverLogic` (3.5 s after the load) moves the uncle far below the map and his suitcase (`UncleLogic.suitcase`) to `CarLogic.suitcaseHolder` on the passenger seat. There the suitcase opens with the letter of the current `routeLevel` (`OpenBreifcaseLogic.CarTrigger`); clicking a letter fills its diary stamp and unlocks its Steam achievement (`mainMenu.UnlockLetter`, `stampSave0..5`).
- During the trip the uncle rides parented to `Frame/UncleCarTransform` and plays `Uncle_car_Stationary_idle` in the stopped car ([car.md](car.md#laika-driver)).

### Implementation

- `src/Game/Uncle/QolUncleRidesAlong.cs`, started from `SceneStart.Attach` (no patch site of its own), only in the game scene. A component on `FrameHolder` decides once: if `uncleGoneForever` is set within 20 s after the scene starts (so a finished story was loaded), the uncle rides along for this session; otherwise nothing changes, also not after the farewell later in the same session.
- The uncle shown is a copy of his model: his transforms (bones included) with his skinned and plain mesh renderers, without his billboard, navigation blocker, and suitcase, and without any script or collider. An Animator with his avatar and controller plays `Uncle_car_Stationary_idle` (root motion off). The real uncle is not touched, so his story, dialogue, and motel code cannot react; he does not talk and the story stays finished; only Uncle knows it all shows a bubble for him with the radio track ([radio.md](radio.md#uncle-knows-it-all)).
- The copy is a child of `FrameHolder` (positive scale; `Frame` is mirrored) at the position and rotation of `Frame/UncleCarTransform`, at the uncle's own size. The player can sit only in the driver's seat, so the passenger seat stays his.
- The suitcase's renderers and colliders are switched off (checked once a second), so it is neither seen nor clickable.
- Achievements: with diary stamps still missing, the letters of the countries can not be read after the story, so the letter achievements ("State Denial, August 1989" … "Goodbye") stay locked while the mod is on. The app shows an orange trophy ("May prevent").
- With debug messages on it logs, prefixed "uncle rides along:", the decision, the copy (transforms, renderers, seat), and the hidden suitcase.

## Fix: Uncle back at home after the story

Source: `src/Game/Uncle/FixUncleHome.cs`, `src/Game/Uncle/FixUncleHome.Info.cs`.

One of the bundled fixes (Fix > Save, menus, and story), key `UncleHomeFix`. Game behavior behind it, derived from the code of game 1.0:

- After a load with the story over, `UncleLogic.UncleGoneForeverLogic` parks the uncle at (-1000, -1000, 0), far below the map, but his flag `UncleLogic.uncleAtHome` stays set (the constructor sets it, nothing clears it after the story).
- When the player drives home, `SpawnContinue` spawns the start area and moves the object tagged `Uncle` to its `HomeLogic.uncleStartLoc` whenever `uncleAtHome` is set; at a sleep at home `HomeLogic.GateClose` moves him there without asking. Either puts the uncle back in front of the garage, where nothing of his story runs any more: he stands there without a word and cannot be talked to, until the next load parks him again.
- Clearing `uncleAtHome` instead is no fix: then the morning code (`BedLogic.UncleReadyForNextDay`) runs `UncleGoneForeverLogic` every day, which destroys two children of the passport each time.

Implementation: `FixUncleHome.Attach` (called from `SceneStart.Attach`, no patch site of its own) adds a component to the `RouteGenerator` object. Twice a second, at route level 0 or 1 (where a start area exists; the story ends in Turkey, far from there), with the story over (`uncleGoneForever`) and the uncle above y -500, it moves him back to (-1000, -1000, 0), the game's own place for him, and logs it. His flags stay as they are.


## Fix: Uncle keeps looking at the player while driving

Source: `src/Game/Uncle/FixUncleHead.cs`, `src/Game/Uncle/FixUncleHead.Info.cs`.

One of the bundled fixes (Fix > Save, menus, and story), key `UncleHeadFix`. Game behavior behind it, derived from the code of game 1.0:

- The uncle's head follows the player's cursor through a `HeadLookController` (`Assembly-CSharp`) on his object: its `LateUpdate` bends the head and neck bones toward `target`, which `CursorHit` writes every frame, by `effect`; with `overrideAnimation` the bones start from their rest pose each frame.
- `UncleLogic.HeadLookOn` and `HeadLookOff` send `HeadLookControllerOn` and `HeadLookControllerOff`, which set `headLookOff`; `LateUpdate` returns at once while it is set. When he is seated, `UncleLogic.Update` sends the off message once and the on message never, so the bones keep the last bend toward the cursor unless the seated animation keys head and neck.

Implementation: `FixUncleHead.Attach` (called from `SceneStart.Attach`, no patch site of its own) adds a component to the `RouteGenerator` object. When `UncleLogic.isSat` turns true it sets `headLookOff` false and `overrideAnimation` true and lowers `effect` from its value to 0 over one second, then sets `headLookOff` true. When he gets out (or the switch goes off) it restores `effect` and `overrideAnimation` and sets `headLookOff` to what the game's own state (`UncleLogic.headLookOn`) expects. `HeadLookController` is read by reflection, since `Assembly-CSharp` and `Assembly-UnityScript` both contain some of the same game types and the mod assembly can reference only one of them.
