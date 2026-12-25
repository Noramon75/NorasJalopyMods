# Loot

Mods of what lies along the road (`src/Game/Loot`): Crate and wreck markers, Scrapyard parts, Crates always full, Wrecks hold every engine part, Fix: Error in wreck generation, and Fix: Empty crate does not unfold when opened. Facts are derived from the code and the scene data of game 1.0. The scrapyard's gate is in [world.md](world.md#scrapyard-gate-always-works).

## Crate and wreck markers

Source: `src/Game/Loot/QolLootMarkers.cs`, `src/Game/Loot/QolLootMarkers.Rules.cs`, `src/Game/Loot/QolLootMarkers.Patch.cs`.

Shows a bobbing arrow above the crates and wrecks along the road, like [Door icons](world.md#door-icons) above doors. Derived from the code of game 1.0.

### Game behavior

- A crate is a prefab whose root carries the rigidbody, the collider, and the `Animator`; `BoxLogic` sits on a child (`transform.parent` is the crate). The crate lies free in the world while it is its own root; in the boot or in the hands it has another root. Opening (holding the mouse button for 0.7 s) sets `BoxLogic.debugOpen` and removes the crate's colliders and rigidbody; `BoxContents` spawns the goods when the crate starts.
- A locked crate has no `BoxLogic`; its lock (`padLock`, with the crate in `crateParent`) is broken with the crowbar in the hand, and `padLock.BreakPadLock` sends `Open` to the crate (`BoxContents.Open`), which removes the crate's rigidbody and collider.
- A wreck (`abandonCar`) is spawned by `SpawnContinue` on a free wreck node of the road segment. Its spawn coroutine (`abandonCar.Start`) puts the engine parts and tyres it rolls on target transforms below the wreck, so they are children of the wreck until the player takes them; the boot's contents are spawned loose. `abandonCar` has no `Update`.

### Behavior

- An arrow (the character ▼ of the built-in Arial font as a `TextMesh`) appears above every crate that is not opened and lies free in the world, and above every wreck with at least one engine part or tyre still on it. Crates get a yellow arrow, locked crates a light blue one, wrecks an orange one.
- The arrow sits 0.4 units above the top of the object's renderers, faces the camera, bobs slowly, and grows with the distance so it keeps about the same size on the screen (at least 0.6 units high).
- It fades with the distance in steps of 5 % (`QolLootMarkersRules.Alpha`, 2.5 game units per metre): full up to 50 m, gone from 500 m, a step every 22.5 m; in Hard mode full up to 20 m, gone from 150 m, a step every 6.5 m. Below 3 m it is hidden.
- Locked crates get the same arrow. It disappears when the crate is opened or picked up, and when the last part or tyre is taken from the wreck; a wreck's boot is not counted.

### How it works

- `QolLootMarkers.Crate(this)` runs at the start of `BoxLogic.Update` for each crate and creates, moves, or hides the marker, a child named `NorasJalopyModsLootMarker` of the crate.
- `QolLootMarkers.LockedCrate(this)` runs at the start of `padLock.Update` and does the same for the lock's crate while it still has its rigidbody.
- `QolLootMarkers.Wreck(this)` runs at the start of `abandonCar.Start` and adds a `WreckMarker` component to the wreck; its `Update` checks once a second for `EngineComponent`s below the wreck and measures the wreck's top once.
- The markers are children of their object, so they disappear with the road segment.
- The game's fog (`GlobalFog`, an image effect of the player camera) colours the finished picture by the distance of what stands behind a marker, because a text writes no depth. The markers are therefore on layer 30, which the game does not use; the player camera leaves it out, and `MarkerCamera` (`src/Game/Loot/MarkerCamera.cs`), a second camera at the same place, draws only that layer on top of the finished picture. It runs only while a marker shows, the game is not paused, and the player's eyes are open.

## Scrapyard parts

Source: `src/Game/Loot/CheatScrapyardParts.cs`, `src/Game/Loot/CheatScrapyardParts.Patch.cs`.

- `ScrapYard.SpawnJunk` puts `Random.Range(2, 4)` parts (2 or 3) on the shelves: each on a random free slot of `spawnLocs`, each a random entry of `spawnCatalogue`; slot and entry are removed after use, so there is at most one part per slot. Each part is free (`isPurchased`), has a condition between 0 and 1, no fuel or water, and a random small charge.
- Scene data: 60 slots (two per shelf place, at least 1.73 m apart) and 148 catalogue entries (air filters, batteries, carburettors, engine blocks, fuel tanks, ignition coils, water tanks).
- Slot heights: 52 slots lie on two shelf-board heights (26 each); 4 sit 0.19 m below the boards and 4 are off the shelves. The game spawns every part as a dynamic body at the slot's position and rotation (`isTrigger = false`, `isKinematic = false`), all in one frame; with 2 or 3 parts they hardly ever touch.
- Scrapyard parts: all fills the shelf slots, half half of them; game is the game's 2 or 3. The count goes through `CheatScrapyardParts.ScrapCount` (the call `Random.Range(2, 4)`), which first removes the 8 slots that are not on a board height (a slot needs 10 others within 0.1 m height). Without that filter parts lay on the aisle floor and in mid-air. Putting the parts to sleep at their spawn point does not help: the slots lie above the boards and turn the parts on their side, so the parts stay in mid-air; they need the physics to settle.

## Crates always full

Source: `src/Game/Loot/CheatFullCrates.cs`, `src/Game/Loot/CheatFullCrates.Rules.cs`, `src/Game/Loot/CheatFullCrates.Patch.cs`.

Behavior of the mod Crates always full (`FullCrates`, Cheat > Loot) and the game code it relies on, from the code of game 1.0.

- Every box and crate along the road (cardboard and wooden, free and locked) carries `BoxContents`, which picks one kind of goods in `Start` (`rndContents`, 0 alcohol to 5 munitions) and then rolls the number in `SpawnContents`: `itemsInBox = Random.Range(0, slots.Length)`; if that is 0, a roll of 0..99 adds one when it is at most 75; if it is below the number of slots, another roll adds one when it is at most 50. So a crate holds from 0 to all of its slots. The goods are spawned into the slots in order, alcohol at most 6, 3, or 1 by the box size (`boxSize` 2, 1, 0), the other goods up to the number of slots.
- With the mod the first roll goes through `CheatFullCrates.ItemCount`, which returns the number of slots, so the crate is filled to the top (alcohol to its 6, 3, or 1). The game's roll and the two extra rolls are still drawn (`CheatFullCratesRules.Full` draws the extra rolls exactly when the game would), so the random sequence of the rest of the route, and with it the world, stays as without the mod. The kind of goods stays random.
- Hard mode caps the count afterwards ([world.md](world.md#hard-mode)): at 80 % (Hard) or 70 % (Hard+) of the slots the good uses, rounded down but at least one; with Crates always full, which Hard mode locks off, the cap would apply to the full count.
- In Hard+ one large crate in seven, locked ones included, holds a single engine repair kit instead of goods; the cap and the alcohol rule leave it alone.
- The count is rolled when a crate spawns, with the road segment it lies on; a switch takes effect for the crates of segments built after it.

## Wrecks: Wrecks hold every engine part, Fix: Error in wreck generation

Source: `src/Game/Loot/CheatWreckParts.cs`, `src/Game/Loot/CheatWreckParts.Patch.cs`, `src/Game/Loot/FixWreckBoot.cs`, `src/Game/Loot/FixWreckBoot.Patch.cs`.

- An abandoned wreck (`abandonCar`) rolls each engine part (engine, air filter, carburettor, ignition coil, fuel tank, battery, water tank) with `Random.Range(0, 101)`, plus 10 or 20 when the player's own part of that kind is worn, and spawns it above 75 (about a quarter). Tyres: one roll, plus 10 per free wheel holder of the player's car; above 25 one tyre, above 60 two, 80 three, 90 four, 95 five. The boot (`SpawnBoot`) has its own roll.
- Wrecks hold every engine part returns 101 for the part rolls and 93 for the tyre roll (exactly four tyres); conditions, models, fuel, and the boot stay random. `abandonCar.SpawnTyre` picks the tyre prefab once (`Random.Range(0, tyres.Length)`) and spawns every tyre of the wreck from it, so all tyres of one wreck are of the same kind and hardness already in the game; the mod keeps that.
- The boot has a bug of the game (code and prefab data): each boot item rolls `n = Random.Range(0, bootSpawns.Length) + paintDecalSpawnModifier` (27 boot spawns, modifier 5, so 5..31) and takes a paint can or decal for `n > bootSpawns.Length`, else `bootSpawns[n]`. Nine of the ten compares use `>` (only one uses `>=`), so `n == 27` throws an `IndexOutOfRangeException` in `abandonCar.SpawnBoot` (about 1 in 27 per item, roughly one wreck in 16). The wreck's start coroutine stops there: later boot items, `SpawnTyre`, and `SetLicensePlate` are skipped, so the wreck has no tyres and keeps the prefab's plate. Side effect of the modifier: the first five boot spawns (the first copies of five trade goods) never appear.
- [Hard mode](world.md#hard-mode) sets the number of wrecks (chance and wrecks per route, set when the game scene starts) and makes sure every wreck holds at least one engine part: when the roll gave none, one missing part is spawned through its own `Spawn<Part>` method with the roll forced (`BigHardMode.BeforeWreckBoot`, `CheatWreckParts.Force`); Wrecks hold every engine part is locked there.
- Fix: Error in wreck generation (`WreckBootFix`, Stability & Fix > Loot): the length in the nine faulty compares goes through `FixWreckBoot.BootLength`, which returns one less with the fix, so `n == 27` gives a paint can or decal as at the tenth compare. Wrecks hold every engine part requires it: the app switches it on and keeps it on while Wrecks hold every engine part is on, and the mod applies the fix with either switch.

## Fix: Empty crate does not unfold when opened

Source: `src/Game/Loot/FixEmptyCrate.cs`, `src/Game/Loot/FixEmptyCrate.Rules.cs`, `src/Game/Loot/FixEmptyCrate.Patch.cs`.

Game behavior behind the mod Fix: Empty crate does not unfold when opened (`EmptyCrateFix`), from the code of game 1.0.

- A crate has an `Animator` on its root with the parameters `Open` and `Die`. `Open` is set when the opening starts (`BoxLogic.Trigger`, or `BoxContents.Open` for a locked crate whose lock was broken). `Die` unfolds the crate; the only place that sets it is `BoxContents.RemoveContent`, which `ObjectPickup.PickUp` calls for each item taken out and which sets `Die` when `spawnedItems` is 0 afterwards.
- `BoxContents.SpawnContents` rolls the number of items at random, 0 included, and counts the spawned ones in `spawnedItems`. A crate that holds no item never reaches `RemoveContent`, so after it is opened (`BoxLogic.debugOpen`, set in `BoxLogic.Update` once `openTimer` reaches 0.7) it never unfolds, while a crate with items unfolds when the last one is taken.
- Opening a free crate is not one animation: `BoxLogic.Trigger` (the click) sets `Open` and the lid starts to open, `openTimer` runs up only while the button is held, and letting go before 0.7 s stops the opening (`BoxLogic.StopOpen` resets the timer and `Open`). The moment the crate is open is the update that sets `debugOpen`. A locked crate is opened by the crowbar: held 0.7 s, the lock breaks, and `padLock.BreakPadLock` calls `BoxContents.Open`, which sets `Open` only then. The opening state of the crate's animator keeps playing after that moment.
- With the fix `FixEmptyCrate.Before` and `FixEmptyCrate.After` wrap `BoxLogic.Update` and notice the update that sets `debugOpen`; `FixEmptyCrate.Opened` follows `BoxContents.Open`. If the crate holds no items (`spawnedItems` 0) and `Die` is not set, an `EmptyCrateUnfolder` waits until the animator's opening state has played to its end (entered, no transition running, normalized time 1; for a locked crate after the transition into it) and sets `Die` then, at the latest 4 s after opening (the opening clip of a free crate lasts 2.46 s from the click, so it unfolds about 1.75 s after the crate counts as open; a locked crate's lasts 0.96 s from the broken lock); so the crate unfolds after its opening, as a crate does whose last item was taken.
