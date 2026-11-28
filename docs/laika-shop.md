# Laika shop catalogue

Game behavior behind the mods Every Laika shop sells all extras, More paints and decals, and Can't buy extras twice, derived from the code and the scene data of game 1.0 (2026-11-28). Not yet checked in game.

## The game

- The catalogue pages are `EngineComponentsCataloguePage` (19 identical pages in the game data, plus 13 stub pages with 1 extra and no paints). At the start of the town scene the page picks 3 of the 7 extras (`prefabExtras`) and 4 of the 33 paints and decals (`prefabPaintDecals`) at random, so the stock changes with every scene load.
- `ExtrasGo` and `PaintDecalsGo` fill the first slots and hide the slots 4 to 7 (extras) or 5 to 7 (paints). The page has exactly seven slots (`componentTarget1..7`), so seven is the maximum for both lists; an eighth slot would need a new object. The shopping cart holds six items, so at most six can be bought per order.
- The tool rack is replaced by its next level when the car has level 1 or 2 (`ExtraUpgrades.toolRackLevel`); at level 3 the base tool rack is offered again.

## The mods

- Every Laika shop sells all extras (`LaikaAllExtras`): all 7 extras are offered.
- More paints and decals (`LaikaMorePaints`): 7 instead of 4, the page's maximum.
- Can't buy extras twice (`NoDoubleExtras`): extras the car already has are not offered; works with and without Every Laika shop sells all extras (without it the three picks are made from the extras that are left). Detected by the game's own flags: roof rack, bull bar, mud guards, digital dash, and light rack by `ExtraUpgrades.roofRackInstalled`, `bullBarInstalled`, `mudGuardsInstalled`, `dashUIInstalled`, `lightRackInstalled` (the prefab is identified by `ExtraComponent.componentID` 0 to 4, the number the game's fitting code uses); the replacement door (`R_Door`, a `FixDoorScript` prefab with `isReplacementDoor`) by `CarPerformance.carDoorRepaired`, which the game sets when the door is delivered and saves; the tool rack stays on offer until level 3 (the game already offers the next level), and at level 3 it is not offered. An extra that is bought but not yet fitted still counts as not installed. If nearly everything is installed and fewer than three extras are left, installed ones fill the page (the page needs three entries).

## Hooks

Postfix on the only `ret` of `SelectExtras`, `SelectPaintDecals`, `ExtrasGo`, and `PaintDecalsGo`: the picks are added with the same list moves as the game (the extra and its sprite from the library lists), the tool rack substitution is applied again to every pick, and the extra slots are filled as the game fills the visible ones (sprite, colour, header, description, price; the slot, its text, and its price are shown). Stub pages are left alone; every hook catches its exceptions and writes them to `output_log.txt`. Nothing changes prices, achievements, or the cart rules.

## Open

- The car's extra flags must already be loaded when the page starts; if the save loads later, the mod finds nothing installed and offers everything as the game does.
- The seven slots keep the positions of the engine pages; whether slots 5 to 7 of the paint page look right in game is untested.
