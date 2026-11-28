# Architecture

How version 2.0 changes the game and how the parts fit together. The game behavior behind each mod is in the mod's own file in `docs/`.

## Parts

| Project | Output | Runs in | Role |
|---|---|---|---|
| `src/App` | `NorasJalopyMods.exe` (.NET Framework 4.8, WinForms) | Windows | the user interface: game folder, mod selection, Apply, Restore original, Start game |
| `src/Core` | `NorasJalopyMods.Core.dll` (net48 for the app, net10.0 for the tests) | the app | mod catalog, settings files, game folder and its state, backups, the patcher (Mono.Cecil) |
| `src/Game` | `NorasJalopyMods.Game.dll` (net35) | the game (Unity 4.5, Mono, .NET 2.0/3.5 profile) | all mod logic; reads `mods.ini` |
| `src/Shared` | compiled into Core and Game | both | the `mods.ini` keys and format, the price rating |

`src/Game` is built against the original game DLLs (`UnityEngine.dll`, `Assembly-UnityScript.dll`). They are not part of the repository; the build reads them from the folder in the MSBuild property `GameManaged` (see the README).

## One patch, settings at game start

- The app patches the original `Jalopy_Data/Managed/Assembly-UnityScript.dll` once with the hooks of all mods and copies `NorasJalopyMods.Game.dll` next to it. Each hook calls a static method in the mod assembly; the game's Mono runtime loads it from `Managed` when the first hook runs.
- The mod assembly reads `%APPDATA%\NorasJalopyMods\mods.ini` once per game session, at the first hook call, and logs `[NorasJalopyMods] settings loaded from …` to `Jalopy_Data/output_log.txt`. A mod that is off leaves the game's behavior unchanged. Changes in the app therefore take effect at the next game start.
- The patched DLL is the same for every mod selection: one known SHA-256 per patch version (`PatchInfo.PatchedHash` in `src/Core`). It changes only when hooks change, not when the mod logic in the mod assembly changes; the hooks reference the mod assembly by name and its fixed assembly version 2.0.0.0. The patcher refuses any input but the original DLL and every result whose hash differs.
- References from the patched DLL into the mod assembly carry game types in their signatures (`ObjectPickup`, `EnvironmentDoors`); the patcher maps them to the game DLL's own type definitions, otherwise the DLL would reference itself.

## Hooks

Counts are those of game 1.0; any other count aborts the patch.

| Mod (`mods.ini` key) | Hook | Sites |
|---|---|---|
| No Wear (`NoWear.Parts`, `NoWear.Tyres`) and No Drain (`NoDrain.FuelAndOil`, `.Water`, `.Battery`) | each wear or consumption `sub` (or `add`) becomes `ldc.i4 <category>; call NoWear.SubF/SubI/AddF`; the field stored after it decides float or int. The sites and their categories are in `src/Core/NoWearSites.cs` (the 80 sites of version 1.2.1 plus 4 found in 2.0, see [no-wear.md](no-wear.md)) | 84: engine parts 14, tyres 45, fuel and oil 13, water 2, battery charge 10 |
| Price ratings (`PriceInfo`), Buy and sell value (`PriceBothValues`) | in `DragRigidbody.Update`, the two `label.text = …` of the notepad price line (purchased, in a shop) become `PriceInfo.Notepad(label, text, pickup)`, which sets the text itself ([price-info.md](price-info.md)) | 2 |
| Door icons (`DoorIcons`) | prefix `DoorIcons.Tick(this)` in `EnvironmentDoors.Update` | 1 |
| Open all doors (`OpenDoors`) | prefix `OpenDoors.Trigger(this)` in `EnvironmentDoors.Trigger`; clears `isLocked` before the click coroutine reads it | 1 |
| Ignore stolen goods (`IgnoreStolenGoods`) | in `BorderLogic.PerformBootSearch` and `PerformCrateSearch`, every `item.isPurchased` goes through `Border.Purchased`, which returns true when the mod is on | 6 |
| Longer view distance (`ViewDistance`) | prefix `ViewDistance.Attach(this)` in `RouteGenerator.Start`; puts a component on the player camera ([graphics.md](graphics.md)) | 1 |
| No dust clouds (`NoDustClouds`) | in `SkiddingScript.Update`, `skidMudSmoke…ParticleSystem.Play()` and `skidGrassSmoke…Play()` become `Dust.Play(particleSystem)` | 2 |
| Third-person view (`ThirdPerson`) | prefix `ThirdPerson.Attach(this)` in `RouteGenerator.Start`; puts a component on the player camera ([third-person.md](third-person.md)) | 1 |
| No border search (`NoBorderSearch`) | in the `BorderLogic.ReadThroughPapers` coroutine, every `"GuardToBoot"` passed to `StartCoroutine` goes through `BorderSearch.Guard`, which returns `"NoSearch"` when the mod is on | 6 |
| Extra key bindings (`ExtraButtons`) | prefix `if (ExtraButtons.Down(action)) gameObject.SendMessage("Trigger")` in the `Update` of seven dashboard controls; the hold and release checks of ignition and horn (`Input.GetKey/GetKeyUp`) replaced by `ExtraButtons.IgnitionHeld/IgnitionReleased/HornReleased`; in `IgnitionLogic.Update` the cranking check's `isGlowing` (cursor on the key) goes through `ExtraButtons.IgnitionHovered`; the walking speed constant 8 in `RigidbodyController.FixedUpdate` replaced by `ExtraButtons.WalkSpeed()`; in the `IgnitionLogic.Trigger` coroutine the key test `transform.parent.GetChild(1)` becomes `ExtraButtons.KeyChild` ([extra-buttons.md](extra-buttons.md)); in `RigidbodyController.FixedUpdate` the `grounded` read before the steering goes through `ExtraButtons.Grounded` (grace time while running, for stairs) | 7 + 4 + 2 + 2 + 1 + 1 + 1 + 1 |
| Unlimited sponge (`SpongeUnlimited`) | in `Sponge.Dirty`, the constant 1 of `cleanness - 1` becomes `Cleaning.SpongeCost()` | 1 |
| Super cleaner (`SuperCleaner`) | in every `Director.*DirtDown`, the result of `alpha - 0.33` goes through `Cleaning.Alpha` | 20 |
| Car never dirty (`CarNeverDirty`) | in `CarLogic.Update`, the dirt rates `c * deltaTime` (locals 1–4) go through `Dirt.Rate`; prefix `if (Dirt.Skip()) return;` in the 8 `Director.*PuddleSplash/Glide`; every `ES2.Load<float>("…dirt…")` of the car's start coroutine and `CarPerformance.LoadTyreComponents` goes through `Dirt.Level` | 8 + 8 + 22 |
| Unlimited repair kit (`RepairKitUnlimited`) | in `RepairKit.SpannerRot`, the `add` of `spannerDamageLvl + used` becomes `RepairKits.Use` | 1 |
| Super repair kit (`SuperRepairKit`) | in `RepairKit.SpannerRot`, the per-use cap 1.0 of "if (missing > 1) missing = 1" goes through `RepairKits.RepairCap`; `RepairKits.Use` charges at most 1.0; in `RepairKit.ToolRackSpannerRot` (tool rack), the rack's `spannerDamageLvl` in the limit goes through `RepairKits.RackLevel` and the step `condition + 1.0` through `RepairKits.RepairCap` | 1 + 1 + 1 |
| Unlimited tyre repair kit (`TyreKitUnlimited`) | in `RepairKit.TyreRepairKitRot`, `kit.Destroy()` becomes `RepairKits.TyreKitDone(kit)` | 1 |
| (diagnostics of both kits) | prefix `RepairKits.Inspect(this, target)` in `RepairKit.Action`; with mod messages on it reports the part and the values the game checks | 1 |
| Tyre repair kit always repairs (`TyreKitAlwaysRepairs`) | in `RepairKit.Action`, the tyre's `isInEngine` in the check "mounted" goes through `RepairKits.InEngine` and the limit 1.0 of "condition >= 1.0" through `RepairKits.TyreLimit`; in `EngineComponent.TyreRepairKitActions`, `Random.Range(0, 0.5)` for `tyrePopCondition` becomes `RepairKits.PopCondition` and the new condition 1.0 goes through `RepairKits.TyreRepaired(1.0, this)` | 1 + 1 + 1 + 1 |
| Always room 1A (`MotelRoom1A`) | in the `MotelLogic.Start` coroutine and `MotelLogic.WakeUpInTown`, the room roll `Random.Range` becomes `Motel.Room` ([motel-and-loot.md](motel-and-loot.md)) | 2 |
| Motel guests give money (`MotelGuestMoney` = `game`, `always`, `never`) | in `MotelLogic.SetGuests`, the guest roll `Random.Range(0, 100)` becomes `Motel.GuestRoll` | 1 |
| Laika shop (`LaikaAllExtras`, `LaikaMorePaints`, `NoDoubleExtras`) | the only `ret` of `EngineComponentsCataloguePage.SelectExtras`, `SelectPaintDecals`, `ExtrasGo`, and `PaintDecalsGo` becomes `ldarg.0`, followed by `call Laika.After<Method>(this)` and a new `ret` (postfix; branches to the `ret` stay valid) ([laika-shop.md](laika-shop.md)) | 4 (one each) |
| Border automation (`AutoPassport`, `AutoPayFines`) | prefix `BorderAuto.Tick(this)` in `BorderLogic.Update` ([border-and-money.md](border-and-money.md)) | 1 |
| Automatic route selection (`AutoRoute`) | prefix `BorderAuto.EnsureRoute(this)` in `BorderLogic.OpenGate` | 1 |
| Pre-compile game code (`PreCompile`) | prefix `Stability.Menu(this)` in `MainMenuBook.Start` (the title screen); prefix `Stability.Attach(this)` in `RouteGenerator.Start` for the hidden diagnostics `JitProbe` ([stability.md](stability.md)) | 2 |
| Less slope braking (`SlopeAssist`), Minimum uphill speed (`MinUphillSpeed`) | in `WheelScriptPC.FixedUpdate`, after `TorqueControle()`: `SlopeAssist.After(this)` ([driving.md](driving.md)) | 1 |
| Odometer fix (`OdometerFix`) | in `CarControleScript.CalculateOdometer`, the `add` of `totalDistance + step` becomes `Odometer.Add` (sum kept in a double) | 1 |
| Map distance on odometer (`OdometerMapKm`) | the constant 32 (units per odometer km) in `CarLogic.UpdateOdometer`, `CarLogic.SetOdometer`, `CarControleScript.CalculateOdometer`, and the `OdometerGo` coroutine goes through `Odometer.Divisor` | 4 |
| Scrapyard parts (`ScrapyardParts` = `game`, `half`, `all`) | in `ScrapYard.SpawnJunk`, `Random.Range(2, 4)` becomes `Loot.ScrapCount(2, 4, this)` | 1 |
| Scrapyard gate always works (`ScrapyardGate`) | in `ScrapYard.DefineLockSystem`, `Random.Range(0, 8)` becomes `Loot.GateLock(0, 8, this)` | 1 |
| Fully stocked wrecks (`WreckParts`) | in the seven `abandonCar.Spawn<Part>`, `Random.Range(0, 101)` becomes `Loot.WreckRoll`; in `abandonCar.SpawnTyre`, the roll read for the first compare goes through `Loot.WreckTyres` and is stored back | 7 + 1 |
| Weather (`Weather.NoSun`, `.NoLightRain`, `.NoHeavyRain`, `.NoFog`) | in `RouteGenerator.GetPrecipitation`, the final `GetRoute1()` becomes `Weather.Roll(this)`, which sets the four thresholds first | 1 |
| No border fines (`NoBorderFines`) | in `CarLogic.TrafficLightPenalty` and `PenaltyUp`, `penaltyFare + 10` goes through `Border.Penalty`; prefix `Border.Search(this)` in `BorderLogic.BannedGoodsSearch` | 2 + 1 |
| No illegal goods (`NoIllegalGoods`) | in `BorderLogic.PerformBootSearch` and `PerformCrateSearch`, `bannedNumber` in the comparisons goes through `Border.BannedNumber`; `SpawnSignage()` in the border's start coroutine becomes `Border.Signage(this)` | 6 + 1 |
| Infinite money (`InfiniteMoney`) | in `Wallet.ChangeMoneyPart2`, the `add` of `totalWealth + incomingFunds` becomes `Money.Add` | 1 |
| Repaired parts gain value (`RepairedPartsValue`) | in `RepairKit.SpannerRot` and `ToolRackSpannerRot`, `part.ReEnableFunctionality()` becomes `Comfort.Repaired(part)` | 2 |
| Silent alarm clock (`SilentAlarmClock`) | in `AlarmClock.Start`, `AlarmGo()` becomes `Comfort.Alarm(this)` | 1 |
| Hide back seat bundle (`RemoveBackSeatBundle`) | prefix `Comfort.Tick(this)` in `CarLogic.Update` | 1 |
| Wing mirror (`MirrorPosition`) | prefix `Comfort.Mirror(this)` in `MirrorLogic.Start`; acts on the wing mirror only | 1 |
| No battery drain while the engine runs (`BatteryWhileEngineRuns`) | no hook of its own: the battery charge sites (`NoWear.SubF`, category battery) keep the charge while `CarLogic.engineOn` is set and Unlimited battery charge is off | 0 |
| (diagnostics: what the car hits) | prefix `Diagnostics.CarHit(this, collision)` in `CarCollisions.OnCollisionEnter`; with mod messages on it reports the collider's path, type, whether it is invisible, the position, and the speed (for the invisible wall before Berlin) | 1 |
| (diagnostics for a planned time-of-day mod) | prefix `TimeOfDay.Attach(this)` in `RouteGenerator.Start`; with mod messages on it logs the day-night transitions of `DNC_DayNight` | 1 |

The game behavior behind the newer mods: [weather.md](weather.md), [dirt-and-cleaning.md](dirt-and-cleaning.md), [repair-kits.md](repair-kits.md), [border-and-money.md](border-and-money.md), [home-and-car.md](home-and-car.md) (alarm clock, back seat, mirror, battery).

Extra key bindings uses the fixed keys of version 1.2 (Space, F, H, J, K, L, R, Left Shift; see [extra-buttons.md](extra-buttons.md)), without the key binding page of 1.2; the app lists them behind the "?" next to the mod.

## Debug messages

The setting `DebugMessages` (app: "Debug messages & logs") makes the mods report when they act: a line `mod acted: …` in `output_log.txt` and a yellow line at the top left of the screen (a `MonoBehaviour` created on the first message). The same message appears at most once every five seconds, and only in the game scene (`Scn2_CheckpointBravo`): the main menu runs a car of its own, whose consumption messages would mean nothing there. No border search also reports when the guard starts a search while the mod is off. With it on, `LogFile` registers `Application.RegisterLogCallback` when the settings are loaded and appends every line the game logs (its own lines, errors with stack traces, and the mods' lines) to a new file `%APPDATA%\NorasJalopyMods\logs\game-<date>_<time>.log` per game start; Unity's `output_log.txt` is overwritten at every start. The app's icon button next to the switch deletes the `*.log` files there.

## The app

- Settings and backups live in `%APPDATA%\NorasJalopyMods`: `mods.ini` (mod selection, read by the game), `app.ini` (game folder), `backups\<id>\Assembly-UnityScript.dll` (the original, per game folder; `<id>` is derived from the folder path, `game-path.txt` names it).
- The game folder is valid when it contains `Jalopy_Data/Managed/Assembly-UnityScript.dll`; the app accepts the folder itself, `Jalopy_Data`, `Managed`, or a file in them. Steam libraries (registry `SteamPath`, `libraryfolders.vdf`) are offered; the Steam build id and branch from `appmanifest_446020.acf` are shown as information.
- The game version is identified only by the SHA-256 of `Assembly-UnityScript.dll`. States: original; patched by this version; changed by an older version or another tool, with the original recoverable; unsupported. The original is recovered from the app's backup, the DLL itself, or a backup of an older tool next to it (`Assembly-UnityScript.dll.*`, e.g. `.jalopymod-original` of 1.x or `.before-prototype`); the 1.1 byte No Wear patch is undone with the file offsets of the No Wear sites.
- Apply with at least one mod: back up the original, patch, install the mod assembly, write `mods.ini`. Apply with no mod, or Restore original: write the original back byte for byte and remove the mod assembly. Both refuse to run while Jalopy runs and check the rules of the catalog (`src/Core/ModCatalog.cs`) again before writing.
- Reset switches every mod off and writes `mods.ini` at once; the patched DLL and the mod assembly stay, and with all keys off the hooks leave the game's behavior unchanged.
- Tabs and categories (user, 2026-11-28): Quality of Life changes mechanics for accessibility, Economy has no mods in this version and is therefore not shown (a tab without mods is hidden), Cheats give a real advantage, Graphics & Sound (`ModTab.Graphics`) only change what is shown or heard. When a mod fits several, the first of these wins: closer to real life (QoL), bug fix, addition, real cheat; so the driving and odometer mods and No battery drain while the engine runs are QoL. The three Laika shop mods stay together. Descriptions say what the mod does in one sentence; warnings are short; details go into the "?" help. The app announces no future features.
- The window has a fixed size of 800 x 800, the tabs Game, Quality of Life, Cheats, Graphics & Sound, and About (Economy between Quality of Life and Cheats once it has mods) (what the app is, how it works, license), in this order, and the buttons Apply, Reset, and Start game. The tab Game shows the game folder (select another), the identified version, the Steam build, the state of the game file, of the mod file (compared byte for byte with the one next to the app; builds are reproducible, so only changed sources differ), and of the backup (Restore original), the settings folder (open), and the game's save folder `AppData\LocalLow\MinskWorks\Jalopy` (open). The actions are small icon buttons (Segoe MDL2 Assets glyphs) so every row keeps the height of one text line; their tooltips name the action, and each row title has a tooltip explaining the row.
- The catalog defines tab, category, warning (shown as ⚠), deluxe marker, conflicts, an optional help text, inverted switches, and keep-one groups. A mod that conflicts with a selected one is blocked: greyed out, a click does nothing, and its tooltip gives the reason (it stays an enabled control, because Windows shows no tooltips on disabled ones). Each mod shows its name and description; a warning shows as a ⚠ after the name with the warning text in the sign's own tooltip. Switches have no other tooltips. A help text opens from a "?" after the name.
- Mods are switched with toggle switches; a category with several mods has a three-position "Select all" switch (middle: partly selected; a click switches all on, or all off when all are on). Inverted switches (Weather) are on by default and set their key when switched off; their category has no "Select all", and of a keep-one group the last switch that is on is blocked.
- A mod that prevents or endangers a Steam achievement shows a red trophy after its name; its tooltip names the achievement and why (catalog field `Achievements`). The conditions of all achievements were checked in the code (`SteamStatsAndAchievements`, 2026-11-28); only "prevents" and "endangers" are marked: Unlimited fuel and oil (Rite of passage, run out of fuel) and Car never dirty (Proud Owner, 50 wipes).
- A mod with three settings (Scrapyard parts, Motel guests give money) is a three-way switch: left, middle, and right position, each with its own colour (grey for the game's behavior where it is a position at the end, amber, green, red); the text names the chosen setting. A click on the track picks the position under the mouse, a click on the text the next one. `mods.ini` stores the setting's value; the first option of the catalog entry is the game's behavior.

## Verification status

In game (user, 2026-11-27, app 2.0.0-prev on Windows, game 1.0, Steam build 3760563): game folder dialog, Apply, Start game, switching mods between game starts, and Restore original work; the mod assembly loads and reads `mods.ini`; the on-screen messages appear; the mods of the first package (No Wear, Price info, Door icons, Open all doors, No border search, Extra buttons) behave as described (No Wear checked with tyres off and the other parts on, then tyres on).

Second package (user, 2026-11-27): Silent alarm clock, Hide back seat bundle, Infinite money, and Weather (always heavy rain) work. Mirror shows the car also moved the sun visors and the rear-view mirror (now wing mirror only), the extra ignition key did not crank (now through `IgnitionHovered`), and the tyre repair kit could not be used (diagnostics added). Third package (user, 2026-11-28, partial): the cleaning mods and the border mods work; the ignition worked without the key (now refused, `KeyChild`), the tyre repair kit refused a tyre at 1.37 of 3 (the game's rule; now +1), and the price line wrapped (now without the average). Fourth package (user, 2026-11-28, partial): the app looks right, and the ignition starts only with the key inserted (mouse and J). The other changes are not yet checked in game.
