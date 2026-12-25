namespace NorasJalopyMods
{
    // Passenger door never sticks (QoL > Car), docs/game/car.md. The game rolls for every click on
    // a door with DoorLogic.isBroken and on every window winder: a failed roll only rattles the
    // handle. With the mod the chances read as certain; the game still draws its random numbers, so
    // those used after them are the ones without the mod.
    public static class QolDoorNeverSticks
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.DoorNeverSticks);

        // After each "ldfld brokenDoorFailChance" in DoorLogic.Trigger: above any Random.value.
        public static float DoorChance(float chance)
        {
            return on.On ? 2f : chance;
        }

        // After each "ldfld openChance" in WindowLogic.Trigger: above any Random.Range(0, 100).
        public static int WindowChance(int chance)
        {
            return on.On ? 100 : chance;
        }
    }
}
