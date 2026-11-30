# Home

Mods of the player's home in Berlin (`src/Game/Home`): Silent alarm clock and Laika shop in Berlin. Facts are derived from the code and the scene data of game 1.0 unless a check in game is named.

## Silent alarm clock

Source: `src/Game/Home/GfxSilentAlarmClock.cs`, `src/Game/Home/GfxSilentAlarmClock.Patch.cs`. Checked in game: works.

- Alarm clock: `AlarmClock.Start` starts the alarm (`AlarmGo`) on the clock at home unless the saved `alarmSilent` is set; it rings for 7 seconds or until the button is pressed, which saves `alarmSilent`. Silent alarm clock skips `AlarmGo`; nothing is saved, the button stays in its position.

## Laika shop in Berlin

Source: `src/Game/Home/CheatLaikaBerlin.cs`, `src/Game/Home/CheatLaikaBerlin.Patch.cs`. The app lists it in the category World access, with Open all doors and Scrapyard gate always works ([world.md](world.md)). The catalogue mods that apply in it are in [laika-dealer.md](laika-dealer.md).

Game behavior and the mod Laika shop in Berlin (`LaikaBerlin`), derived from the code and the scene data of game 1.0. Checked in game (game 1.0): the three settings behave as intended with a finished and a new game; doors, shopkeeper, catalogue, and buying work; the plasterboard panels are gone while the shop is open and present while it is closed; bought parts land correctly on the pallet; with a new game the extras page shows all 7 offers; the shopkeeper greets and thanks.

- The shop at the front of `StartingArea/LaikaStartBuilding` (the building with the uncle's garage and the player's home) has the same layout as the town shop `LaikaBuilding`. It is closed by data only:
  - the front double door (`DoorPlain_02`, two leaves) is `EnvironmentDoors.isLocked` with an empty `keyName`, so no key opens it;
  - the shopkeeper `Laika_Driver_02` and the `MagazineHolder` are inactive, and the holder has no catalogue (the home prefab spawned when driving home has a 3-extra catalogue there);
  - the root lacks the `LaikaBuilding` component, so the existing `LaikaRelay` trigger throws when entered;
  - the shop is boarded up from inside with plasterboard panels (`RoomDetails/Wall_plastaboard_*`, no colliders, missing in the town shops): three behind the shop front with the door, three in front of the windows behind the sofas. The same group holds panels in the home and garage part (building z above 6).
  The game never opens it. There is a second instance: the start area prefab that `SpawnContinue` spawns when the player drives home.
- Buying in a Laika shop (`EngineComponentsCataloguePage.PurchaseGo`) takes the money through `Wallet` and spawns the goods at once at `Spawner_Parts/PartSpawner1..6` on the pallet in front of the shop; there is no van or delay. In Berlin that spot hangs 0.2 higher above the same pallet than in the town (1.14 against 0.94 above the building's origin).
- Story flag: `UncleLogic.uncleGoneForever`, set in the night in Istanbul on the way out (`routeLevel` 5 until the wake-up there) and saved as `uncleStoryCompleted` on that wake-up (see [one-time-actions.md](../one-time-actions.md)). So the flag is proof of having been in Turkey. The game keeps no count of nights per town. The diary stamps (`stampSave0..5`, saved by `mainMenu.UnlockLetter` with the Steam achievements) need the player to click the letter in the uncle's briefcase, so the farewell letter in Istanbul is optional. The game therefore keeps no saved proof of having been in Turkey.
- The mod is a three-way switch: closed (the game), after Turkey (`uncleGoneForever`), open (at once). `CheatLaikaBerlin.Attach` (called from `SceneStart.Attach`, no patch site of its own) adds `LaikaBerlinDriver` to the `RouteGenerator` object. Once a second it looks at `RouteGenerator.startingEnvironment`, and opens each new start area once when the condition holds:
  - it unlocks the two front door leaves (the inner doors stay locked) and hides the plasterboard panels of the shop part (building z below 2);
  - it adds `LaikaBuilding` to the building with the shopkeeper, his mouth anchor, the speakers, and the town prefab's talking sounds, and activates the shopkeeper, so he greets and thanks as in town. The component's string fields that its constructor leaves null are set to "" as in a scene object: `DialogueCheck` takes a non-empty `dialogueConvoItem` for a running conversation, so the shopkeeper stayed silent before;
  - it clones the town catalogue (`LaikaBuilding/MagazineHolder/LaikaCatalogue`, found through `Resources.FindObjectsOfTypeAll`; full pages, so the other Laika shop mods apply) into the holder. Every public reference of the clone that still points into the prefab (the pages' `shop` and `spawnLocations`, `MagazineLogic.dropOffPoint`) is pointed at the object with the same path in Berlin, and the rest is logged;
  - it moves `Spawner_Parts` to the town's place relative to the building (the shop floor is level in all shops).
