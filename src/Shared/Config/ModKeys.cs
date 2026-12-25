namespace NorasJalopyMods
{
    // Keys in mods.ini. Compiled into the app side (Core) and the game side (Game), so both
    // use the same names; the catalog (Shared/Catalog/ModCatalog.cs) lists one entry per key.
    internal static class ModKeys
    {
        // Settings file format version, written by the app.
        public const string Version = "Version";

        public const string PriceInfo = "PriceInfo";
        public const string PriceBothValues = "PriceBothValues";
        public const string DoorIcons = "DoorIcons";
        public const string TownMarkers = "TownMarkers";
        public const string LootMarkers = "LootMarkers";
        public const string ExtraButtons = "ExtraButtons";

        public const string NoWearTyres = "NoWear.Tyres";
        // No Drain: fluids and battery charge (same patch sites as No Wear, other categories).
        public const string NoDrainFuelAndOil = "NoDrain.FuelAndOil";
        public const string NoDrainWater = "NoDrain.Water";
        public const string NoWearParts = "NoWear.Parts";
        public const string NoDrainBattery = "NoDrain.Battery";
        public const string LaikaBerlin = "LaikaBerlin";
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
        // Road: each key leaves one road quality out ("1"); none set = the game's roads.
        public const string RoadNoGood = "Road.NoGood";
        public const string RoadNoPoor = "Road.NoPoor";
        public const string RoadNoBad = "Road.NoBad";
        public const string CarNeverDirty = "CarNeverDirty";
        public const string NoBorderFines = "NoBorderFines";
        public const string NoIllegalGoods = "NoIllegalGoods";
        public const string InfiniteMoney = "InfiniteMoney";
        public const string MoneyCents = "MoneyCents";
        public const string FuelPrice = "FuelPrice";
        public const string PartPrices = "PartPrices";
        public const string NarrowTrade = "NarrowTrade";
        public const string MondayEconomy = "MondayEconomy";
        public const string LaikaFan = "LaikaFan";
        public const string RepairedPartsValue = "RepairedPartsValue";
        public const string SilentAlarmClock = "SilentAlarmClock";
        public const string RemoveBackSeatBundle = "RemoveBackSeatBundle";
        public const string BatteryWhileEngineRuns = "BatteryWhileEngineRuns";
        public const string HornNeverBreaks = "HornNeverBreaks";
        public const string HeadlightRepair = "HeadlightRepair";
        public const string WipersNeverStick = "WipersNeverStick";
        public const string DoorNeverSticks = "DoorNeverSticks";
        public const string NoWindowCracks = "NoWindowCracks";
        public const string DurabilityDecimals = "DurabilityDecimals";
        public const string FuelDecimals = "FuelDecimals";
        public const string RefillPetrol = "RefillPetrol";
        public const string RefillWater = "RefillWater";
        public const string RunInBackground = "RunInBackground";
        public const string AutoLanguage = "AutoLanguage";
        public const string NoMinimize = "NoMinimize";
        public const string StorageFromBack = "StorageFromBack";
        public const string FuelWeightFix = "FuelWeightFix";
        public const string TutorialOilFix = "TutorialOilFix";
        public const string ItemStateSaveFix = "ItemStateSaveFix";
        public const string InventorySlotsFix = "InventorySlotsFix";
        public const string ShopCounterFix = "ShopCounterFix";
        public const string TyreSaveFix = "TyreSaveFix";
        public const string FlickerOptionFix = "FlickerOptionFix";
        public const string CarburettorPuristFix = "CarburettorPuristFix";
        public const string WaterTankWarningFix = "WaterTankWarningFix";
        public const string BatteryWarningFix = "BatteryWarningFix";
        public const string BorderRoofSearchFix = "BorderRoofSearchFix";
        public const string RouteCratesFix = "RouteCratesFix";
        public const string BorderWindowFix = "BorderWindowFix";
        public const string BorderFineSpeechFix = "BorderFineSpeechFix";
        public const string BorderEverySlotFix = "BorderEverySlotFix";
        public const string StolenGoodsSaveFix = "StolenGoodsSaveFix";
        public const string KeyInHandFix = "KeyInHandFix";
        public const string UnpaidGoodsFix = "UnpaidGoodsFix";
        public const string FreeMouseFix = "FreeMouseFix";
        public const string FordFenceFix = "FordFenceFix";
        public const string UncleShopStopFix = "UncleShopStopFix";
        public const string UncleSilentFix = "UncleSilentFix";
        public const string UncleRoomDoorFix = "UncleRoomDoorFix";
        public const string MorningNewspaperFix = "MorningNewspaperFix";
        public const string OddDigitsFix = "OddDigitsFix";
        public const string ReturnedGoodsFix = "ReturnedGoodsFix";
        public const string EngineRemovedFix = "EngineRemovedFix";
        public const string BonnetNoEngineFix = "BonnetNoEngineFix";
        public const string CanOilMixFix = "CanOilMixFix";
        public const string ThrottleFuelFix = "ThrottleFuelFix";
        public const string BulkSellCashFix = "BulkSellCashFix";
        public const string WalletDelayFix = "WalletDelayFix";
        public const string ParkedGripFix = "ParkedGripFix";
        public const string BorderBasketUnpaidFix = "BorderBasketUnpaidFix";
        public const string BootleggerFineFix = "BootleggerFineFix";
        public const string TradeTrackerFix = "TradeTrackerFix";
        public const string NewGameSaveFix = "NewGameSaveFix";
        public const string RouteWeatherFix = "RouteWeatherFix";
        public const string LowTrafficFix = "LowTrafficFix";
        public const string FuelLeakFix = "FuelLeakFix";
        public const string PumpReleaseFix = "PumpReleaseFix";
        public const string PadItemSwitchFix = "PadItemSwitchFix";
        public const string PadClickFix = "PadClickFix";
        public const string EmptyCrateFix = "EmptyCrateFix";
        public const string GateOpeningFix = "GateOpeningFix";
        public const string UncleHomeFix = "UncleHomeFix";
        public const string BerlinWallFix = "BerlinWallFix";
        public const string EconomyState6Fix = "EconomyState6Fix";
        public const string BannedGoodsFix = "BannedGoodsFix";
        public const string BootleggerRoofFix = "BootleggerRoofFix";
        public const string MotelSignFix = "MotelSignFix";
        public const string UnpaidItemsFix = "UnpaidItemsFix";
        public const string EmptyTankFix = "EmptyTankFix";
        public const string TyreCleaningFix = "TyreCleaningFix";
        public const string MenuClickFix = "MenuClickFix";
        public const string MonitorChoiceFix = "MonitorChoiceFix";
        public const string UncleHeadFix = "UncleHeadFix";
        public const string UncleCrashFix = "UncleCrashFix";
        public const string UncleStoryFix = "UncleStoryFix";
        public const string ReturnHomeFix = "ReturnHomeFix";
        public const string AutoDialogs = "AutoDialogs";
        public const string NoDialogsUncle = "NoDialogs.Uncle";
        public const string NoDialogsReception = "NoDialogs.Reception";
        public const string NoDialogsGuests = "NoDialogs.Guests";
        public const string NoDialogsBorder = "NoDialogs.Border";
        public const string NoDialogsShops = "NoDialogs.Shops";
        public const string NoDialogsLaikaDealer = "NoDialogs.LaikaDealer";
        public const string RealisticOil = "RealisticOil";
        public const string KeepCockpit = "KeepCockpit";
        public const string IgnoreStolenGoods = "IgnoreStolenGoods";
        public const string NoKarma = "NoKarma";
        public const string FixedTime = "FixedTime";
        public const string ViewDistance = "ViewDistance";
        public const string NoCarParticles = "NoCarParticles";
        public const string ThirdPerson = "ThirdPerson";
        public const string CameraHud = "CameraHud";
        public const string LaikaDriver = "LaikaDriver";
        public const string UncleRidesAlong = "UncleRidesAlong";
        public const string MenuRevving = "MenuRevving";
        // Three-way: "game" (default), "shuffle", "list" (the track list's order).
        public const string RadioMusic = "RadioMusic";
        public const string RadioUncle = "RadioUncle";
        public const string RadioKeyOff = "RadioKeyOff";
        public const string JackOnBricks = "JackOnBricks";
        public const string PushTurned = "PushTurned";
        public const string PreCompile = "PreCompile";
        public const string WreckBootFix = "WreckBootFix";
        public const string SuperRepairKit = "SuperRepairKit";
        public const string MotelRoom = "MotelRoom";
        public const string StableMotelPrices = "StableMotelPrices";
        public const string MotelNeighbours = "MotelNeighbours";
        public const string NewspaperLanguages = "NewspaperLanguages";
        // Three-way: "game" (default), "always", "never".
        public const string MotelGuestMoney = "MotelGuestMoney";
        // Three-way: "game" (default), "half", "all".
        public const string ScrapyardParts = "ScrapyardParts";
        public const string WreckParts = "WreckParts";
        public const string FullCrates = "FullCrates";
        public const string ScrapyardGate = "ScrapyardGate";
        public const string SlopeAssist = "SlopeAssist";
        public const string MinUphillSpeed = "MinUphillSpeed";
        public const string LessTipping = "LessTipping";
        public const string NoTipping = "NoTipping";
        public const string NoHandbrakeStoppie = "NoHandbrakeStoppie";
        public const string HighAcceleration = "HighAcceleration";
        public const string NoAirTilt = "NoAirTilt";
        public const string OdometerFix = "OdometerFix";
        public const string OdometerMapKm = "OdometerMapKm";
        public const string LaikaAllExtras = "LaikaAllExtras";
        public const string LaikaMorePaints = "LaikaMorePaints";
        public const string NoDoubleExtras = "NoDoubleExtras";
        public const string AutoPassport = "AutoPassport";
        public const string AutoPayFines = "AutoPayFines";
        public const string AutoRoute = "AutoRoute";
        public const string AutobahnTraffic = "AutobahnTraffic";
        public const string StuckTraffic = "StuckTraffic";
        public const string RouteInfo = "RouteInfo";
        public const string RerollRoutes = "RerollRoutes";
        // World info; the key keeps the mod's former name "Info text", so existing settings stay valid.
        public const string InfoText = "InfoText";
        public const string ShopTyres = "ShopTyres";
        public const string ShopPetrolCans = "ShopPetrolCans";
        public const string ShopRepairKits = "ShopRepairKits";
        public const string ShopTyreRepairKits = "ShopTyreRepairKits";
        public const string ShopWater = "ShopWater";
        public const string ShopOil = "ShopOil";
        public const string ShopTradeGoods = "ShopTradeGoods";
        public const string ShopsBuyEverything = "ShopsBuyEverything";
        public const string CloseBootAndBonnet = "CloseBootAndBonnet";
        public const string CloseDoors = "CloseDoors";
        public const string InsertKey = "InsertKey";
        public const string KeepItemsInCar = "KeepItemsInCar";
        public const string Torch = "Torch";
        public const string WeightlessItems = "WeightlessItems";
        public const string PaintWholeCar = "PaintWholeCar";
        public const string BasketCollects = "BasketCollects";
        public const string AutoIgnition = "AutoIgnition";
        public const string CloseMapAfterRoute = "CloseMapAfterRoute";
        public const string BorderDriveOn = "BorderDriveOn";
        public const string TimeTrial = "TimeTrial";
        public const string HardMode = "HardMode";
        // The parts of Hard mode's stricter border control: mods of their own, turned on and kept on
        // by Hard mode and shown only in the debug console build (ModInfo.DebugOnly).
        public const string BorderAlwaysSearch = "BorderAlwaysSearch";
        public const string BorderGroundSearch = "BorderGroundSearch";
        public const string BorderBarrierSpeed = "BorderBarrierSpeed";
        public const string BorderCloseBehind = "BorderCloseBehind";
        public const string BorderZone = "BorderZone";
        // A debug display of the debug console build, usable with Hard mode but not turned on by it.
        public const string BorderBoxes = "BorderBoxes";
        // The parts of Hard+: mods of their own, turned on and kept on by Hard+, locked in Hard.
        public const string HardUnpaidCrowbar = "HardUnpaidCrowbar";
        public const string HardUnpaidJack = "HardUnpaidJack";
        public const string CentredRouteMarks = "CentredRouteMarks";
        public const string Weekdays = "Weekdays";

        // Not a mod: log level Debug, in the log file and on screen (for testing).
        public const string DebugMessages = "DebugMessages";
        // Not a mod, only with DebugMessages: log level Trace (what repeats while playing, such as
        // the wear and drain ticks), in the log file and on screen.
        public const string MoreDetails = "MoreDetails";
        // Not a mod, only in the debug console build's mods.ini (the release build ignores and never
        // writes it): Time trial locks nothing and its wear check does not end a run.
        public const string TimeTrialAllowAll = "TimeTrialAllowAll";
        // The same for Hard mode: its lock rule is lifted (debug console build only).
        public const string HardModeAllowAll = "HardModeAllowAll";
        // Not a mod: derived by the app on Apply, "1" while at least one mod of the tab Cheats is
        // set differently from the game. The boot sticker prints its "Cheater Edition" line then.
        public const string CheatsActive = "CheatsActive";
        // Derived as well: at least one mod is on (Reset leaves the patched DLL installed with all mods off).
        public const string AnyModActive = "AnyModActive";

        // Keys of the No Wear / No Drain site categories, in the order of NoWearCategory (the
        // patcher passes the index).
        public static readonly string[] NoWear = { NoWearTyres, NoDrainFuelAndOil, NoDrainWater, NoWearParts, NoDrainBattery };
    }
}
