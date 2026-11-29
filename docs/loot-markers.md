# Crate and wreck markers

Shows a bobbing arrow above the crates and wrecks along the road, like [Door icons](door-icons.md) above doors (user's wish, 2026-11-29). Derived from the code of game 1.0 (2026-11-29). In game (user, tests 3 and 4, 2026-11-29, game 1.0): the arrows above crates and locked crates, their disappearing when opened, and the range work; the user reported the whole test list, wrecks included, as working.

## Game behavior

- A crate is a prefab whose root carries the rigidbody, the collider, and the `Animator`; `BoxLogic` sits on a child (`transform.parent` is the crate). The crate lies free in the world while it is its own root; in the boot or in the hands it has another root. Opening (holding the mouse button for 0.7 s) sets `BoxLogic.debugOpen` and removes the crate's colliders and rigidbody; `BoxContents` spawns the goods when the crate starts.
- A locked crate has no `BoxLogic`; its lock (`padLock`, with the crate in `crateParent`) is broken with the crowbar in the hand, and `padLock.BreakPadLock` sends `Open` to the crate (`BoxContents.Open`), which removes the crate's rigidbody and collider. Version 2.2 first missed these crates (user, test 3, 2026-11-29).
- A wreck (`abandonCar`) is spawned by `SpawnContinue` on a free wreck node of the road segment. Its spawn coroutine (`abandonCar.Start`) puts the engine parts and tyres it rolls on target transforms below the wreck, so they are children of the wreck until the player takes them; the boot's contents are spawned loose. `abandonCar` has no `Update`.

## Behavior

- An arrow (the character ▼ of the built-in Arial font as a `TextMesh`) appears above every crate that is not opened and lies free in the world, and above every wreck with at least one engine part or tyre still on it, within 200 game units (about 80 m) of the camera (100 at first; more after test 3, user, 2026-11-29). Crates get a yellow arrow, wrecks an orange one.
- The arrow sits 0.4 units above the top of the object's renderers, faces the camera, bobs slowly, and grows with the distance so it keeps about the same size on the screen (at least 0.6 units high).
- Locked crates get the same arrow. It disappears when the crate is opened or picked up, and when the last part or tyre is taken from the wreck; a wreck's boot is not counted.

## How it works

- `LootMarkers.Crate(this)` runs at the start of `BoxLogic.Update` for each crate and creates, moves, or hides the marker, a child named `NorasJalopyModsLootMarker` of the crate.
- `LootMarkers.LockedCrate(this)` runs at the start of `padLock.Update` and does the same for the lock's crate while it still has its rigidbody.
- `LootMarkers.Wreck(this)` runs at the start of `abandonCar.Start` and adds a `WreckMarker` component to the wreck; its `Update` checks once a second for `EngineComponent`s below the wreck and measures the wreck's top once.
- The markers are children of their object, so they disappear with the road segment.
