# Motel, scrapyard, and wrecks

Game behavior behind the mods Always room 1A, Motel guests give money, Scrapyard parts, and Wrecks with all engine parts, derived from the code and the scene data of game 1.0 (2026-11-28). Not yet checked in game.

## Motel

- The motel (`MotelLogic`, one in the game data) has five rooms; `roomKey`, `roomDoors`, `roomBeds`, `doorNodes`, and `roomNodes` list them in the order 1A, 1B, 2A, 2B, 2C (scene: `Motel_Key_1_A` …). The start coroutine picks `roomNumber = Random.Range(0, roomKey.Length)` until the room is paid; the room is saved (`motelRoomAssigned`), and `WakeUpInTown` uses the saved room or, without one, another random roll. Always room 1A turns both rolls into 0.
- Guests: `MotelLogic.SetGuests` rolls `Random.Range(0, 100)` for every door but the player's, at the start and after every load: up to 20 the guest is shady, 21 to 75 angry, above that silent. Knocking (`doorKnocking`) on a shady guest's door once gives money (`SlideCashUnderDoor`, 20 to 45 by route level), later knocks annoy; an angry guest always annoys. Annoyed guests (`Director.guestAnnoyance`) raise the chance of a border search by 5 % each.
- Motel guests give money: always makes every guest shady (roll 0); never turns shady guests silent (roll 99), not angry, so the border search chance does not rise; at random is the game.

## Scrapyard

- `ScrapYard.SpawnJunk` puts `Random.Range(2, 4)` parts (2 or 3) on the shelves: each on a random free slot of `spawnLocs`, each a random entry of `spawnCatalogue`; slot and entry are removed after use, so there is at most one part per slot. Each part is free (`isPurchased`), has a condition between 0 and 1, no fuel or water, and a random small charge.
- Scene data: 60 slots (two per shelf place, at least 1.73 m apart) and 148 catalogue entries (air filters, batteries, carburettors, engine blocks, fuel tanks, ignition coils, water tanks).
- Scrapyard parts: all slots fills the 60 slots, half of the slots 30; game is the game's 2 or 3. The count goes through `Loot.ScrapCount` (the call `Random.Range(2, 4)`).

## Wrecks

- An abandoned wreck (`abandonCar`) rolls each engine part (engine, air filter, carburettor, ignition coil, fuel tank, battery, water tank) with `Random.Range(0, 101)`, plus 10 or 20 when the player's own part of that kind is worn, and spawns it above 75 (about a quarter). Tyres: one roll, plus 10 per free wheel holder of the player's car; above 25 one tyre, above 60 two, 80 three, 90 four, 95 five. The boot (`SpawnBoot`) has its own roll.
- Wrecks with all engine parts returns 101 for the part rolls and 93 for the tyre roll (exactly four tyres); conditions, models, fuel, and the boot stay random.
