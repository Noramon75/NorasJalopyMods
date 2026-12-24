# Game

Mods of the game as a program, its start and its window (`src/Game/Game`): Game keeps running in the background. Facts are derived from the code of game 1.0.

## Game keeps running in the background

Source: `src/Game/Game/QolRunInBackground.cs`, `src/Game/Game/QolRunInBackground.Info.cs`.

- The engine stops its loop while another window is in front (`Application.runInBackground` is off in the game). With the mod (`RunInBackground`, QoL > Game) an object that outlives the scenes sets it, from the language page on (`LanguagePage`, a prefix of `TitleFadeIn.Start`), and puts the game's value back when the mod is switched off.
- Only the loop goes on: keys and mouse reach the game only while its window is in front.
