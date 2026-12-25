# Motel

Mods of the motel (`src/Game/Motel`): Motel room, Motel prices stable per town, Newspaper in every language, Fix: Motel sign in the wrong language, Fix: No newspaper in the morning, and Motel guests give money ("???" acts at the motel doors too; it is in [world.md](world.md)). Facts are derived from the code and the scene data of game 1.0.

## The motel in the game

- Guests: `MotelLogic.SetGuests` rolls `Random.Range(0, 100)` for every door but the player's, at the start and after every load: up to 20 the guest is shady, 21 to 75 angry, above that silent. Knocking (`doorKnocking`) on a shady guest's door once gives money (`SlideCashUnderDoor`, 20 to 45 by route level), later knocks annoy; an angry guest always annoys. Annoyed guests (`Director.guestAnnoyance`) raise the chance of a border search by 5 % each.
- Room price: one motel prefab (`Motel_01`, `MotelLogic.roomPrice` 20 in the scene data) for every town. `Hub_CitySpawn` calls `MotelLogic.SetMotelPrice` once when it spawns the town (on the way into it, and again after a load there), which adds 5 per `RouteGenerator.routeLevel` above 1 (level 2 +5 up to level 6 +25; levels 0 and 1 add nothing) and sets the sign's two lines in the language of that level. `routeLevel` is the town the leg started from (see [route.md](route.md)), so the price follows the town the player came from, not the town the motel stands in: on the way out Dresden 20, Sturovo 20, Letenye 25, Dubrovnik 30, Malko Tarnovo 35, Istanbul 40; after the night in Istanbul `routeLevel` is 6, so on the way home Malko Tarnovo 45, Dubrovnik 40, Letenye 35, Sturovo 30, Dresden 25. The sign speaks the language of the previous town (Sturovo German, Letenye Czech, ...; on the way home the town ahead's; Dresden on the way out keeps the prefab's text; in German both lines are empty in every town), see [Fix: Motel sign in the wrong language](#fix-motel-sign-in-the-wrong-language). [Motel prices stable per town](#motel-prices-stable-per-town) gives every town its price of the way out in both directions. After the night, the town is spawned again with the next `routeLevel`, so the sign in the morning already shows the next price. Hard+ multiplies the price by 1.5, rounded half up ([world.md](world.md)).
- Knocking: `doorKnocking.Trigger` knocks when the door is locked and closed (an unlocked or open door is opened or closed instead) and its private `knockTimerRestrict` is off: it plays `knockAudio`, starts the restriction, and lets the guest answer by `personalityType` (1 shady, 2 angry, 0 silent).

## Motel room

Source: `src/Game/Motel/QolMotelRoom.cs`, `src/Game/Motel/QolMotelRoom.Patch.cs`, `src/Game/Motel/QolMotelRoom.Rules.cs`.

- The motel (`MotelLogic`, one in the game data) has five rooms; `roomKey`, `roomDoors`, `roomBeds`, `doorNodes`, and `roomNodes` list them in the order 1A, 1B, 2A, 2B, 2C (scene: `Motel_Key_1_A` …). The start coroutine picks `roomNumber = Random.Range(0, roomKey.Length)` until the room is paid; the room is saved (`motelRoomAssigned`), and `WakeUpInTown` uses the saved room or, without one, another random roll. Motel room (`MotelRoom`: `game`, or a room `1a`, `1b`, `2a`, `2b`, `2c`) turns both rolls into the chosen room's index; in the app a switch with a list, in the in-game menu a slider. The earlier switch Always room 1A (`MotelRoom1A=1`) is read as `MotelRoom=1a`.

## Motel prices stable per town

Source: `src/Game/Motel/QolStableMotelPrices.cs`, `src/Game/Motel/QolStableMotelPrices.Patch.cs`, `src/Game/Motel/QolStableMotelPrices.Rules.cs`.

- A prefix of `MotelLogic.SetMotelPrice` changes `roomPrice` by the town's surcharge minus the one the game is about to add, so after the game's addition the price is the town's: the game's surcharge for `routeLevel` is 5 per level above 1 (levels 2 to 6), the town's is 5 per country above 2 (`countryHUBCode` of the motel's root: Letenye 5, Dubrovnik 10, Malko Tarnovo 15, Istanbul 20). On the way out the two are equal and nothing changes; on the way home the motels cost Malko Tarnovo 35, Dubrovnik 30, Letenye 25, Sturovo 20, Dresden 20.
- The prefix also writes the sign's price, since the game writes it only at levels 2 to 6.
- Hard mode requires it in both levels ([world.md](world.md)); Hard+'s postfix (times 1.5) runs after the game's method and so raises the town's price.
- It acts when the game builds a town, so a motel already standing keeps its price until the town is built again.
- With debug messages on, the line starts with `Motel prices stable per town:`.

## Newspaper in every language

Source: `src/Game/Motel/QolNewspaperLanguages.cs`, `src/Game/Motel/QolNewspaperLanguages.Patch.cs`, `src/Game/Motel/QolNewspaperLanguages.Rules.cs`.

- The motel has a newspaper (`Newspaper`, its headline is the `title` TextMeshPro). Its `Start` coroutine destroys the whole object when `Language.CurrentLanguage()` is not English, although all 180 headlines (`nws_*`, sheet `Inspector_UI`, per economy state, route level, and good) exist in every language. In English the headline is set by `EconomyState1` to `EconomyState6` (and the `_FromStart` variants for a morning at the motel) from the economy state and the route level.
- A headline sets the text and also `fontSize[i]` and `characterSpacing[i]`, tuned per headline for the English text; this TextMeshPro version (`Assembly-CSharp-firstpass`) has no auto-sizing, only `fontSize`, `lineLength` (the wrap width), `bounds` (the mesh), and `ForceMeshUpdate`.
- The mod: the `Object.Destroy` of that language check goes through `QolNewspaperLanguages.Keep`, which skips it. Every `Language.Get` of the twelve headline methods goes through `QolNewspaperLanguages.Headline`, which remembers the key, and a postfix of each method calls `QolNewspaperLanguages.Fit`. For a language other than English, `Fit` measures the English text of the key (`EN_Inspector_UI`, read once) at the game's size as the box, then the translation, and shrinks `fontSize` (at most 8 attempts, never below half the game's size) until the translation takes no more width and height than the English text times `QolNewspaperLanguages.Slack` (1). The debug console's `item newspaper` shows the paper's measurements and sets the factor live ([dev-console.md](../dev-console.md)).
- Letters the title's font lacks are written as their base letter where the font has it, as on the motel sign (the same rule as [Fix: Motel sign in the wrong language](#fix-motel-sign-in-the-wrong-language)); scripts it lacks entirely stay as the font's missing-glyph mark.
- The newspaper belongs to the motel scene, so the mod acts when the next scene is built. In English nothing changes.
- Hard mode requires the mod and keeps the newspaper also when it is lifted; picking the newspaper up tells the banned goods ([world.md](world.md#hard-mode)).
- With debug messages on, the lines start with `Newspaper in every language:`.

## Fix: Motel sign in the wrong language

Source: `src/Game/Motel/FixMotelSign.cs`, `src/Game/Motel/FixMotelSign.Patch.cs`.

- A postfix of `MotelLogic.SetMotelPrice` writes the sign's two lines (`motelPriceText`) again with the texts of the town's own country: `Hub_CitySpawn.countryHUBCode` of the town the motel belongs to (its `transform.root`, as `BedLogic` finds it), 1 Germany to 6 Turkey, the same numbering as the game's branches (`motel_price_ger_01`/`_02` up to `motel_price_turk_01`/`_02`, sheet `Inspector_UI`). The price is left as it is.
- The German sheet (`DE_Inspector_UI`) has every `motel_price_*` entry empty, so in German the game's lines are blank. A line the current sheet leaves empty (or lacks) is taken from the English sheet (`Resources/Languages/EN_Inspector_UI`, read once like `Language.DoSwitch` reads a sheet); its texts are the country's own words, the same in every language.
- The sign's font lacks some letters of these texts (the "ć" of Dubrovnik's "noćenju", shown as the font's missing-glyph mark in the game); a letter the font (`TextMeshProFont.characterDictionary`) lacks is written as its base letter when the font has that one.
- It acts when the game builds a town, so a motel already standing keeps its sign until the town is built again.
- With debug messages on, the line starts with `Fix: Motel sign in the wrong language:`.

## Fix: No newspaper in the morning

Source: `src/Game/Motel/FixMorningNewspaper.cs`, `src/Game/Motel/FixMorningNewspaper.Patch.cs`.

Game behavior behind the mod Fix: No newspaper in the morning (`MorningNewspaperFix`), from the code of game 1.0.

- While the player sleeps, `BedLogic.Trigger` moves the town to the world's origin and takes the car, the player, and everything that belongs to the town along. A dropped item belongs to nothing (`ObjectPickup.ThrowLogic` clears its parent) and stays at the old place, so a newspaper read and dropped in the evening is gone in the morning.
- `Newspaper.Start` sets the headline once, 2.5 s after the newspaper appears, with separate texts for the morning (`EconomyState1_FromStart` and its siblings). An untouched newspaper therefore keeps the evening's headline overnight.
- With the fix, `FixMorningNewspaper.Appears` keeps an inactive copy of every new motel newspaper at its place, as a part of the motel. When the player opens the eyes (`mainMenu.WakeUpGeneric` in `BedLogic.Trigger`) the copy becomes the new newspaper, and an old one still at its place is removed. A newspaper in the hands, the boot, or a storage stays there.
- Only the newspaper is renewed; other items left on the ground overnight stay behind as in the game. Outside English the newspaper exists only with Newspaper in every language or Hard mode.

## Motel guests give money

Source: `src/Game/Motel/CheatMotelGuestMoney.cs`, `src/Game/Motel/CheatMotelGuestMoney.Patch.cs`.

- Motel guests give money: always makes every guest shady (roll 0); never turns shady guests silent (roll 99), not angry, so the border search chance does not rise; at random is the game.
- [Hard mode](world.md#hard-mode) locks the mod: in Hard the guests are as the game rolls them and a shady guest's cash is halved (rounded down, `BigHardMode.AfterCashSlid`, the note's text too); in Hard+ it counts as never.
