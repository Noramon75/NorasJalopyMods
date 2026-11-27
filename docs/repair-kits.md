# Repair kits

Game behavior behind the mods Repair kit unlimited, Tyre repair kit unlimited, Tyre repair kit always repairs, and Repaired parts gain value, derived from the code of game 1.0 (2026-11-27); not yet checked in game.

- `RepairKit` is one script for the repair kit, the tyre repair kit (`isTyreRepairKit`), and the garage tool rack.
- Repair kit: each use repairs up to 1.0 condition (`RepairKit.SpannerRot`) and adds the repaired amount to `spannerDamageLvl`; at 3.0 the kit is used up (`RepairEnd`). The kit is a budget of 3.0 condition, not three uses. Repair kit unlimited keeps the budget unused.
- Tyre repair kit: works only on a mounted tyre (`ObjectPickup.isInEngine == 1`) below full condition, sets the condition to 1.0, and is destroyed after one use (`TyreRepairKitRot`). Tyre repair kit unlimited keeps it and puts it back into the hand.
- After a repair the tyre gets a new blow-out threshold `tyrePopCondition = Random.Range(0, 0.5)`: the tyre bursts when its condition falls to that value. Tyre repair kit always repairs sets it to 0, so the tyre bursts only when fully worn, and lets the kit work on loose tyres too (the repair updates the car's grip only for a fitted tyre, `EngineComponent.UpdateCondition`).
- Used kits count in the statistic "repair kits used" when they are destroyed; unlimited kits are not counted.
- Sell value of parts: `ObjectPickup.SetPriceTag` sets the sell value from the condition (in thirds of the original value). The tyre repair calls it, the repairs with repair kit and tool rack do not, so a repaired part kept its old value. Repaired parts gain value calls it after these repairs.
