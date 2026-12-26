# Laika dealer

Mods of the Laika shop catalogue (`src/Game/LaikaDealer`): Laika shops stock all extras, Paints and decals: more per shop, and Extras cannot be bought twice. They share `src/Game/LaikaDealer/HelperLaikaCatalogue.cs` and the hook `src/Game/Shared/Hooks/CataloguePage.cs`. Derived from the code and the scene data of game 1.0. The closed shop next to the player's home is opened by Laika shop in Berlin ([home.md](home.md#laika-shop-in-berlin)).

## The game

- The catalogue pages are `EngineComponentsCataloguePage`: 17 full pages in the town shops (`LaikaBuilding`, one per language plus a default; 7 extras and 33 paints and decals), 16 stub pages with 1 extra and no paints, and the page of the Laika shop in the start area (`StartingArea/LaikaStartBuilding`) with only 3 extras (roof rack, bull bar, mud guards) and no paints (scene data). The clipboard at home is not a Laika catalogue; it sells only storage (`HomeStorageClipboard`). At its start a page picks 3 extras (`prefabExtras`) and 4 paints and decals (`prefabPaintDecals`) at random, so the stock changes with every scene load.
- `ExtrasGo` and `PaintDecalsGo` fill the first slots and hide the slots 4 to 7 (extras) or 5 to 7 (paints). The page has exactly seven slots (`componentTarget1..7`), so seven is the maximum for both lists; an eighth slot would need a new object. The shopping cart holds six items, so at most six can be bought per order.
- Every price the page shows, adds up, checks against the wallet, and charges is `ObjectPickup.buyValue` of the offered prefab: the slots' prices (`ExtrasGo`, `PaintDecalsGo`, and `CataloguePagePurchaseRelay.UpdateState` for the engine parts), the receipt lines and the total (`AddToShoppingListExtras`, `AddToShoppingListPaintDecals`, `AddToShoppingList`, which sum `numTotalPrice` over the whole shopping list), and the order (`PurchaseGo` charges `numTotalPrice`). The prices are the same in every country and economy state; Part prices by economy ([economy.md](economy.md#part-prices-by-economy)) and the sales to the Laika fan ([economy.md](economy.md#laika-fan)) change that.
- The tool rack is replaced by its next level when the car has level 1 or 2 (`ExtraUpgrades.toolRackLevel`); at level 3 the base tool rack is offered again.

## Laika shops stock all extras

Source: `src/Game/LaikaDealer/QolLaikaAllExtras.cs`, `src/Game/LaikaDealer/QolLaikaAllExtras.Info.cs`.

- Laika shops stock all extras (`LaikaAllExtras`): all 7 extras are offered. The start-area page lacks four of them; they are taken (prefab and sprite, by name) from the other catalogue pages in memory (`Resources.FindObjectsOfTypeAll`), whose own lists stay unchanged.

## Paints and decals: more per shop

Source: `src/Game/LaikaDealer/QolLaikaMorePaints.cs`, `src/Game/LaikaDealer/QolLaikaMorePaints.Patch.cs`.

- Paints and decals: more per shop (`LaikaMorePaints`): 7 instead of 4, the page's maximum: always 2 paints (slots 1 and 2, `PaintCan` without `isMetalic`), 2 pearl paints (slots 3 and 4, `PaintCan.isMetalic`, which change only the specular colour) and 3 decals (slots 5 to 7). The game's 4 picks go back into the pool and the 7 are drawn from all 33 again (6 paints, 6 pearl paints, 21 decals); when one kind runs short the others fill up. The "?" of the switch explains the order.

## Extras cannot be bought twice

Source: `src/Game/LaikaDealer/QolNoDoubleExtras.cs`, `src/Game/LaikaDealer/QolNoDoubleExtras.Info.cs`.

- Extras cannot be bought twice (`NoDoubleExtras`): extras the car already has, and extras bought but not fitted yet, are not offered; works with and without Laika shops stock all extras (without it the three picks are made from the extras that are left). Detected by the game's own flags: roof rack, bull bar, mud guards, digital dash, and light rack by `ExtraUpgrades.roofRackInstalled`, `bullBarInstalled`, `mudGuardsInstalled`, `dashUIInstalled`, `lightRackInstalled` (the prefab is identified by `ExtraComponent.componentID` 0 to 4, the number the game's fitting code uses); the replacement door (`R_Door`, a `FixDoorScript` prefab with `isReplacementDoor`) by `CarPerformance.carDoorRepaired`, which the game sets when the door is delivered and saves; the tool rack stays on offer until level 3 (the game already offers the next level), and at level 3 it is not offered. An extra bought but not fitted counts as long as its item exists in the scene (`QolNoDoubleExtras.Waiting`: an `ExtraComponent` with the same `componentID` that is no decal; `objectID` does not tell them apart, the bull bar and the door share 0); sold, it is offered again. The game's `ExtrasGo` always fills three slots, so when fewer than three extras are left, installed ones pad the list and their slots are hidden again after `ExtrasGo`. The paints and decals page uses the same slots, and `PaintDecalsGo` only sets the sprites of the first three, expecting them visible; the hidden slots are shown again after it (with every extra installed, the three offers at 40 could not be bought before; works). The other categories of the catalogue (the engine parts) use the same three slots through `ComponentGo`, which also starts the extras and paints pages; so a prefix `CataloguePage.BeforeComponentGo(this)` shows the hidden slots at the start of every category, and the extras page hides them again at its end (after an empty extras page the next category lacked its first three entries until one more switch; confirmed with every extra installed).
- A bought extra leaves the shop at once: a postfix on `SpawnGo`, which puts a paid order on the pallet, fills the extras page again, and `HelperLaikaCatalogue.TakeOutBought` removes what was bought or fitted since the page picked its offers; it also runs whenever the extras are opened. The others move up.
- One order holds each extra once: a second click on it is refused with the shop's error sound (`QolNoDoubleExtras.Ordered`). The game keeps a paid order on the receipt, where another click on the buy button delivers it again; an order with an extra is cleared after the delivery.

## Hooks

Postfix on the only `ret` of `SelectExtras`, `SelectPaintDecals`, `ExtrasGo`, and `PaintDecalsGo`: the picks are added with the same list moves as the game (the extra and its sprite from the library lists), the tool rack substitution is applied again to every pick, and the extra slots are filled as the game fills the visible ones (sprite, colour, header, description, price; the slot, its text, and its price are shown). The price of an added slot is the one the catalogue charges, so with Part prices by economy ([economy.md](economy.md#part-prices-by-economy)) it is the changed price. Stub pages are left alone; every hook catches its exceptions and writes them to `output_log.txt`. These mods change no prices, achievements, or cart rules. In Hard+ ([world.md](world.md#hard-mode)) the page also leaves out the digital dash and a tool rack the car has at level 2 or more (`HelperLaikaCatalogue.Withheld`, `BigHardModeRules.DashOffered`, `ToolRackOffered`), like an installed extra under Extras cannot be bought twice.

## Open

- With debug messages on, the mod logs each extras page it handles (path, scene, counts) and the extras it finds installed. In a new game (nothing installed) all 7 extras were offered.

- The car's extra flags must already be loaded when the page starts; if the save loads later, the mod finds nothing installed and offers everything as the game does.
- The seven slots keep the positions of the engine pages; slots 5 to 7 of the paint page are the decals and look right in game.
