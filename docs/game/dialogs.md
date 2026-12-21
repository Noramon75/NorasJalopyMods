# Dialogs

Mods of the characters' dialog lines (`src/Game/Dialogs`): Dialogs continue by themselves, Dialogs hidden, and the dialog log. Facts are derived from the code of game 1.0.

## How the game shows a line

- One speech bubble for every speaker: `Director.dialogueBubble` with its tail (`dialogueBubbleTail`, `SpeechBubbleTail`) and `Director.dialogueHolder`, a `UILabel` with `DialogueStuffs` (the speaker's name in `_nameHolder`, the click icon in `spriteHolder`). `Director.BubbleOn` or `YellBubbleOn` shows it; the speaker then sets `DialogueStuffs.word` and calls `StartTypeText`.
- `StartTypeText` sets `DragRigidbody.inputRestrict`: while it is set the player cannot pick up or use anything. `DialogueStuffs.TypeText` writes the line letter by letter (`letterPause`; holding the click key writes the rest at once) with a short random sound per letter and sends `TextFinished` to the speaker 0.2 s after the last letter.
- There is no central dialog manager: each speaker (the uncle `UncleLogic`, the tutorial `Scene1_Logic`, the motel `MotelLogic`, its guests `doorKnocking`, the border guard `BorderLogic`, the shops `Shop`, the Laika dealer `LaikaBuilding`) runs its own coroutine. Once its line is typed it calls `DialogueStuffs.LeftClickAnim` (a mouse icon at the bottom right, sprites 0 and 1 of `DialogueStuffs.sprites` alternating) and polls `Input.GetButtonDown("Fire1")` or the two dialog keys of the key binding page until the player clicks; then it releases the input (`StopInputRestrict`), clears the bubble, stops the icon (`LeftClickAnimStop`), and goes on with the next line. A finished line waits for that click without any time limit.
- What waits for the lines: the uncle's tutorial and story steps (giving the key and the start money, boarding, the motel, the sleep), the border's papers and search, the uncle's walk to the motel room after paying. Paying the motel, the guests' cash, border fines, the route choice at the border, and a shop's refusal are decided in code, whatever the lines say.

## Dialogs continue by themselves

Source: `src/Game/Dialogs/QolAutoDialogs.cs`, `src/Game/Dialogs/QolAutoDialogs.Patch.cs`.

QoL > Dialogs, switch `AutoDialogs`. A finished line continues by itself after 5 seconds, as if the player had clicked; a click still continues it at once.

- Every `Input.GetButtonDown("Fire1")` in the speakers listed above and their coroutines (100 in game 1.0, 93 of them in the tutorial) goes through `QolAutoDialogs.Click`, which returns the player's click, or true once the click icon has been showing for 5 seconds. The wait runs in game time, so a paused game does not advance a line. Waits for other actions (dropping an item, a right click) show other icons and are not affected.
- The debug console's `ui dialogs <seconds>` sets a shorter wait for tests, whether or not the mod is on ([dev-console.md](../dev-console.md)).

## Dialogs hidden

Source: `src/Game/Dialogs/QolNoDialogs.cs`, `src/Game/Dialogs/QolNoDialogs.Patch.cs`.

QoL > Dialogs, one switch per speaker: `NoDialogs.Uncle` (the uncle, also in the tutorial and when he complains; warning: the story and the tutorial's instructions are not shown), `NoDialogs.Reception` (the motel receptionist), `NoDialogs.Guests` (the motel guests' answers to a knock), `NoDialogs.Border` (the border guard), `NoDialogs.Shops` (the shopkeepers of the markets and petrol stations), `NoDialogs.LaikaDealer` (also the Laika fan's offer line: his question comes at once, [economy.md](economy.md#laika-fan)). A switched-off speaker's lines still run, so everything that waits for them goes on: the line is typed at once without letter sounds, its bubble, text, tail, and click icon stay invisible, the speaker's voice is not played, and the line continues after 0.1 s (through Dialogs continue by themselves, whatever its own switch).

- After every `Director.BubbleOn` and `YellBubbleOn` in the speakers' code (107 in game 1.0, 99 of them in the tutorial) the patch calls `QolNoDialogs.Bubble` with the speaker's kind; it decides whether the line is hidden and keeps that until the next bubble. A hidden line clears `DialogueStuffs.sound[0]` (no letter sounds; the next `BubbleOn` fills it again), sets the private `letterPauseOriginal` to 0 (typed at once; restored for the next shown line), and stops the bubble's pop sound. A component on the `Director` (`NoDialogsView`) keeps the text scaled to 0 and the bubble's widgets, the tail's `LineRenderer`, and the click icon's `SpriteRenderer` switched off after every frame, as the game scales the text in and turns its labels on again (`BubbleOnFollowUp`); after the hidden line it switches them back on.
- Voices: `UncleLogic.AudioSpeech` returns at once while a line is hidden; in `MotelLogic`, `BorderLogic`, `Shop`, and `LaikaBuilding` the first `AudioSource.Play()` after a `StartTypeText` goes through `QolNoDialogs.Voice`.
- Hints instead of lines that ask for something, as white notes in the upper centre like Route info (shown again at the earliest after 8 s): with the border guard hidden, his greeting that asks for the papers (`ba_gen_greet_01`, `BorderLogic.PapersPlease`) gives "Hand over your passport at the guard's window.", his fine lines (`ba_gen_journ_15`, `24`, `33`) give "Fine to pay: hold your wallet and click the guard's window." and his route line (`ba_gen_journ_19`, `BorderLogic.NeedToSelectRoute`) gives "Choose a route in the travel book first."; with the shopkeepers hidden, "not enough money" (`sk_shp_nomny_01..03`, `Shop.ShopInsufficientFunds`, when the shop's cash is less than what it would pay) gives "The shop does not have enough money for that."; its refusal of an item it does not buy (`sk_nonesell_01..03`, `Shop.NoneSellable`) gives "The shop does not buy that." The patch passes these `Language.Get(key, "Speech")` calls (10 in `BorderLogic`, 6 in `Shop`) through `QolNoDialogs.BorderLine` and `ShopLine`, so the note comes when the line would.
- What still works without the lines: paying the motel takes one click on the reception with the wallet in the hand (`MotelLogic.Trigger`), as soon as the hidden greeting has passed; the guests' money slides under the door when they answer (`doorKnocking`), whether their line shows or not; fines are paid with the wallet at the guard's window (`BorderLogic.ActionRelay`).

## Dialog log

Source: `src/Game/Dialogs/AutoDialogLog.cs`, `src/Game/Dialogs/AutoDialogLog.Patch.cs`.

Active without a switch and without a `mods.ini` key, so it does not count as an active mod. It writes every line a character says to the log, so a log shows which line came and which value it named, for example the border's goods count and fine.

- The prefix `AutoDialogLog.Line(this)` in `DialogueStuffs.StartTypeText` reads the finished line from `DialogueStuffs.word`; every speaker above passes its lines through it.
- The speakers build their lines from the game's texts (`Language.Get(key, sheet)`) joined with numbers and names: the border guard's goods line is the text `ba_gen_journ_13`, the count, and `ba_gen_journ_29`. The log finds the keys back by searching the current language's texts (every sheet, texts of three or more characters, the longest first) in the line; what no text covers, without NGUI's markup such as `[b]`, are the values: `dialog: message id: ba_gen_journ_13, ba_gen_journ_29; values: [2]`. A line no text matches has the id `-` and the whole line as its value.
- The line is written at level Debug ("Debug messages & logs"); without it nothing is searched. The debug console build writes it to its output as well ([dev-console.md](../dev-console.md)).
