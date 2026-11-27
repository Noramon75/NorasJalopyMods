namespace NorasJalopyMods
{
    // Keys in mods.ini. Compiled into the app side (Core) and the game side (Game), so both
    // use the same names; the app's catalog (Core/ModCatalog.cs) lists one entry per key.
    internal static class ModKeys
    {
        // Settings file format version, written by the app.
        public const string Version = "Version";

        public const string PriceInfo = "PriceInfo";
        public const string PriceBothValues = "PriceBothValues";
        public const string DoorIcons = "DoorIcons";
        public const string ExtraButtons = "ExtraButtons";

        public const string NoWearTyres = "NoWear.Tyres";
        public const string NoWearFuelAndOil = "NoWear.FuelAndOil";
        public const string NoWearWater = "NoWear.Water";
        public const string NoWearParts = "NoWear.Parts";
        public const string NoWearBattery = "NoWear.Battery";
        public const string OpenDoors = "OpenDoors";
        public const string NoBorderSearch = "NoBorderSearch";
        public const string SpongeUnlimited = "SpongeUnlimited";
        public const string SuperCleaner = "SuperCleaner";
        public const string RepairKitUnlimited = "RepairKitUnlimited";
        public const string TyreKitUnlimited = "TyreKitUnlimited";
        public const string TyreKitAlwaysRepairs = "TyreKitAlwaysRepairs";
        // Weather: each key leaves one weather out ("1"); none set = the game's weather.
        public const string WeatherNoSun = "Weather.NoSun";
        public const string WeatherNoLightRain = "Weather.NoLightRain";
        public const string WeatherNoHeavyRain = "Weather.NoHeavyRain";
        public const string WeatherNoFog = "Weather.NoFog";
        public const string CarNeverDirty = "CarNeverDirty";
        public const string NoBorderFines = "NoBorderFines";
        public const string NoIllegalGoods = "NoIllegalGoods";
        public const string InfiniteMoney = "InfiniteMoney";
        public const string RepairedPartsValue = "RepairedPartsValue";
        public const string SilentAlarmClock = "SilentAlarmClock";
        public const string RemoveBackSeatBundle = "RemoveBackSeatBundle";
        public const string BatteryWhileEngineRuns = "BatteryWhileEngineRuns";
        public const string MirrorPosition = "MirrorPosition";

        // Not a mod: on-screen messages whenever a mod acts (for testing).
        public const string DebugMessages = "DebugMessages";

        // No Wear categories in the order of NoWearCategory (the patcher passes the index).
        public static readonly string[] NoWear = { NoWearTyres, NoWearFuelAndOil, NoWearWater, NoWearParts, NoWearBattery };
    }
}
