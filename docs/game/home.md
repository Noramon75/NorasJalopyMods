# Home

Mods of the player's home in Berlin (`src/Game/Home`): Alarm clock silent, Home storage fills from the back, and Laika shop in Berlin; the home cabinets, which Laika fan ([economy.md](economy.md#laika-fan)) relies on. Facts are derived from the code and the scene data of game 1.0.

## Alarm clock silent

Source: `src/Game/Home/SfxSilentAlarmClock.cs`, `src/Game/Home/SfxSilentAlarmClock.Patch.cs`.

- Alarm clock: `AlarmClock.Start` starts the alarm (`AlarmGo`) on the clock at home unless the saved `alarmSilent` is set; it rings for 7 seconds or until the button is pressed, which saves `alarmSilent`. Alarm clock silent skips `AlarmGo`; nothing is saved, the button stays in its position.

## Home storage fills from the back

Source: `src/Game/Home/QolStorageFromBack.cs`, `src/Game/Home/QolStorageFromBack.Rules.cs`, `src/Game/Home/QolStorageFromBack.Info.cs`, `src/Game/Home/QolStorageFromBack.Patch.cs`.

- A storage shelf (the prefab `ShelfInventory`, `HomeStorageClipboard.storagePrefab`) is one `InventoryLogic` with two boxes, one on each side of the tyres. Its places are `InventoryRelay` objects directly below the shelf or below a group per size: 48 small ones (24 per box) and markers for the larger sizes. The game takes the first free place in their order, which begins at the front, and saves an item with the index of its place.
- With the mod (`StorageFromBack`, QoL > Home) the places of each box are turned by 180 degrees about the vertical axis through the middle of the box's small places, when the shelf starts (`ShelfInventoryTweens.Start`, for bought and loaded shelves). Order, sizes, and the save stay as they are; the first places are now at the back. Items turn with their places. The shelf, the boxes' meshes with their fly-in, and the four tyre holders are not touched.

## The home cabinets

- The garage of `StartingArea/LaikaStartBuilding` holds the tutorial's starter set as scene objects: `SparePartsCabinet` the seven starter parts (engine block, ignition coil, fuel tank, carburettor, air filter, water tank, battery, each in its holder) and `SpareTyresFuelStorage` four road tyres, a petrol can, two-stroke oil, a water bottle, and the car jack. After the tutorial (`Scene1_Logic.hasGivenTutorial`) the cabinets are opened at every scene start (`HomeTriggers.ForceTrigger`); no code removes their contents, so the set is there again at every load of the start area. The permanent tyre upgrade of [Restart story](uncle.md#restart-story) turns the four road tyres into medium or hard ones. Laika fan and Restart story rely on it for the rebuild of an emptied car ([economy.md](economy.md#laika-fan)).

## Laika shop in Berlin

Source: `src/Game/Home/CheatLaikaBerlin.cs`, `src/Game/Home/CheatLaikaBerlin.Info.cs`. The catalogue mods that apply in it are in [laika-dealer.md](laika-dealer.md).

Game behavior and the mod Laika shop in Berlin (`LaikaBerlin`), derived from the code and the scene data of game 1.0.

- The shop at the front of `StartingArea/LaikaStartBuilding` (the building with the uncle's garage and the player's home) has the same layout as the town shop `LaikaBuilding`. It is closed by data only:
  - the front double door (`DoorPlain_02`, two leaves) is `EnvironmentDoors.isLocked` with an empty `keyName`, so no key opens it;
  - the shopkeeper `Laika_Driver_02` and the `MagazineHolder` are inactive, and the holder has no catalogue (the home prefab spawned when driving home has a 3-extra catalogue there);
  - the root lacks the `LaikaBuilding` component, so the existing `LaikaRelay` trigger throws when entered;
  - the shop is boarded up from inside with plasterboard panels (`RoomDetails/Wall_plastaboard_*`, no colliders, missing in the town shops): three behind the shop front with the door, three in front of the windows behind the sofas. The same group holds panels in the home and garage part (building z above 6).
  The game never opens it. There is a second instance: the start area prefab that `SpawnContinue` spawns when the player drives home.
- Buying in a Laika shop (`EngineComponentsCataloguePage.PurchaseGo`) takes the money through `Wallet` and spawns the goods at once at `Spawner_Parts/PartSpawner1..6` on the pallet in front of the shop; there is no van or delay. In Berlin that spot hangs 0.2 higher above the same pallet than in the town (1.14 against 0.94 above the building's origin).
- Story flag: `UncleLogic.uncleGoneForever`, set in the night in Istanbul on the way out (`routeLevel` 5 until the wake-up there) and saved as `uncleStoryCompleted` on that wake-up (see [one-time-actions.md](../one-time-actions.md)). So the flag is proof of having been in Turkey. The game keeps no count of nights per town. The diary stamps (`stampSave0..5`, saved by `mainMenu.UnlockLetter` with the Steam achievements) need the player to click the letter in the uncle's briefcase, so the farewell letter in Istanbul is optional. The game therefore keeps no saved proof of having been in Turkey.
- The mod is a three-way switch: closed (the game), after Turkey (`uncleGoneForever`), open (at once). `CheatLaikaBerlin.Attach` (called from `SceneStart.Attach`, no patch site of its own) adds `LaikaBerlinDriver` to the `RouteGenerator` object. Once a second, at route level 0 or 1, it looks at every start area in the scene (roots with `HomeLogic`: the scene's own and the one `SpawnContinue` spawns when the player drives home; the game makes the spawned one `RouteGenerator.startingEnvironment` only at the next sleep there, so that field alone missed a home just arrived at by car), and opens each one once when the condition holds:
  - it unlocks the two front door leaves (the inner doors stay locked) and hides the plasterboard panels of the shop part (building z below 2);
  - it adds `LaikaBuilding` to the building with the shopkeeper, his mouth anchor, the speakers, and the town prefab's talking sounds, and activates the shopkeeper, so he greets and thanks as in town. The component's string fields that its constructor leaves null are set to "" as in a scene object: `DialogueCheck` takes a non-empty `dialogueConvoItem` for a running conversation, so the shopkeeper stayed silent before;
  - it clones the town catalogue (`LaikaBuilding/MagazineHolder/LaikaCatalogue`, found through `Resources.FindObjectsOfTypeAll`; full pages, so the other Laika shop mods apply) into the holder. Every public reference of the clone that still points into the prefab (the pages' `shop` and `spawnLocations`, `MagazineLogic.dropOffPoint`) is pointed at the object with the same path in Berlin, and the rest is logged;
  - it moves `Spawner_Parts` to the town's place relative to the building (the shop floor is level in all shops).
