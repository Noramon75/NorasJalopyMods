namespace NorasJalopyMods
{
    // Fuel with decimals (QoL > Items), docs/game/items.md. The notepad of a fuel tank
    // (DragRigidbody.SetEngineCompUI1 to 5: "x / y", and the difference to the fitted tank) and the
    // Laika catalogue's tank page (MagazineComponentRelay.FuelTankSelected) round the litres to a
    // whole number (Mathf.Round) before printing them; with the mod they show one decimal. The
    // capacity after the slash stays as the game prints it.
    public static class QolFuelDecimals
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.FuelDecimals);

        // Replaces Mathf.Round of the litres: unrounded while the mod is on.
        public static float Round(float litres)
        {
            return on.On ? litres : UnityEngine.Mathf.Round(litres);
        }

        // Replaces Single.ToString() of the rounded litres (the float's address on the stack).
        public static string Text(ref float litres)
        {
            return QolFuelDecimalsRules.Litres(litres, on.On);
        }
    }
}
