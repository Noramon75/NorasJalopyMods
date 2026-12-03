namespace NorasJalopyMods
{
    // Wiper never sticks (QoL > Car), docs/game/car.md. A wiper with WiperLogic.isBroken set (the
    // right one in game 1.0, brokenDoorFailChance 0.8) checks "isBroken && !(Random.value <
    // brokenDoorFailChance)" before each stroke; when true (about one stroke in five), the stroke
    // is a broken one: instead of rotations[1] (the full sweep, about 140 degrees) the wiper swings
    // only to rotations[2], about 10 degrees above its rest, with an elastic easing (WiperUp, then
    // BrokenWiperDown back), so it twitches at the bottom of the windscreen; during a washer spray
    // (WaterWipe) it stays there for that stroke. With the mod the chance reads 2, above any
    // Random.value (0 to 1), so every stroke is a full one. The game still draws the roll, so the
    // random numbers used after it are those without the mod.
    public static class QolWipersNeverStick
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.WipersNeverStick);

        // After each "ldfld brokenDoorFailChance" in WiperLogic.WiperUp and WiperLogic.WaterWipe.
        public static float FailChance(float chance)
        {
            return on.On ? 2f : chance;
        }
    }
}
