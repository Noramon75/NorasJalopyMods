# Graphics

The tab Graphics holds mods that change only what is drawn, not the game's mechanics. Their hooks are listed in [architecture.md](architecture.md#hooks); derived from the code of game 1.0 (2026-11-27). Not checked in game: Longer view distance and No dust clouds (no test result is recorded for either).

## Longer view distance ⚠

- How far the player sees is set by the player camera's far clip plane, the fog, and the quality level's LOD bias and shadow distance. The far clip plane, the culling distances, and the quality tables are scene and engine data; no game code changes them. The fog density is set only by `DNC_DayNight.ApplyEnvironmentState` (Assembly-CSharp-firstpass) per time of day and weather, which also reads it back. The routes are built completely at the start of a drive (`RouteGenerator.SpawnRoute1..3`), so nothing streams in with distance.
- The mod (`src/Game/ViewDistance.cs`): at the start of the game scene it doubles the camera's far clip plane and `QualitySettings.lodBias`, and a component on the camera halves `RenderSettings.fogDensity` while the camera renders (`OnPreRender`, restored in `OnPostRender`), so the game always reads its own value. Shadows are left as they are. With mod messages on it logs the original values to `output_log.txt`.
- It can lower the frame rate. If the fog is linear rather than exponential, halving the density has no effect (the log line names the fog mode).

## No dust clouds

- `SkiddingScript.Update` plays two particle systems per wheel above a speed of 10: `skidMudSmoke` on dirt roads (tag `Dirt`) and `skidGrassSmoke` on grass. The mod leaves out both: the mud smoke (the dust of the dirt roads) and the grass smoke (user decision, 2026-11-28). The skid smoke on tarmac, exhaust and engine smoke, the dirt on the car, grip, tyre wear, and sounds stay as they are.
