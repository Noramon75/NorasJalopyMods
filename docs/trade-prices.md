# Trade good prices

Derived from the code of `Assembly-UnityScript.dll` (game version 1.0, original SHA-256 `806b95c9…7ec9f`) and the serialized `Store` and `ObjectPickup` data in `sharedassets3.assets`.

"Buy" is what the player pays (`ObjectPickup.buyValue`), "sell" is what the player receives (`ObjectPickup.sellValue`); the event log uses them that way.

## How a price comes about

1. Each market or petrol station (`Store`) draws a base price per good once, uniformly from the base range (`Store.RandomizeBasePrices`).
2. The country and its economy state choose a tier per good (`Store.Set<Country>Values`). The economy state is one value for the whole trip, `Random.Range(1, 6)`, so 1 to 5 (`RouteGenerator.GenerateMarketEconomies`; 1 to 6 with [Fix: Economy state 6 never rolled](game/world.md#fix-economy-state-6-never-rolled)), rolled at every start of the game scene at home and kept from the save on the road ([game/world.md](game/world.md#world-info)); each country maps it to its own table ([economy-states.md](economy-states.md) lists the tiers per country and state). The code also has a sixth table per country that this roll never selects.
3. Buy and sell prices are the base price times the tier factors, rounded to 0.1 (`Store.PriceRounding`).

| Tier (`supplyCatalogueState`) | Stock | Buy factor | Sell factor |
|---:|---|---:|---:|
| 0 | none, the store only buys | – | 2.0 |
| 1 | up to 25 % of the shelf slots | 1.5 | 1.25 |
| 2 | up to 50 % | 1.0 | 0.75 |
| 3 | not evaluated | 0.75 | 0.5 |
| 4 | not evaluated | 0.75 | 0.5 |
| 5 | not evaluated | 0.5 | 0.25 |

In every country and economy state each tier is assigned to exactly one good.

## Goods

| `supplyNumber` | Object | Base range |
|---:|---|---|
| 0 | Alcohol (`ui_obj_wine`) | 40 – 55 |
| 1 | Pharmaceuticals | 15 – 20 |
| 2 | Coffee | 1.5 – 3 |
| 3 | Textiles | 0.5 – 1.25 |
| 4 | Tobacco | 10 – 15 |
| 5 | Meat | 3 – 5.5 |

## Price ranges

Regular ranges over all countries and economy states 1 to 6, after rounding (state 6 has the same tiers and factors per good):

| Good | Buy min | Buy max | Sell min | Sell max |
|---|---:|---:|---:|---:|
| Alcohol | 20.0 | 82.5 | 10.0 | 110.0 |
| Pharmaceuticals | 7.5 | 30.0 | 3.8 | 40.0 |
| Coffee | 0.8 | 4.5 | 0.8 | 4.5 |
| Textiles | 0.2 | 1.9 | 0.1 | 2.5 |
| Tobacco | 5.0 | 22.5 | 2.5 | 30.0 |
| Meat | 1.5 | 8.2 | 0.8 | 11.0 |

The mod Narrower trade prices narrows each good's base range to its middle 60 % ([game/economy.md](game/economy.md#narrower-trade-prices)); the regular ranges then are, before the rounding to 0.1:

| Good | Buy min | Buy max | Sell min | Sell max |
|---|---:|---:|---:|---:|
| Alcohol | 21.5 | 78 | 10.75 | 104 |
| Pharmaceuticals | 8 | 28.5 | 4 | 38 |
| Coffee | 0.9 | 4.05 | 0.9 | 4.05 |
| Textiles | 0.325 | 1.65 | 0.1625 | 2.2 |
| Tobacco | 5.5 | 21 | 2.75 | 28 |
| Meat | 1.75 | 7.5 | 0.875 | 10 |

## Anomalies in the price tables

- **Coffee sell price equals its buy price.** `Store.PriceRounding` writes the rounded buy price into the coffee sell price. Where coffee is in tier 0 (the store only buys), its buy price is 0, so selling coffee there pays 0 (Bulgaria 1, Czechoslovakia 4, Germany 3, Turkey 2, Yugoslavia 5).
- **Alcohol in Hungary, economy state 4** is priced from the textiles base price (`Store.SetHUNValues`): buy 0.4 – 0.9, sell 0.2 – 0.6, tier 3, so it is in stock.
- **Textiles in Czechoslovakia, economy state 1** get no price (`Store.SetCSFRValues` assigns meat twice instead). Buy and sell stay at the serialized default 0 while the good is in stock (tier 5).
