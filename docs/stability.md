# Stability: pre-compile game code

Behavior behind the mod Pre-compile game code, from crash dumps of game 1.0 (Windows, 64-bit player, Unity 4.5.3) of 2026-11-27 and 2026-11-28.

## The crash

- The game's runtime is the 64-bit Mono of Unity 4.5. It compiles a method the first time it runs (just in time) and calls other compiled methods with a 32-bit displacement, which reaches at most 2 GiB.
- Late in a session, new code can be placed more than 2 GiB away from code compiled early. In two dumps the calling code was at about 0x8A000000-0x8B000000 and the target at about 0x06000000-0x07000000, 2.06 GiB apart; the call landed exactly 4 GiB too high (`0x1_0xxx0000`), and the game stopped with "Oops! The game crashed" (access violation, the error log shows the address cut to 32 bits).
- It happened at first actions of a session: switching on the lights, buying home storage, getting into the car. It is not caused by a single mod and not reproducible on demand; it depends on where the code memory happens to lie, so more memory use makes it more likely.

## The mod

- Pre-compile game code (`PreCompile`, off by default): at the start of the game scene (`RouteGenerator.Start`, before the other mods start) it requests the function pointer of every method and constructor of `Assembly-UnityScript`, `Assembly-UnityScript-firstpass`, `Assembly-CSharp`, `Assembly-CSharp-firstpass`, and `NorasJalopyMods.Game`; Mono compiles a method when its function pointer is requested. All of this code is then compiled while the code memory is still close together, and later first actions compile nothing new.
- Skipped: abstract methods, generic definitions, and engine calls (`InternalCall`); they are compiled when used, as without the mod.
- Cost: loading the game scene takes longer once per game start, and the compiled code needs some memory. With debug messages on, the mod reports the number of methods and the time.
- Saves, achievements, and the game's behavior are not touched.
- Not checked in game yet; whether it prevents the crash shows only as the crash staying away over longer play.
