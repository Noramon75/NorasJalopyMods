# Menu

Mods of the title screen (`src/Game/Menu`): Pre-compile game code. It starts from the shared hook `src/Game/Shared/Hooks/MenuStart.cs`.

## Pre-compile game code

Source: `src/Game/Menu/FixPreCompile.cs`, `src/Game/Menu/FixPreCompile.Patch.cs`.

Behavior behind the mod Pre-compile game code, from crash dumps of game 1.0 (Windows, 64-bit player, Unity 4.5.3).

### The crash

- The game's runtime is the 64-bit Mono of Unity 4.5. It compiles a method the first time it runs (just in time) and calls other compiled methods with a 32-bit displacement, which reaches at most 2 GiB.
- Late in a session, new code can be placed more than 2 GiB away from code compiled early. In two dumps the calling code was at about 0x8A000000-0x8B000000 and the target at about 0x06000000-0x07000000, 2.06 GiB apart; the call landed exactly 4 GiB too high (`0x1_0xxx0000`), and the game stopped with "Oops! The game crashed" (access violation, the error log shows the address cut to 32 bits).
- It happened at first actions of a session: switching on the lights, buying home storage, getting into the car. It is not caused by a single mod and not reproducible on demand; it depends on where the code memory happens to lie, so more memory use makes it more likely.

### Measurements

A temporary diagnostics probe (removed again for the release) compiled one unused method every 15 seconds in the game scene and logged where its code lands and how far that is from code compiled at the title screen (automated runs, save continued at home, 2560 x 1440):

- One harmless mod or all mods on: new code lands about 1740 MiB from the early code, at the moment the game scene starts even about 1950 MiB. The limit is 2048 MiB, so the game itself runs close to it; the mods hardly change the distance.
- Compiling everything while the game scene loads put the code past the limit and crashed every time.
- Compiling at the title screen: 15,244 methods in 1.4 s, then no crash while loading and in the game (90 s each). Code compiled late still lands near 1976 MiB, but almost nothing is compiled late any more.
- Compiling every loaded assembly crashed: class constructors of System.Drawing load native libraries.

### The mod

- Pre-compile game code (`PreCompile`, off by default): at the title screen (`MainMenuBook.Start`, once per game start) it requests the function pointer of every method and constructor of `Assembly-UnityScript`, `Assembly-UnityScript-firstpass`, `Assembly-CSharp`, `Assembly-CSharp-firstpass`, `NorasJalopyMods.Game`, `UnityEngine`, `Boo.Lang`, and `UnityScript.Lang`; Mono compiles a method when its function pointer is requested. The memory is still nearly empty at the title screen, so all of this code lands close together, and later first actions compile almost nothing new.
- Skipped: abstract methods, generic definitions, and engine calls (`InternalCall`); they are compiled when used, as without the mod. The .NET base libraries are left out.
- Cost: the title screen takes about 1.5 seconds longer once per game start, right after the language choice. With debug messages on, the mod reports the number of methods and the time in the log and as a line on the title screen (the other mod messages show only in the game scene). Checked in game: about two hours of play without a crash.
- Saves, achievements, and the game's behavior are not touched.
- It lowers the risk; it cannot remove it, because methods compiled late still land near the limit.
- The mod stays off by default. When Start game launches the game with at least one mod on and this one off, the app shows a short hint: the game may crash, for example when getting into the car, and then this mod helps.
