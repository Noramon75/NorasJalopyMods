# Motel, scrapyard, and wrecks

Game behavior behind the mods Always room 1A, Motel guests give money, Scrapyard parts, Scrapyard gate always works, and Fully stocked wrecks, derived from the code and the scene data of game 1.0 (2026-11-28). In game (user, test 6, 2026-11-28, game 1.0): the scrapyard parts are accepted as they are (a few lie on the floor, which the user finds normal for a scrapyard). Not checked in game: Always room 1A, Motel guests give money, Scrapyard gate always works, and Fully stocked wrecks.

## Motel

- The motel (`MotelLogic`, one in the game data) has five rooms; `roomKey`, `roomDoors`, `roomBeds`, `doorNodes`, and `roomNodes` list them in the order 1A, 1B, 2A, 2B, 2C (scene: `Motel_Key_1_A` …). The start coroutine picks `roomNumber = Random.Range(0, roomKey.Length)` until the room is paid; the room is saved (`motelRoomAssigned`), and `WakeUpInTown` uses the saved room or, without one, another random roll. Always room 1A turns both rolls into 0.
- Guests: `MotelLogic.SetGuests` rolls `Random.Range(0, 100)` for every door but the player's, at the start and after every load: up to 20 the guest is shady, 21 to 75 angry, above that silent. Knocking (`doorKnocking`) on a shady guest's door once gives money (`SlideCashUnderDoor`, 20 to 45 by route level), later knocks annoy; an angry guest always annoys. Annoyed guests (`Director.guestAnnoyance`) raise the chance of a border search by 5 % each.
- Motel guests give money: always makes every guest shady (roll 0); never turns shady guests silent (roll 99), not angry, so the border search chance does not rise; at random is the game.

## Scrapyard

- `ScrapYard.SpawnJunk` puts `Random.Range(2, 4)` parts (2 or 3) on the shelves: each on a random free slot of `spawnLocs`, each a random entry of `spawnCatalogue`; slot and entry are removed after use, so there is at most one part per slot. Each part is free (`isPurchased`), has a condition between 0 and 1, no fuel or water, and a random small charge.
- Scene data: 60 slots (two per shelf place, at least 1.73 m apart) and 148 catalogue entries (air filters, batteries, carburettors, engine blocks, fuel tanks, ignition coils, water tanks).
- Slot heights: 52 slots lie on two shelf-board heights (26 each); 4 sit 0.19 m below the boards and 4 are off the shelves. The game spawns every part as a dynamic body at the slot's position and rotation (`isTrigger = false`, `isKinematic = false`), all in one frame; with 2 or 3 parts they hardly ever touch.
- Scrapyard parts: all fills the shelf slots, half half of them; game is the game's 2 or 3. The count goes through `Loot.ScrapCount` (the call `Random.Range(2, 4)`), which first removes the 8 slots that are not on a board height (a slot needs 10 others within 0.1 m height). In game (user, 2026-11-28, before that filter) parts lay on the aisle floor and in mid-air. Putting the parts to sleep at their spawn point was tried and dropped (test 6, 2026-11-28): the slots lie above the boards and turn the parts on their side, so the parts stayed in mid-air; they need the physics to settle.

## Scrapyard gate

- At the entrance a gate needs four mounted parts: fuel tank, battery, engine, carburettor (`ScrapYard.gateGasTank`, `gateBattery`, `gateEngine`, `gateCarburettor`, held by `HoldingLogic`). The lever opens it (`CancelTransaction`) when all four are there, the fuel is at least 1, the charge at least 1, and every condition above 0; `GateOpen` uses 1 fuel and 10 charge. The scene values are full (condition 3 of 3, fuel 1.0, charge 100); there is no water tank.
- `ScrapYard.DefineLockSystem` breaks one thing at random with `Random.Range(0, 8)`: no fuel, no charge, fuel tank, battery, carburettor, or engine missing, engine or carburettor at condition 0 (its case 8 is never rolled).
- Scrapyard gate always works: the roll goes through `Loot.GateLock`, which returns a value that matches no case and gives the four parts what one opening needs, as the user asked (2026-11-28): condition 1, 1 litre fuel, 10 % charge.

## Wrecks

- An abandoned wreck (`abandonCar`) rolls each engine part (engine, air filter, carburettor, ignition coil, fuel tank, battery, water tank) with `Random.Range(0, 101)`, plus 10 or 20 when the player's own part of that kind is worn, and spawns it above 75 (about a quarter). Tyres: one roll, plus 10 per free wheel holder of the player's car; above 25 one tyre, above 60 two, 80 three, 90 four, 95 five. The boot (`SpawnBoot`) has its own roll.
- Fully stocked wrecks returns 101 for the part rolls and 93 for the tyre roll (exactly four tyres); conditions, models, fuel, and the boot stay random. `abandonCar.SpawnTyre` picks the tyre prefab once (`Random.Range(0, tyres.Length)`) and spawns every tyre of the wreck from it, so all tyres of one wreck are of the same kind and hardness already in the game; the mod keeps that (user's wish, test 6, 2026-11-28).
