# Motel

Mods of the motel (`src/Game/Motel`): Always room 1A, Motel guests give money, and "???". Facts are derived from the code and the scene data of game 1.0 unless a check in game is named. Not checked in game: Always room 1A and Motel guests give money.

## The motel in the game

- Guests: `MotelLogic.SetGuests` rolls `Random.Range(0, 100)` for every door but the player's, at the start and after every load: up to 20 the guest is shady, 21 to 75 angry, above that silent. Knocking (`doorKnocking`) on a shady guest's door once gives money (`SlideCashUnderDoor`, 20 to 45 by route level), later knocks annoy; an angry guest always annoys. Annoyed guests (`Director.guestAnnoyance`) raise the chance of a border search by 5 % each.
- Knocking: `doorKnocking.Trigger` knocks when the door is locked and closed (an unlocked or open door is opened or closed instead) and its private `knockTimerRestrict` is off: it plays `knockAudio`, starts the restriction, and lets the guest answer by `personalityType` (1 shady, 2 angry, 0 silent).

## Always room 1A

Source: `src/Game/Motel/QolMotelRoom1A.cs`, `src/Game/Motel/QolMotelRoom1A.Patch.cs`.

- The motel (`MotelLogic`, one in the game data) has five rooms; `roomKey`, `roomDoors`, `roomBeds`, `doorNodes`, and `roomNodes` list them in the order 1A, 1B, 2A, 2B, 2C (scene: `Motel_Key_1_A` …). The start coroutine picks `roomNumber = Random.Range(0, roomKey.Length)` until the room is paid; the room is saved (`motelRoomAssigned`), and `WakeUpInTown` uses the saved room or, without one, another random roll. Always room 1A turns both rolls into 0.

## Motel guests give money

Source: `src/Game/Motel/CheatMotelGuestMoney.cs`, `src/Game/Motel/CheatMotelGuestMoney.Patch.cs`. The app lists it in the category Money, with the other money mods of [economy.md](economy.md).

- Motel guests give money: always makes every guest shady (roll 0); never turns shady guests silent (roll 99), not angry, so the border search chance does not rise; at random is the game.

## ???

Source: `src/Game/Motel/GfxMotelNeighbours.cs`, `src/Game/Motel/GfxMotelNeighbours.Patch.cs`.

- "???" (`MotelNeighbours`, Graphics & Sound > Sounds): a prefix `GfxMotelNeighbours.BeforeKnock` on `doorKnocking.Trigger` rolls once per door, at its first knock, whether its guests are busy (a chance of 1 in 20), for every door other than the player's room (`MotelLogic.roomNumber`, chosen when the motel starts, so known before check-in; the `doorKnocking` sits two levels above `roomDoors[i]`). Like the guest types, the result stays for that door until the game is loaded again or another motel is reached (new door objects). At every knock on a busy door `personalityType` is 0 for that knock, so nobody answers and no money comes, and 0.9 s after the knock (just before the 1.0 s knock sound ends) the door's `AudioSource` plays `CarPerformance.shakeSFX` (`178847__j1987__squeeks`, the car's springy squeak when its load changes) three times. The guest's own type comes back in the next frame.
