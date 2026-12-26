# Decorations

Additions to the look of the car (`src/Game/Decorations`): the Mini Laika, the boot sticker, the story vignettes, and Back seat bundle hidden. Facts are derived from the code and the scene data of game 1.0.

## Mini Laika

Source: `src/Game/Decorations/AutoMiniLaika.cs` (no switch and no patch site of its own).

A miniature of the Laika hangs on a string from the rear-view mirror whenever the mod assembly runs, also after Reset with every mod off. It has no switch of its own. Game behavior it relies on and its implementation, derived from the code and scene data of game 1.0.

### Game behavior it relies on

- The player's car is the object tagged `CarLogic` (`Frame`, with `CarLogic` and `CarPerformance`) in the game scene `Scn2_CheckpointBravo`. Its parents are `TweenHolder` and `FrameHolder`; the four wheels (`*_Suspension/Wheel`) are children of `FrameHolder`. The main menu runs a car of its own, so the Mini Laika is built only in the game scene.
- The rear-view mirror is the mesh object `Frame/RV_Mirror_001`; `MirrorLogic` sits on a child of the same name and, on a click, turns its parent between two rotations with iTween. The wing mirror and both sun visors use `MirrorLogic` too.
- The right door `R_Door` is a loose item (`ObjectPickup`) until it is fitted. `CarPerformance.LoadEngineComponents` then moves it under `CarLogic.rightDoorHolder` (`Frame/DoorHolder`) with a zero local position and rotation.
- Below `Frame` there is more than the car's look: dirt overlays (`Dirt`), damage meshes, rain on the windows, the uncle (`Laika_Driver`), the engine bay (`EngineHolders`), installed extras with their mesh receivers (`UpgradeHolders`: roof rack, bull bar, mud guards, and the others), item containers and boot slots, wallet and passport, the car jacks, the bundle on the back seat (`backseatJunk`), loose items, and the shadow projector (`CarShadow`).
- Paint: the body, doors, roof, headlight housings, and interior have materials `Trabbi_CustomPaint*` (shader `Specular`, the built-in Normal-Glossy). Spray cans and loaded saves change their colours; Laika decals replace them with `Trabbi_CustomDecal*` materials. In the scene data the body is (0.40, 0.43, 0.36), the roof (0.59, 0.59, 0.52), and the right door and its inside panel red-brown (0.40, 0.29, 0.32). The windows use `TestMat_Glass_Diamond` (Alpha-Glossy, alpha 0.18). The unpainted parts share the texture atlas material `Trabbi`; a clickable part's material changes while the cursor is on it (the mirror pulses `_RimPower` of its own material).

### How it works

- `AutoMiniLaika.Attach` is called from `SceneStart.Attach` (the prefix in `RouteGenerator.Start`), so it needs no patch site of its own. In the game scene it adds `MiniLaikaBuilder` to the `RouteGenerator` object, which tries to build the Mini Laika 3 seconds later and then every 2 seconds, up to 30 times, once per scene. A missing car or mirror is logged and leaves the game as it is.
- The miniature is the standard Laika of a new game, whatever the player's car looks like: standard body and paint, the repaired right door, standard rims with soft road tyres, the licence plate without its text. Its parts are a fixed table (`src/Game/Decorations/AutoMiniLaikaParts.cs`): per part the mesh (name, vertex count, and bounds size, several models share names such as `Cube_1169`), its materials by name, its role (roof, door, lamp, tyre), and its pose in car space (`Frame`'s position and rotation without its scale: `Frame` is scaled by -0.635 on all three axes, a mirroring, so its own local space holds the car point-mirrored), plus the car's up and front axes. The meshes and materials are found by name among the loaded assets; the player's car is not read, so open or missing doors, the fitted tyres, paint, decals, extras, dirt, and damage never show on the miniature. The table was taken from such a car with the debug console's `car dump`, which collects every active, enabled mesh renderer below `FrameHolder` except the objects listed above and the loose items (`ObjectPickup`), replaces the tyres by a road tyre (`Road_Tyre_1..3` differ only in data: the rim mesh `RL_Wheel_041` with `Rubber`, `Compound`, and `TyreIron_Bolt`, without the `Dirt` overlay), and takes an unfitted right door at its fitted pose (that pose came out mirrored, so the table's right door, `R_Door_021` with its inner parts `L_Door_017..019`, its window, window crank, and inner handle come from a car with the repaired door fitted). The clones get their own materials: the default body colour for every paint and decal material (the right door included), the default roof colour for the roof, an opaque dark grey-blue (0.17, 0.22, 0.26) for the windows, and copies of the unpainted materials. The miniature therefore always shows the standard Laika, whatever paint, extras, dirt, or damage the player's car has.
- Size: the miniature is 0.25 units long (about 10 cm at about 2.5 units per metre) and hangs 0.12 units below the mirror's lower edge on a thin string. Its length runs across the car, front to the driver's right, so the driver sees its right side.
- Lamps: the miniature's head and rear lamps follow the game's clock (`DNC_DayNight.timeInHours`, checked every 2 s): on from 18:00 (the game's Sunset transition, when it gets dark) until 8:00 (the Day transition; at 7:00, Sunrise, it is still dark), otherwise off. Only the lamp meshes change, with the car's own on and off materials (`CarLogic.frontHeadlightMatOn`, `frontHeadlightMatOff` on the left and `frontHeadlightMatOff2` on the right front lamp, `rearHeadlightMatOn`, `rearHeadlightMatOff`); there are no light sources.
- String: it starts at the lowest point of the mirror's bounds and reaches up to their centre, into the tilted mirror, so no gap shows above it.
- Swing: the Mini Laika is a scene root object, not a child of the car, so the car's hierarchy, mass, and colliders stay unchanged; it has no rigidbody and no collider, so the mirror stays clickable. Every frame, after the game's `Update` (where iTween turns the mirror), it takes the position of the string's top from the mirror, so it moves along when the mirror is adjusted. A damped spherical pendulum (about one swing per 0.9 seconds, at most 40°) is driven by the acceleration of that point, read from the car's rigidbody velocity; braking, accelerating, and turning make it swing. Larger jumps, such as a loaded save, let it hang straight again. It turns with the car about the vertical.
- With debug messages on it reports, prefixed "Mini Laika:", the number of cloned parts and the scale and the body shader.

### Visibility

- The Mini Laika has no switch: it appears whenever the patched DLL loads the mod assembly, also after Reset (every mod off, the patched DLL and the mod assembly stay in place). Apply with at least one mod set differently from the game installs both; Apply with no mod set (also with only Debug messages & logs or Hide wear and drain messages on, which are not mods) and Restore original put the original DLL back, so nothing is shown.

## Boot sticker

Source: `src/Game/Decorations/AutoBootSticker.cs` (no switch and no patch site of its own).

A cream oval with a grey rim on the boot lid of the player's car reads "Powered By" / "Nora's Mods", plus "Cheater Edition" while a cheat is on, or "Hard Mode" / "Hard+ Mode" while Hard mode is on and no cheat is. It is shown while at least one mod is on.

### Game behavior it relies on

- `CarLogic.bootLid` is the lid's click object; it carries a non-convex `MeshCollider` of the lid's mesh `Boot`. Its parent (`Frame/Boot`) carries the rendered mesh and the boot's paint (the game saves the boot's colour from `bootLid.transform.parent`'s renderer) and turns when the boot opens. The mesh is imported without read access, so its vertices cannot be read at run time; the collider can be cast onto.
- The lid's transform mirrors like everything below `Frame` (scaled by -0.635). In its own space, from the scene data of game 1.0, the car's up is (0, 1, 0), its front (0.99913, 0, -0.0417), and its right (0.0417, 0, 0.99913); 1.431 lid units are one game unit. The lid runs from x -0.05 under the rear window to -1.98 at its rounded rear edge and from z -2.53 to 2.53. Its rear face reaches from the bend at about y -0.30 (towards the sides lower) to the lower edge at -0.72, with the lock in the middle, and wraps round to the front towards the sides.
- Laika shop decals put their material into slot 1 of `ExtraUpgrades.decalTargets` (Frame, Boot, Roof, Bonnet, L_Door, R_Door), so the lid is drawn a second time with the decal (`Alpha-Diffuse`, transparent queue).
- The game's font Snap ITC is the dynamic font `SNAP IT` in `resources.assets` (`Resources` path `fonts/snap it`). A `TextMesh` with the font's own material is drawn with the `GUI/Text` shader, which ignores the depth buffer. The build contains NGUI's `Unlit/Text` shader (in `resources.assets`), which tests depth, writes none, blends by the font texture's alpha, and takes its colour from the vertex colours.

### How it works

- `AutoBootSticker.Attach` is called from `SceneStart.Attach`; in the game scene, while `AnyModActive` is 1, it adds `BootStickerBuilder`, which tries 3 seconds later and then every 2 seconds, up to 30 times.
- Place and size: on the lid's rear face, right of the lock as seen from behind, centred at lid height -0.575 and side 1.8; 0.42 game units wide and 0.15 high (about 17 by 6 cm), below the bend, so it stays on the flat part.
- Shape: the sticker's root is a child of the lid (so it moves along when the boot opens) with a scale of -1 that undoes the mirroring, so the print reads the right way round. Rim (120, 116, 104) and cream oval (240, 228, 178, inset by 9 % of the half height) are elliptic grids of 16 rings by 96 segments whose points are cast from behind the car along its front onto the collider, then moved back along the car by 0.006 (rim) and 0.008 units (oval); the grid's straight edges cut through the curve and across the mesh's edges, so the gaps are larger than that. They use the `Specular` shader of the paint.
- Print: "Nora's Mods" (black) at most 66 % of the oval's width and 30 % of its height, "Powered By" (blue) above and "Cheater Edition", "Hard Mode", or "Hard+ Mode" (red) below at one common size, the largest that fits (the same layout as the Mini Laika's former door sticker). Every letter is a `TextMesh` of its own with `Unlit/Text` (render queue 3001, after the decals), set by the font's advances on the surface at its centre, 0.011 units off the lid, and turned to the mean normal of five casts around it (the collider has the mesh's flat faces), its up along the car's up. It is unlit. Without Snap ITC the built-in Arial is used.
- Bottom line: "Cheater Edition" while `CheatsActive` is 1 (any cheat, also one Hard mode allows); otherwise "Hard Mode" or "Hard+ Mode" by Hard mode's level (`AutoBootStickerRules.BottomLine`); otherwise none. The text size is that of "Cheater Edition" in every case, the longest of the three.
- Cheat line: on Apply the app writes `CheatsActive=1` to `mods.ini` when at least one mod of the tab Cheats is set differently from the game (an option mod at its first option counts as off), otherwise `CheatsActive=0`. The game reads it at the build.
- The sticker has no collider, so the lid stays clickable; it frees its meshes and materials with itself. A lid that is not found, or an oval that does not fit on the collider, is logged and leaves the car as it is.
- With debug messages on it reports, prefixed "Boot sticker:", the cheat line, the text sizes, and the lid it was built on.

### Visibility

- Shown while `AnyModActive` is 1 (at least one mod set differently from the game); Reset writes 0, so the patched DLL stays installed without the sticker (the Mini Laika still shows). Without the patched DLL neither is shown.

## Story vignettes

Source: `src/Game/Decorations/AutoStoryVignettes.cs`, `src/Game/Decorations/AutoStoryVignettes.Rules.cs`, `src/Game/Decorations/AutoStoryVignettes.Patch.cs` (no switch).

On the windscreen, at the bottom of the passenger's side, sits a vignette for every difficulty on which the uncle's story was finished: N (Normal), H (Hard), and H+ (Hard+), with the number of times below it. A difficulty without a finished story has none; each has its fixed place, N at the bottom, H+ on top.

### Counting

- The story ends in the night in Istanbul on the way out (`UncleLogic.uncleGoneForever`, see [uncle.md](uncle.md)). On the wake-up `BedLogic.Trigger` saves `uncleStoryCompleted` and then the game (`mainMenu.SaveData`), and it repeats both on every later wake-up. `AutoStoryVignettes.Saved` (postfix of `SaveData`) counts only the first save with the entry since the scene was loaded without it, and shows the new vignette at once.
- The difficulty is Hard mode's level at that moment. Switching to a stricter level resets the save, so it is the lowest level of the run.
- The counts are the save entries `norasStoryN`, `norasStoryH`, and `norasStoryHPlus`. A new game, Hard mode's reset, and a restart of the story leave them. [Restart story](uncle.md#restart-story) takes its points from them.
- A finished story without any count was finished before anything counted it: it becomes the first on Normal, at the title screen (`KeepFinished`, before Hard mode's reset can delete it).

### How it works

- `Frame/WindScreen` carries a convex `MeshCollider`; at the vignettes' place its hull lies within 0.001 game units of the glass. Every point of a vignette is cast onto it from the front, so the sheet follows the glass.
- Size: 0.19 game units (about 7.5 cm) square with round corners, 0.02 apart, 0.09 from the A-pillar. The places are given in the windscreen's own space (`StoryVignettes.Corners`).
- It lies 0.008 behind the hull, inside the glass, and is drawn before the transparent queue, so the glass, its dirt and cracks, and the wipers lie over it.
- Print and back are two faces of their own: the print is seen from outside only, the back is plain white. Both take the car's light (shader `Specular` without gloss), so they do not glow at night.
- The picture is drawn at run time (`AutoStoryVignettesRules.Draw`, 256 pixels square); the letters and digits come from the sheet `StoryVignetteGlyphs.png` in the mod assembly (DejaVu Sans Bold). Longer numbers get smaller, so they fit their field.

## Back seat bundle hidden

Source: `src/Game/Decorations/GfxRemoveBackSeatBundle.cs`, `src/Game/Decorations/GfxRemoveBackSeatBundle.Patch.cs`.

- Back seat: the covered bundle is the object `backseatJunk` in the game scene, a mesh below the car's frame without collider or script; nothing in the code refers to it. Back seat bundle hidden deactivates it once per car (prefix in `CarLogic.Update`).
