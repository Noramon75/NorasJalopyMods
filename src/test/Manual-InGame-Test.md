# Manual in-game test

What `Run-Tests.ps1` cannot check: the mods inside the running game. Run it with the package from `src/build/Build-Package.ps1` on Jalopy 1.0, with a backed-up save. Note the result per line and record confirmed behavior in the mod's `docs/` file (verification status).

## Patcher

- [ ] The patcher finds the game without asking (Steam library) or asks once and remembers the DLL.
- [ ] Main menu shows both layers with the status of all seven mods; each layer switches its mods; 0 goes back and exits.
- [ ] A DLL from an earlier prototype is recognized (no "unknown" status) and the first switch rebuilds it.
- [ ] All mods off restores the original (patcher shows all OFF; game runs unmodified).
- [ ] Switching is refused while Jalopy runs.

## Quality of Life

Price info
- [ ] Notepad of a trade good shows the rating after buy and sell value; buying: low green `(---)`, high red `(+++)`; selling the other way round; middle `(Ø)`.
- [ ] Other items show no rating.

Extra buttons
- [ ] In the driver's seat without driving mode: Space handbrake, F hazard lights, H horn (hold), J ignition (hold to crank), K wipers, L lights (steps), R radio.
- [ ] J with the engine running: does it switch the engine off? R: on/off or next station?
- [ ] Left Shift doubles walking speed; Ctrl still crouches.
- [ ] Keys do nothing outside the driver's seat and in the pause menu.
- [ ] Key binding page (title and pause menu): "MORE KEYS" shows the eight actions in the game's columns, "GAME KEYS" switches back; the game's rows come back complete (hidden rows stay hidden).
- [ ] Click a key field, press a key: the picture changes and the new key works in game; Escape or a click cancels; Backspace clears the second key.
- [ ] Changed keys survive a restart of the game.
- [ ] "Reset to default" on the mod's page restores Space, F, H, J, K, L, R, Left Shift.

Door icons
- [ ] Openable doors show the animated exit sign above them; it faces the camera and disappears when the door opens.
- [ ] Locked doors show no sign (with Open all doors also on: they do).
- [ ] Size and height look right (`IconSize` 0.4, 0.3 above the door).
- [ ] No errors in `Jalopy_Data\output_log.txt`.

Basket collects
- [ ] With a basket in hand 1, a picked-up item lands in the basket and the basket is back in hand 1.
- [ ] A full basket or an item that does not fit: the item stays in the hand.
- [ ] Goods in the basket are paid normally at the counter.

## Cheats

No Wear
- [ ] Fuel, water, fuel-oil mix, battery charge, and part condition do not decrease (drive a while, check the notepad values).
- [ ] Tyre condition before and after a wooden bridge (plan item: tyre condition drop report).

Open all doors
- [ ] Locked doors open without key; doors leading into missing interiors only show unbuilt world.

No border search
- [ ] With contraband and stolen goods: the guard does not walk to the boot, "all OK", the gate opens, no fine.
