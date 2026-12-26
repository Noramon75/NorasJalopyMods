namespace NorasJalopyMods
{
    // Catalog entry of FixTyreCleaning, compiled into the app and the game (game side: Car/FixTyreCleaning.cs).
    internal static class FixTyreCleaningInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.TyreCleaningFix, Name = "Fix: Tyres cannot be cleaned", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "A tyre can be cleaned with the sponge at every wheel, also after it was moved to another position.",
            // Acts for tyres fitted from now on and at the next sponge stroke.
            Applies = ModApplies.Now,
        };
    }
}
