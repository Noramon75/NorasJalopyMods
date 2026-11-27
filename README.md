# Noras Jalopy Mods

A mod collection for [Jalopy](https://store.steampowered.com/app/446020/Jalopy/) (Steam App 446020), game version 1.0 (Steam beta branch `original_jalopy`). The mods change the game's `Jalopy_Data/Managed/Assembly-UnityScript.dll`; there is no mod loader.

## Status

The repository is being rebuilt for version 2.0, a Windows app (`NorasJalopyMods.exe`) with the mods grouped in the tabs Quality of Life, Cheats, and Economy. It contains no runnable patcher at the moment.

The last runnable version is 1.2.1, a PowerShell console patcher marked as work in progress; it is in the Git history up to commit `5a1e2d9` (`src/main/JalopyMod.bat`, build and test scripts in `src/build` and `src/test`). Its changes are listed in [CHANGELOG.md](CHANGELOG.md).

## Mods of version 1.2.1

How each mod works in the game and how 1.2.1 implemented it:

| Layer | Mod | What it does |
|---|---|---|
| Quality of Life | [Price info](docs/price-info.md) | the inspector notepad rates the buy and sell value of trade goods |
| Quality of Life | [Door icons](docs/door-icons.md) | the game's exit sign floats above every door that can be opened |
| Quality of Life | [Basket collects](docs/basket-collect.md) | with a basket in hand, picked-up items go straight into it |
| Quality of Life | [Extra buttons](docs/extra-buttons.md) | keys for dashboard controls in the driver's seat and a run key |
| Cheats | [No Wear](docs/no-wear.md) | fuel, water, fuel-oil mix, battery charge, and part condition stop decreasing |
| Cheats | [Open all doors](docs/open-doors.md) | every lockable door opens without key |
| Cheats | [No border search](docs/no-border-search.md) | the border guard never searches the car |

[Trade good prices](docs/trade-prices.md): price ranges of the six trade goods per country and economy state, derived from the game code.

## License

[MIT](LICENSE). Jalopy and its files belong to their rights holders and are not part of this repository; the license covers only this repository's own content.
