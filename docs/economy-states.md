# Economy states

How the trip's economy state acts on the shops of each country, derived from the code of `Assembly-UnityScript.dll` (game version 1.0): `RouteGenerator.GenerateMarketEconomies`, `Store.SetValues`, and `Store.Set<Country>Values`. The tiers, their stock and price factors, the goods' base ranges, and the price anomalies are in [trade-prices.md](trade-prices.md); when the state is rolled and kept is in [game/world.md](game/world.md#world-info).

## What the state changes

- The economy state is one value for the whole trip, 1 to 5; 1 to 6 with [Fix: Economy state 6 never rolled](game/world.md#fix-economy-state-6-never-rolled). Each country maps it to its own table: for every one of the six trade goods a tier from 0 (the store only buys, the player sells for 2.0 × base) to 5 (plentiful, the player buys for 0.5 × base).
- It acts on the six trade goods only (and on the newspaper's text). The Laika catalogue, fuel, the motel, fines, and every other item have the same price in every country and state; the mods Fuel price by economy and Part prices by economy make fuel and the catalogue's parts follow a price step per country and state ([game/economy.md](game/economy.md#price-step-per-country-and-economy-state)), and Trade prices narrower narrows every buy and sell range of the trade goods ([game/economy.md](game/economy.md#trade-prices-narrower)).
- A store's country follows the town or the route (`Store.SetValues`: the town's country code, or the route level and the driving direction).
- The code has a sixth table per country that the game's roll never selects ([State 6](#state-6)).

## Tiers per country and state

Tier per good (0 = the store only buys, 1 = scarce and dear, 5 = plentiful and cheap; factors in [trade-prices.md](trade-prices.md#how-a-price-comes-about)).

### State 1

| Country | Alcohol | Pharmaceuticals | Coffee | Textiles | Tobacco | Meat |
|---|---:|---:|---:|---:|---:|---:|
| Germany | 2 | 3 | 4 | 0 | 1 | 5 |
| Czechoslovakia | 1 | 2 | 3 | 5 | 0 | 4 |
| Hungary | 0 | 1 | 2 | 4 | 5 | 3 |
| Yugoslavia | 5 | 0 | 1 | 3 | 4 | 2 |
| Bulgaria | 4 | 5 | 0 | 2 | 3 | 1 |
| Turkey | 3 | 4 | 5 | 1 | 2 | 0 |

### State 2

| Country | Alcohol | Pharmaceuticals | Coffee | Textiles | Tobacco | Meat |
|---|---:|---:|---:|---:|---:|---:|
| Germany | 3 | 2 | 5 | 1 | 4 | 0 |
| Czechoslovakia | 2 | 1 | 4 | 0 | 3 | 5 |
| Hungary | 1 | 0 | 3 | 5 | 2 | 4 |
| Yugoslavia | 0 | 5 | 2 | 4 | 1 | 3 |
| Bulgaria | 5 | 4 | 1 | 3 | 0 | 2 |
| Turkey | 4 | 3 | 0 | 2 | 5 | 1 |

### State 3

| Country | Alcohol | Pharmaceuticals | Coffee | Textiles | Tobacco | Meat |
|---|---:|---:|---:|---:|---:|---:|
| Germany | 1 | 4 | 0 | 5 | 3 | 2 |
| Czechoslovakia | 0 | 3 | 5 | 4 | 2 | 1 |
| Hungary | 5 | 2 | 4 | 3 | 1 | 0 |
| Yugoslavia | 4 | 1 | 3 | 2 | 0 | 5 |
| Bulgaria | 3 | 0 | 2 | 1 | 5 | 4 |
| Turkey | 2 | 5 | 1 | 0 | 4 | 3 |

### State 4

| Country | Alcohol | Pharmaceuticals | Coffee | Textiles | Tobacco | Meat |
|---|---:|---:|---:|---:|---:|---:|
| Germany | 5 | 0 | 1 | 4 | 2 | 3 |
| Czechoslovakia | 4 | 5 | 0 | 3 | 1 | 2 |
| Hungary | 3 | 4 | 5 | 2 | 0 | 1 |
| Yugoslavia | 2 | 3 | 4 | 1 | 5 | 0 |
| Bulgaria | 1 | 2 | 3 | 0 | 4 | 5 |
| Turkey | 0 | 1 | 2 | 5 | 3 | 4 |

### State 5

| Country | Alcohol | Pharmaceuticals | Coffee | Textiles | Tobacco | Meat |
|---|---:|---:|---:|---:|---:|---:|
| Germany | 0 | 1 | 3 | 2 | 5 | 4 |
| Czechoslovakia | 5 | 0 | 2 | 1 | 4 | 3 |
| Hungary | 4 | 5 | 1 | 0 | 3 | 2 |
| Yugoslavia | 3 | 4 | 0 | 5 | 2 | 1 |
| Bulgaria | 2 | 3 | 5 | 4 | 1 | 0 |
| Turkey | 1 | 2 | 4 | 3 | 0 | 5 |

### State 6

Rolled only with [Fix: Economy state 6 never rolled](game/world.md#fix-economy-state-6-never-rolled); its tables have none of the anomalies of [trade-prices.md](trade-prices.md#anomalies-in-the-price-tables).

| Country | Alcohol | Pharmaceuticals | Coffee | Textiles | Tobacco | Meat |
|---|---:|---:|---:|---:|---:|---:|
| Germany | 4 | 5 | 2 | 3 | 0 | 1 |
| Czechoslovakia | 3 | 4 | 1 | 2 | 5 | 0 |
| Hungary | 2 | 3 | 0 | 1 | 4 | 5 |
| Yugoslavia | 1 | 2 | 5 | 0 | 3 | 4 |
| Bulgaria | 0 | 1 | 4 | 5 | 2 | 3 |
| Turkey | 5 | 0 | 3 | 4 | 1 | 2 |

## Structure

- In every country and state each tier occurs exactly once (one good each), and in every state each good is at tier 5 in exactly one country and at tier 0 in exactly one other country. No state is richer or poorer than another; a state decides which good is cheap and which is in demand where.
- The best margin of a good is therefore the same in every state: buy at 0.5 × base where it is at tier 5, sell at 2.0 × base where it is at tier 0, a factor of 4 on the base price. Because every store rolls its own base price within the good's range, a real margin lies between about 2.9 and 5.5 times. Coffee is the exception: its sell price equals its buy price, and a store that only buys it pays 0, so its best margin is 0.5 → 1.5 × base (see the anomalies in [trade-prices.md](trade-prices.md#anomalies-in-the-price-tables)).
- The goods' values differ widely (base ranges: alcohol 40 – 55, pharmaceuticals 15 – 20, tobacco 10 – 15, meat 3 – 5.5, coffee 1.5 – 3, textiles 0.5 – 1.25), so alcohol decides most of the money a state can bring.

## Where each good is cheap and where it sells

Per state: the country where the good is at tier 5 → the country where it is at tier 0 (for coffee that store pays 0, see above; in state 4 Hungary also sells alcohol very cheaply, an anomaly listed in [trade-prices.md](trade-prices.md#anomalies-in-the-price-tables)). Outbound the countries come in the order Germany, Czechoslovakia, Hungary, Yugoslavia, Bulgaria, Turkey.

| Good | State 1 | State 2 | State 3 | State 4 | State 5 | State 6 |
|---|---|---|---|---|---|---|
| Alcohol | Yugoslavia → Hungary | Bulgaria → Yugoslavia | Hungary → Czechoslovakia | Germany → Turkey | Czechoslovakia → Germany | Turkey → Bulgaria |
| Pharmaceuticals | Bulgaria → Yugoslavia | Yugoslavia → Hungary | Turkey → Bulgaria | Czechoslovakia → Germany | Hungary → Czechoslovakia | Germany → Turkey |
| Coffee | Turkey → Bulgaria | Germany → Turkey | Czechoslovakia → Germany | Hungary → Czechoslovakia | Bulgaria → Yugoslavia | Yugoslavia → Hungary |
| Textiles | Czechoslovakia → Germany | Hungary → Czechoslovakia | Germany → Turkey | Turkey → Bulgaria | Yugoslavia → Hungary | Bulgaria → Yugoslavia |
| Tobacco | Hungary → Czechoslovakia | Turkey → Bulgaria | Bulgaria → Yugoslavia | Yugoslavia → Hungary | Germany → Turkey | Czechoslovakia → Germany |
| Meat | Germany → Turkey | Czechoslovakia → Germany | Yugoslavia → Hungary | Bulgaria → Yugoslavia | Turkey → Bulgaria | Hungary → Czechoslovakia |

For most goods and states the cheap country lies one country closer to Istanbul than the country that buys it, so the margin is made on the way home. Each good has one state where it is the other way round, Germany → Turkey, which spans the whole outbound trip: alcohol in state 4, tobacco in state 5, meat in state 1, coffee in state 2, textiles in state 3, and pharmaceuticals only in state 6.
