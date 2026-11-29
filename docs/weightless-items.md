# Weightless items

Game behavior behind the mod Weightless items, derived from the code of game 1.0 (2026-11-29). In game (user, test 8, 2026-11-29): the storage manual's total shows 0 kg; single items showed their weight until the address read was replaced as well. The user accepted the mod without a separate driving check (2026-11-29).

## How the game weighs items

- Every pickable item (`ObjectPickup`: goods, engine parts lying loose or in the boot, tyres, crates, cans, baskets) has a mass `rigidMass`.
- When an item goes into a car inventory (boot, roof, back seat; not a home or crate inventory), `InventoryLogic` adds `rigidMass` to `CarPerformance.carBootWeight` and `totalCarWeight` and updates the grip. Taking it out subtracts it again (`ObjectPickup`), and loading a save adds the loaded items (`mainMenu`). The sums are ints: the game truncates after each step (`(int)(weight ± rigidMass)`).
- `totalCarWeight` slows acceleration and changes handling (`CarPerformance`, factors 0.0015, 0.0125, 0.05). The car's own parts count through `EngineComponent.weight` (installed engine parts) and the extras' weights, not through `rigidMass`.
- The storage manual (`ManualStorage`) shows the items' weights.
- `rigidMass` also becomes the rigidbody's mass when an item is dropped or thrown (`DragRigidbody`) or put down by a shop (`Shop`). A throw is a fixed force (`throwPower`), so lighter items fly farther.

## The mod

- Every read of `rigidMass` that goes into a weight sum or the manual returns 0 (`Weightless.Weight`; 119 sites in `mainMenu`, `InventoryLogic`, `ObjectPickup`, `ManualStorage`; the manual writes a single item's weight with `rigidMass.ToString()` on the field's address, which goes through a new local). Items in the car therefore add no weight, whether put in, taken out, or loaded.
- Only items change (user, 2026-11-29). The car with its installed parts and extras, the player, and the uncle keep their weight.
- 0 rather than a small value: with the game's int truncation, a fraction would make the car 1 lighter with every item taken out.
- The six reads that set a rigidbody's mass are left alone, so the items' physics (throwing, falling, being pushed) stays as in the game. The user had proposed a mass of 0.1 in case physics broke; with the physics unchanged it is not needed.
- A save made with the mod still loads normally without it: the game recomputes the boot weight from the items on load.
