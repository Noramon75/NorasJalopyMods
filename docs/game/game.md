# Game

Mods of the game as a program, its start and its window (`src/Game/Game`): Game keeps running in the background, Language selected automatically, Full screen does not minimise. Facts are derived from the code of game 1.0.

## Game keeps running in the background

Source: `src/Game/Game/QolRunInBackground.cs`, `src/Game/Game/QolRunInBackground.Info.cs`.

- The engine stops its loop while another window is in front (`Application.runInBackground` is off in the game). With the mod (`RunInBackground`, QoL > Game) an object that outlives the scenes sets it, from the language page on (`LanguagePage`, a prefix of `TitleFadeIn.Start`), and puts the game's value back when the mod is switched off.
- Only the loop goes on: keys and mouse reach the game only while its window is in front.

## Language selected automatically

Source: `src/Game/Game/QolAutoLanguage.cs`, `src/Game/Game/QolAutoLanguage.Rules.cs`, `src/Game/Game/QolAutoLanguage.Info.cs`, started from `LanguagePage` (the prefix of `TitleFadeIn.Start`).

- The language page (`TitleFadeIn`, the scene before the title screen) shows the developer's logo for about 4 seconds and then 19 flags, at every start. A flag calls `Language.SwitchLanguage(code)` and `TitleFadeIn.StartGame`, which loads the title screen. The game keeps the language in the player preference `M2H_lastLanguage` and starts the class `Language` from it, but asks all the same.
- With the mod (`AutoLanguage`, QoL > Game, a switch with a list) the page does what the flag does as soon as the logo has faded in (`LogoWait`; the engine shows the last picture of a scene until the next one is loaded, so the logo stays meanwhile), with the last language (`last`) or a chosen one (`de`, `fr`, `pt_br`, ...). Without a last language, or when the language is not available, the game asks.

## Full screen does not minimise

Source: `src/Game/Game/QolNoMinimize.cs`, `src/Game/Game/QolNoMinimize.Rules.cs`, `src/Game/Game/QolNoMinimize.Info.cs`, started from `LanguagePage` and `MenuStart`.

- The game's full screen is a window over the monitor (Direct3D 9, "fullscreen window"). The engine's window procedure minimises it whenever it loses the activation (`WM_ACTIVATE`) while `Screen.fullScreen` is true. No setting and no start option controls that, and `Application.runInBackground` does not change it. In a window the engine does not minimise.
- With the mod (`NoMinimize`, QoL > Game) an object that outlives the scenes sets a `WH_CBT` hook for the window's own thread. Windows asks it before a window is minimised (`HCBT_MINMAX`), and it refuses the engine's `SW_MINIMIZE` (`QolNoMinimizeRules.Refuses`). A minimising the player asks for on the taskbar comes with the system command `SC_MINIMIZE` first and is let through. The window, its size, and the resolution chosen in the video options stay the engine's. The hook is removed when the mod is switched off and when the game ends.
- The engine's full screen window lies above all others, so on refusing the mod also takes it out of that layer and puts it behind the window in front (above the desktop); otherwise it would cover that window on the same monitor.
- A window without a border over the whole monitor is no way around the minimising: the engine gives its window the border back at every change of its size.
- The game stands still while it is not in front unless [Game keeps running in the background](#game-keeps-running-in-the-background) is on; the two are independent.

## Performance display

Source: `src/Game/Game/AutoStats.cs`, `src/Game/Game/AutoStats.Rules.cs` (no switch and no patch site of its own).

F9 switches a display at the top right through its levels, also in the main menu: the first press shows the versions and the frame rate, the second everything, the third hides it.

- Refreshed every 0.1 s, one value per line, at 1.5 times the default label font. A section without entries, such as Places in the main menu, is left out.
- Level 1: game and mod version; frame rate, mean frame time, and the slowest frame of the last second, in real time.
- Level 2 adds:
  - Memory: the managed heap (`Profiler.GetMonoUsedSize`, which is 0 in this player, so `GC.GetTotalMemory`) and the number of collections; Unity's allocated and reserved memory; the process's working set, private bytes, and used address space, and the system's memory load from Windows (`K32GetProcessMemoryInfo`, `GlobalMemoryStatusEx`; Mono's `Process` reports 0).
  - Display and system: screen, quality, and vertical sync; Windows version (`RtlGetVersion`: Windows gives Jalopy 6.3, Windows 8.1, as it lacks a Windows 10 manifest), processor, memory, and graphics card with its total video memory (Unity 4.5 cannot read how much is in use).
  - Places and scene: the player's place and heading with the camera's pitch and whether they sit, the car's place and heading; the scene, its number of objects (counted every 2 s, as that searches the scene), and the time scale.
- `AutoStats.Attach` is called from the start of the title screen and of the game scene; the display lives on an object of its own for the whole game session.
