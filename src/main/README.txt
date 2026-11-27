Jalopy 1.0 mod patcher (experimental, work in progress)

Some mods do not work yet: price info colors, the ignition key, changing keys on the key binding page, basket collects, and a few doors with Open all doors.

Quit Jalopy, back up your save game, and start JalopyMod.bat. The patcher finds Jalopy in your Steam libraries; otherwise it asks once for Assembly-UnityScript.dll in Jalopy_Data\Managed and remembers it.

The menu shows which mods are in the game DLL. Choose a layer, then the number of a mod to switch it on or off; 0 goes back or exits.

Quality of Life
  Price info     The inspector notepad shows a rating after the buy and sell value of trade goods, from (---) far below over (Ø) the middle of the usual price range to (+++) far above. Green means a good price for you, red a bad one: cheap is green when buying and red when selling.
  Extra buttons  In the driver's seat: Space handbrake, F hazard lights, H horn (hold), J ignition (hold to start), K wipers, L lights, R radio. While walking: hold Left Shift to run at double speed. All these keys can be changed on the game's key binding page: press MORE KEYS there.
  Door icons     The animated exit sign floats above every door that can be opened (also above locked ones when Open all doors is on).
  Basket collects With a basket in hand, items you pick up go straight into the basket; items that do not fit stay in your hand.

Cheats
  No Wear        Fuel, water, fuel-oil mix, battery charge, and part condition stop decreasing. Empty tanks and broken parts are not refilled or repaired.
  Open all doors Every lockable door opens without key. Doors of buildings without an interior can lead into unbuilt parts of the world.
  No border search The border guard never searches the car and always says "all OK", even with contraband or stolen goods. Fines are still due.

The keys do the same as clicking the control, so the game's rules still apply (battery, driver's seat, border).

On first use the original DLL is kept as Assembly-UnityScript.dll.jalopymod-original. Every switch rebuilds the DLL from it; with all mods off the original is restored byte for byte. Only Jalopy 1.0 is supported. No guarantee for special cases, road bugs, or achievements.

Contains Mono.Cecil (lib\Mono.Cecil.dll), MIT license, https://github.com/jbevain/cecil.
