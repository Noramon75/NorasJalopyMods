# Motel

Mods of the motel (`src/Game/Motel`): Always room 1A and Motel guests give money ("???" acts at the motel doors too; it is in [world.md](world.md)). Facts are derived from the code and the scene data of game 1.0 unless a check in game is named. Not checked in game: Always room 1A and Motel guests give money.

## The motel in the game

- Guests: `MotelLogic.SetGuests` rolls `Random.Range(0, 100)` for every door but the player's, at the start and after every load: up to 20 the guest is shady, 21 to 75 angry, above that silent. Knocking (`doorKnocking`) on a shady guest's door once gives money (`SlideCashUnderDoor`, 20 to 45 by route level), later knocks annoy; an angry guest always annoys. Annoyed guests (`Director.guestAnnoyance`) raise the chance of a border search by 5 % each.
- Knocking: `doorKnocking.Trigger` knocks when the door is locked and closed (an unlocked or open door is opened or closed instead) and its private `knockTimerRestrict` is off: it plays `knockAudio`, starts the restriction, and lets the guest answer by `personalityType` (1 shady, 2 angry, 0 silent).

## Always room 1A

Source: `src/Game/Motel/QolMotelRoom1A.cs`, `src/Game/Motel/QolMotelRoom1A.Patch.cs`.

- The motel (`MotelLogic`, one in the game data) has five rooms; `roomKey`, `roomDoors`, `roomBeds`, `doorNodes`, and `roomNodes` list them in the order 1A, 1B, 2A, 2B, 2C (scene: `Motel_Key_1_A` …). The start coroutine picks `roomNumber = Random.Range(0, roomKey.Length)` until the room is paid; the room is saved (`motelRoomAssigned`), and `WakeUpInTown` uses the saved room or, without one, another random roll. Always room 1A turns both rolls into 0.

## Motel guests give money

Source: `src/Game/Motel/CheatMotelGuestMoney.cs`, `src/Game/Motel/CheatMotelGuestMoney.Patch.cs`.

- Motel guests give money: always makes every guest shady (roll 0); never turns shady guests silent (roll 99), not angry, so the border search chance does not rise; at random is the game.
