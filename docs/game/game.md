# Game

Mods of the game as a program, its start and its window (`src/Game/Game`): Game keeps running in the background, Language selected automatically. Facts are derived from the code of game 1.0.

## Game keeps running in the background

Source: `src/Game/Game/QolRunInBackground.cs`, `src/Game/Game/QolRunInBackground.Info.cs`.

- The engine stops its loop while another window is in front (`Application.runInBackground` is off in the game). With the mod (`RunInBackground`, QoL > Game) an object that outlives the scenes sets it, from the language page on (`LanguagePage`, a prefix of `TitleFadeIn.Start`), and puts the game's value back when the mod is switched off.
- Only the loop goes on: keys and mouse reach the game only while its window is in front.

## Language selected automatically

Source: `src/Game/Game/QolAutoLanguage.cs`, `src/Game/Game/QolAutoLanguage.Rules.cs`, `src/Game/Game/QolAutoLanguage.Info.cs`, started from `LanguagePage` (the prefix of `TitleFadeIn.Start`).

- The language page (`TitleFadeIn`, the scene before the title screen) shows the developer's logo for about 4 seconds and then 19 flags, at every start. A flag calls `Language.SwitchLanguage(code)` and `TitleFadeIn.StartGame`, which loads the title screen. The game keeps the language in the player preference `M2H_lastLanguage` and starts the class `Language` from it, but asks all the same.
- With the mod (`AutoLanguage`, QoL > Game, a switch with a list) the page does what the flag does as soon as the logo has faded in (`LogoWait`; the engine shows the last picture of a scene until the next one is loaded, so the logo stays meanwhile), with the last language (`last`) or a chosen one (`de`, `fr`, `pt_br`, ...). Without a last language, or when the language is not available, the game asks.
