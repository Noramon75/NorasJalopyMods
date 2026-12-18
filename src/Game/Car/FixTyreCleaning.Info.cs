namespace NorasJalopyMods
{
    // Catalog entry of FixTyreCleaning, compiled into the app and the game (game side: Car/FixTyreCleaning.cs).
    internal static class FixTyreCleaningInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.TyreCleaningFix, Name = "Fix: Tyres cannot be cleaned", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Car,
            Description = "A tyre can be cleaned with the sponge at the position it is fitted to. The game reads the dirt of the wrong tyre for the front right one, and a tyre fitted to another position keeps the position of its old place, so the sponge shows or washes the wrong tyre or none.",
            // Acts for tyres fitted from now on and at the next sponge stroke.
            Applies = ModApplies.Now,
        };
    }
}
