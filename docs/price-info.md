# Price info

> Describes the game behavior behind this mod and its implementation in version 1.2.1 (PowerShell patcher; the paths below refer to commit `5a1e2d9`). Version 2.0 reimplements the mod; its hook is listed in [architecture.md](architecture.md#hooks).

Appends a rating to the buy and sell value of the six trade goods on the inspector notepad, for example `Einkaufswert : 7.3 (---)`.

## Rating

- The reference is the good's regular price range over all countries and economy states, without the anomalies listed in [trade-prices.md](trade-prices.md): buy 0.5 × base minimum to 1.5 × base maximum, sell 0.25 × base minimum to 2.0 × base maximum; coffee sell uses the buy range because the game sets the coffee sell price to its buy price.
- The range is split into seven equal bands, from `(---)` (cheapest) over `(Ø)` (U+00D8, middle) to `(+++)` (most expensive). Prices outside the range fall into the outer band.
- The color says whether the price is good for the player: buying, the minus labels are green and the plus labels red; selling, the other way round. `(Ø)` keeps the label color. The colors use NGUI's inline markup `[rrggbb]…[-]` (red `c02020`, green `208020`).
- No suffix for other objects, unknown goods, and a price of 0.

## Code change

`src/main/lib/PriceInfo.ps1`:

- It adds the static method `JalopyMod.PriceInfo.Suffix(ObjectPickup pickup, bool buy)`, which returns the label as a string. The base ranges are compiled into it as constants.
- In `DragRigidbody` (methods `Update` and `SetEngineCompUI1`) every place that prints `buyValue` or `sellValue` into the notepad label (`<pickup>.<value>.ToString()` followed by a string concatenation) gets the suffix appended. There are exactly four such places; any other count aborts the build.
- The patcher detects price info by the type `JalopyMod.PriceInfo`, and also by `JalopyMod.PriceRating` from the prototype builds.

## Verification status (2026-11-26)

- `src/test/Test-JalopyMod.ps1`: four call sites, and the injected method returns the expected labels when called by reflection.
- In game (user report, 2026-11-26, prototype without colors, No Wear on): the rating shows on the notepad, for example `Verkaufswert : 3.3 (---)` for tobacco.
- In game (user report, 2026-11-26, version 1.2.0): the rating shows (`Einkaufswert : 1.7 (--)`), but without colors: the notepad label does not render NGUI's color markup; it is only red for illegal goods, which the game colors itself.
