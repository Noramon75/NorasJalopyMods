# Dirt and cleaning

Game behavior behind the mods Car never dirty, Unlimited sponge, and Super cleaner, derived from the code of game 1.0 (2026-11-27). In game (user, test 3, 2026-11-28, game 1.0): all three mods work.

## Dirt

- Dirt is the alpha of overlay objects on the car (`CarLogic`): 10 body parts, 3 layers of the front window, 4 further windows, and the 4 wheels.
- It rises in three places:
  - driving on dirt roads (collider tag `Dirt`) or grass at more than 5 speed while it does not rain: `CarLogic.Update` adds a rate per frame to wheels (up to 1.0) and body (up to 0.5); mudguards halve the rates;
  - puddles: `PuddleLogic.OnTriggerEnter` calls `Director.<Wheel>PuddleSplash/Glide`, which fade the alphas up (`Director.*DirtUp`);
  - loading a save restores the saved alphas (`CarLogic` start coroutine, `CarPerformance.LoadTyreComponents`).
- Rain washes the car slowly in `CarLogic.Update`.
- Car never dirty sets the rates to 0, skips the puddle methods, and loads every dirt level as 0, so the car is clean after loading and the next save stores it clean. A tyre fitted from storage keeps the dirt it has.

## Sponge

- The sponge has three uses (`Sponge.cleanness`, refilled at the water bucket). A wipe (`Sponge.Dirty`) sends `Clean` to the part (`FrameDirt.Clean` → `Director.<Part>DirtDown`), which fades the dirt alpha by 0.33, so a part needs three wipes; then the sponge loses one use. Each wipe counts for the cleaning achievement.
- Unlimited sponge keeps the uses; Super cleaner sets the alpha to 0 in one wipe. The two mods are independent; a super wipe still costs a sponge use unless Unlimited sponge is on.
