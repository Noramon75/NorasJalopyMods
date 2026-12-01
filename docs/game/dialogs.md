# Dialogs

Mods of the characters' dialog lines (`src/Game/Dialogs`): Auto dialogs. Facts are derived from the code of game 1.0.

## How the game shows a line

- One speech bubble for every speaker: `Director.dialogueBubble` with its tail (`dialogueBubbleTail`, `SpeechBubbleTail`) and `Director.dialogueHolder`, a `UILabel` with `DialogueStuffs` (the speaker's name in `_nameHolder`, the click icon in `spriteHolder`). `Director.BubbleOn` or `YellBubbleOn` shows it; the speaker then sets `DialogueStuffs.word` and calls `StartTypeText`.
- `StartTypeText` sets `DragRigidbody.inputRestrict`: while it is set the player cannot pick up or use anything. `DialogueStuffs.TypeText` writes the line letter by letter (`letterPause`; holding the click key writes the rest at once) with a short random sound per letter and sends `TextFinished` to the speaker 0.2 s after the last letter.
- There is no central dialog manager: each speaker (the uncle `UncleLogic`, the tutorial `Scene1_Logic`, the motel `MotelLogic`, its guests `doorKnocking`, the border guard `BorderLogic`, the shops `Shop`, the Laika dealer `LaikaBuilding`) runs its own coroutine. Once its line is typed it calls `DialogueStuffs.LeftClickAnim` (a mouse icon at the bottom right, sprites 0 and 1 of `DialogueStuffs.sprites` alternating) and polls `Input.GetButtonDown("Fire1")` or the two dialog keys of the key binding page until the player clicks; then it releases the input (`StopInputRestrict`), clears the bubble, stops the icon (`LeftClickAnimStop`), and goes on with the next line. A finished line waits for that click without any time limit.
- What waits for the lines: the uncle's tutorial and story steps (giving the key and the start money, boarding, the motel, the sleep), the border's papers and search, the uncle's walk to the motel room after paying. Paying the motel, the guests' cash, border fines, the route choice at the border, and a shop's refusal are decided in code, whatever the lines say.

## Auto dialogs

Source: `src/Game/Dialogs/QolAutoDialogs.cs`, `src/Game/Dialogs/QolAutoDialogs.Patch.cs`.

QoL > Dialogs, switch `AutoDialogs`. A finished line continues by itself after 5 seconds, as if the player had clicked; a click still continues it at once.

- Every `Input.GetButtonDown("Fire1")` in the speakers listed above and their coroutines (100 in game 1.0, 93 of them in the tutorial) goes through `QolAutoDialogs.Click`, which returns the player's click, or true once the click icon has been showing for 5 seconds. The wait runs in game time, so a paused game does not advance a line. Waits for other actions (dropping an item, a right click) show other icons and are not affected.
- The debug console's `dialogs <seconds>` sets a shorter wait for tests, whether or not the mod is on ([dev-console.md](../dev-console.md)).
