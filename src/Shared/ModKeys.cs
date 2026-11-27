namespace NorasJalopyMods
{
    // Keys in mods.ini. Compiled into the app side (Core) and the game side (Game), so both
    // use the same names; the app's catalog (Core/ModCatalog.cs) lists one entry per key.
    internal static class ModKeys
    {
        // Settings file format version, written by the app.
        public const string Version = "Version";

        public const string PriceInfo = "PriceInfo";
        public const string DoorIcons = "DoorIcons";
        public const string ExtraButtons = "ExtraButtons";

        public const string NoWearTyres = "NoWear.Tyres";
        public const string NoWearFuelAndOil = "NoWear.FuelAndOil";
        public const string NoWearWater = "NoWear.Water";
        public const string NoWearParts = "NoWear.Parts";
        public const string NoWearBattery = "NoWear.Battery";
        public const string OpenDoors = "OpenDoors";
        public const string NoBorderSearch = "NoBorderSearch";

        // Not a mod: on-screen messages whenever a mod acts (for testing).
        public const string DebugMessages = "DebugMessages";

        // No Wear categories in the order of NoWearCategory (the patcher passes the index).
        public static readonly string[] NoWear = { NoWearTyres, NoWearFuelAndOil, NoWearWater, NoWearParts, NoWearBattery };
    }
}
