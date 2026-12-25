using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods
{
    // The mod rules of Hard mode (ModInfo.LockRule of BigHardModeInfo): per level, the mods that
    // are allowed, the mods it requires, and the values it allows of a mod with options. Every
    // other mod (Time trial too) is turned off and locked.
    internal static class BigHardModeRules
    {
        // mods.ini values besides "game": the two levels.
        internal const string Hard = "hard";
        internal const string HardPlus = "hardplus";

        // Allowed in both levels; the bundled fixes (ModCatalog.FixKeys) are required (Rule). Pre-compile
        // game code changes nothing in the game, it only loads it faster.
        internal static readonly string[] AllowedKeys =
        {
            ModKeys.PreCompile, ModKeys.BorderBoxes, ModKeys.LaikaDriver, ModKeys.OdometerMapKm, ModKeys.ExtraButtons, ModKeys.RunInBackground, ModKeys.AutoLanguage, ModKeys.NoMinimize, ModKeys.StorageFromBack,
            ModKeys.AutoDialogs, ModKeys.NoDialogsUncle, ModKeys.NoDialogsReception, ModKeys.NoDialogsGuests, ModKeys.NoDialogsBorder,
            ModKeys.NoDialogsShops, ModKeys.NoDialogsLaikaDealer,
            ModKeys.PriceBothValues, ModKeys.NoDoubleExtras, ModKeys.LaikaMorePaints, ModKeys.MotelRoom, ModKeys.UncleRidesAlong,
            ModKeys.Weekdays, ModKeys.InfoText,
            ModKeys.LaikaFan, ModKeys.RerollRoutes,
            ModKeys.LaikaBerlin, ModKeys.SuperCleaner, ModKeys.SpongeUnlimited,
            ModKeys.NoCarParticles, ModKeys.RemoveBackSeatBundle, ModKeys.CentredRouteMarks,
            ModKeys.DurabilityDecimals, ModKeys.FuelDecimals, ModKeys.RefillPetrol, ModKeys.RefillWater, ModKeys.SilentAlarmClock, ModKeys.MenuRevving, ModKeys.RadioMusic, ModKeys.RadioUncle, ModKeys.RadioKeyOff, ModKeys.KeepCockpit, ModKeys.MotelNeighbours,
            ModKeys.JackOnBricks, ModKeys.AutobahnTraffic, ModKeys.StuckTraffic,
        };

        // Allowed in Hard only: helpers that Hard+ takes away.
        internal static readonly string[] HardOnlyKeys =
        {
            ModKeys.HeadlightRepair, ModKeys.WipersNeverStick, ModKeys.PriceInfo, ModKeys.LootMarkers, ModKeys.DoorIcons,
            ModKeys.ThirdPerson, ModKeys.CameraHud, ModKeys.NoWindowCracks,
            ModKeys.DoorNeverSticks,
            ModKeys.TownMarkers,
            ModKeys.Torch,
        };

        // Turned on and kept on in both levels: helpers Hard mode builds on, and the parts of its
        // stricter border control (mods of their own, usable only with Hard mode and shown only in
        // the debug console build).
        internal static readonly string[] RequiredKeys =
        {
            ModKeys.RealisticOil, ModKeys.MoneyCents, ModKeys.FuelPrice, ModKeys.NarrowTrade, ModKeys.PartPrices, ModKeys.StableMotelPrices,
            ModKeys.NewspaperLanguages,
            ModKeys.BorderAlwaysSearch, ModKeys.BorderGroundSearch, ModKeys.BorderBarrierSpeed, ModKeys.BorderCloseBehind, ModKeys.BorderZone,
        };

        // Turned on and kept on in Hard+ only, and locked in Hard: the parts of Hard+'s stricter rules
        // that are mods of their own (debug console build only, like the border parts).
        internal static readonly string[] HardPlusRequiredKeys =
        {
            ModKeys.HardUnpaidCrowbar, ModKeys.HardUnpaidJack,
        };

        // The values of Laika shop in Berlin allowed in both levels: closed (the game's) or after
        // Turkey; open from the start is not.
        internal static readonly string[] LaikaBerlinValues = { "game", "turkey" };

        // Any level but Hard counts as Hard+, also an unknown one: the stricter rules apply.
        static bool IsHard(string level) => string.Equals(level, Hard, StringComparison.OrdinalIgnoreCase);

        internal static IList<string> Required(string level) => IsHard(level) ? RequiredKeys : RequiredKeys.Concat(HardPlusRequiredKeys).ToList();

        // Whether the mod is allowed at all at the level; isBundledFix: the catalog's bundled fixes.
        internal static bool Allowed(string level, string key, Func<string, bool> isBundledFix)
        {
            if (string.Equals(key, ModKeys.HardMode, StringComparison.OrdinalIgnoreCase) || isBundledFix(key)) { return true; }
            if (AllowedKeys.Contains(key, StringComparer.OrdinalIgnoreCase)) { return true; }
            if (Required(level).Contains(key, StringComparer.OrdinalIgnoreCase)) { return true; }
            return IsHard(level) && HardOnlyKeys.Contains(key, StringComparer.OrdinalIgnoreCase);
        }

        // Whether a value of an allowed mod with options is allowed (Laika shop in Berlin).
        internal static bool AllowsValue(string level, string key, string value)
        {
            if (string.Equals(key, ModKeys.LaikaBerlin, StringComparison.OrdinalIgnoreCase)) { return LaikaBerlinValues.Contains(value, StringComparer.OrdinalIgnoreCase); }
            return true;
        }

        // The lock rule; fixKeys: the catalog's bundled fixes (S.C.R.E.W. Bugs), which come from the
        // catalog built after the entries. They are required in both levels: Hard+ relies on some of
        // them, and the others keep game bugs from breaking a hard run.
        internal static ModLockRule Rule(Func<IList<string>> fixKeys) => new ModLockRule
        {
            Locks = (level, key) => !Allowed(level, key, k => fixKeys().Contains(k, StringComparer.OrdinalIgnoreCase)),
            AllowsValue = AllowsValue,
            Requires = level => Required(level).Concat(fixKeys()).ToList(),
            Question = ResetQuestion,
            ChangeQuestion = ChangeQuestion,
            AlwaysAsks = true,
            Enforced = true,
            LiftedBy = ModKeys.HardModeAllowAll,
            Sign = ModLockSign.HardLevel,
        };

        internal const string ResetQuestion = "Hard mode resets the Laika, its cargo, your money and home storage, and the story, takes you to Berlin, and may turn off some mods. The save is not backed up. Read the mod's help (?) for more information. Turn it on?";
        internal const string ToHardQuestion = "Hard applies from the next game start; the save is not reset. Switch to Hard?";

        // The question before a change of level while Hard mode stays on: Hard to Hard+ resets the
        // save as a switch-on does (MarkerAction), Hard+ to Hard keeps it.
        internal static string ChangeQuestion(string before, string after)
        {
            int from = LevelOf(before), to = LevelOf(after);
            if (from == Off || to == Off || from == to) { return null; }
            return to > from ? ResetQuestion : ToHardQuestion;
        }

        // ---- On or off ----

        // Whether a mods.ini value of Hard mode is one of its levels. The off value "game", a missing
        // value, and an unknown one count as off, as ModSettings reads them.
        internal static bool IsLevel(string value) =>
            string.Equals(value, Hard, StringComparison.OrdinalIgnoreCase) || string.Equals(value, HardPlus, StringComparison.OrdinalIgnoreCase);

        // ---- Values per level ----
        //
        // The level as a number: 0 off, 1 Hard, 2 Hard+. Every value below takes it and gives the
        // game's value (or "no change") at 0. Values that the game rolls keep its roll at 0.

        internal const int Off = 0;
        internal const int LevelHard = 1;
        internal const int LevelHardPlus = 2;

        // The level of a mods.ini value: off as IsLevel reads it, else Hard or Hard+.
        internal static int LevelOf(string value) => !IsLevel(value) ? Off : IsHard(value) ? LevelHard : LevelHardPlus;

        static T Pick<T>(int level, T off, T hard, T hardPlus) => level == LevelHard ? hard : level >= LevelHardPlus ? hardPlus : off;

        // Days between changes of the economy state (Economy changes on Mondays' mechanism); 0: no
        // rotation of Hard mode.
        internal static int RotationDays(int level) => Pick(level, 0, 5, 4);

        // Route pieces (70 map km each) a route may have, inclusive: the game's 3 to 6, Hard 4 to 6
        // (280 to 420 km), Hard+ 5 to 6 (350 to 420 km).
        internal static void RouteSegments(int level, out int min, out int max)
        {
            min = Pick(level, 3, 4, 5);
            max = 6;
        }

        // The length of one route in pieces: the game's roll while Hard mode is off, else the level's
        // range, chosen by draw in [0, 1) with equal chances.
        internal static int RouteLength(int level, int gameRoll, double draw)
        {
            if (level == Off) { return gameRoll; }
            int min, max;
            RouteSegments(level, out min, out max);
            int length = min + (int)(draw * (max - min + 1));
            return length > max ? max : length;
        }

        // Share of the trade goods' base range each end moves to the middle (Trade prices narrower);
        // at 0 the mod's own share.
        internal static float TradeShare(int level) => Pick(level, EcoNarrowTradeRules.Share, 0.2f, 0.25f);

        // Cents per litre on top of each of the six economy steps (Fuel price by economy, 0.50 to
        // 1.75): 0.75 to 2.00 in Hard, 1.25 to 2.50 in Hard+.
        internal static int FuelSurcharge(int level) => Pick(level, 0, 25, 75);

        // The price per litre a pump bills: the price of the economy step plus the level's surcharge.
        internal static int FuelPriceCents(int level, int stepCents) => stepCents + FuelSurcharge(level);

        // Factor on every drain and wear of the car.
        internal static float WearFactor(int level) => Pick(level, 1f, 1.10f, 1.25f);

        // A float wear or drain amount scaled by the factor, only where it lowers the value: a "sub"
        // with an amount above 0, an "add" with one below 0 (reversing). A change that raises the
        // value stays as it is.
        internal static float ScaleWear(float amount, float factor, bool add)
        {
            bool lowers = add ? amount < 0f : amount > 0f;
            return lowers && factor != 1f ? amount * factor : amount;
        }

        // An int "sub" amount scaled by the factor with a fractional carry kept by the caller per
        // category, so 1.1 x 1 step gives one extra step about every tenth time instead of being
        // rounded away. Amounts of 0 or below stay as they are.
        internal static int ScaleWear(int amount, float factor, ref float carry)
        {
            if (amount <= 0 || factor == 1f) { return amount; }
            // The factor as its decimal value (1.15f as 1.15), so 20 steps at 1.15 give 23.
            double exact = amount * System.Math.Round(factor, 6) + carry;
            // The tolerance absorbs the float carry's rounding.
            int whole = (int)System.Math.Floor(exact + 1e-5);
            carry = (float)(exact - whole);
            if (carry < 0f) { carry = 0f; }
            return whole;
        }

        // RouteGenerator.abandonCarSpawnChance (the game's roll of 0 to 100 stays) and the wrecks per
        // route (abandonCarSpawnAmmo); the game's 10 and 2.
        internal static int WreckChance(int level) => Pick(level, 10, 8, 5);
        internal static int WreckLimit(int level) => Pick(level, 2, 2, 1);

        // Engine parts a wreck holds at least (of the seven).
        internal static int WreckMinEngineParts(int level) => Pick(level, 0, 1, 1);

        // The engine part a wreck gets on top of the game's rolls (0 engine, 1 air filter,
        // 2 carburettor, 3 ignition coil, 4 fuel tank, 5 battery, 6 water tank, the order of the
        // abandonCar.Spawn<Part> calls), or -1: none. present: the parts the game spawned; possible:
        // the parts the wreck has a place for. When fewer than the level's minimum are present, one
        // of the possible missing parts, chosen by draw (0 or more).
        internal static int WreckExtraPart(int level, bool[] present, bool[] possible, int draw)
        {
            if (present.Count(p => p) >= WreckMinEngineParts(level)) { return -1; }
            var missing = Enumerable.Range(0, present.Length).Where(i => !present[i] && possible[i]).ToList();
            return missing.Count == 0 ? -1 : missing[Math.Abs(draw) % missing.Count];
        }

        // Factor on the money a shady motel guest slides under the door.
        internal static float GuestMoneyFactor(int level) => Pick(level, 1f, 0.5f, 0f);

        // The cash a shady guest slides under the door: the level's share of the game's, rounded down.
        internal static int GuestMoney(int level, int gameCash) => (int)Math.Floor(gameCash * (double)GuestMoneyFactor(level));

        // Border fines: per banned or stolen good, and per driving offence (red light, collision);
        // the game's 10.
        internal static int FinePerGood(int level) => Pick(level, 10, 15, 20);
        internal static int FinePerOffence(int level) => Pick(level, 10, 15, 20);

        // A stolen (unpaid) item in Hard mode is fined at its shop price (ObjectPickup.buyValue, what
        // the shop asks for it), in Hard+ times this factor, rounded up to whole money and at least
        // the level's rate per good; while Hard mode is off the game's rate.
        internal static float StolenPriceFactor(int level) => Pick(level, 1f, 1f, 1.5f);

        internal static int StolenFine(int level, float price)
        {
            int rate = FinePerGood(level);
            if (level == Off) { return rate; }
            // Rounded to cents first, so a float price such as 74.7 (74.69999...) gives 75, not 74.
            double cents = Math.Round(price * (double)StolenPriceFactor(level) * 100.0);
            double whole = Math.Ceiling(cents / 100.0);
            return whole > rate ? (int)whole : rate;
        }

        // The fine for count found goods (banned and stolen, as the game multiplies them by its rate):
        // the stolen items whose prices the post recorded (prices, at most count of them) at
        // StolenFine, every other good at the rate per good.
        internal static int GoodsFine(int level, int count, IList<float> prices)
        {
            if (count <= 0) { return 0; }
            int priced = level == Off || prices == null ? 0 : Math.Min(count, prices.Count);
            int fine = (count - priced) * FinePerGood(level);
            for (int i = prices == null ? 0 : prices.Count - priced; priced > 0 && i < prices.Count; i++) { fine += StolenFine(level, prices[i]); }
            return fine;
        }

        // The wallet the border's fine test (BorderLogic.FinePaid: "fine > totalWealth") compares:
        // in Hard mode every fine is paid in full, also when it takes the wallet below 0 (a debt), so
        // the test sees no limit; the game's wallet while Hard mode is off.
        internal static int FineFunds(int level, int wealth) => level == Off ? wealth : int.MaxValue;

        // The wallet the checkout compares with the shop's total ("wallet < totalPrice" refuses; the
        // total is the net of the goods bought less the goods sold, below 0 for a net sale). In Hard
        // mode a net sale is always accepted, so selling pays a debt off, also partly; the game
        // refuses a sale whose payout leaves the wallet below 0. Purchases keep the game's test.
        internal static float CheckoutFunds(int level, float funds, float totalPrice) =>
            level != Off && totalPrice <= 0f && funds < totalPrice ? totalPrice : funds;

        internal enum StockKind { PetrolCan, TyreKit, EngineKit, Water, Oil, Tyres }

        // The count of a shop item kind or of each tyre kind, inclusive; false: the game's (or the
        // shop mod's) count. petrolStation tells a petrol station from a town shop. Hard has 1 or 2
        // of every item in both; Hard+ keeps what repairs and cools the car to the town shops. A
        // town shop always has 4 tyres per kind, a petrol station 1 to 3 in Hard and none in Hard+.
        internal static bool StockRange(int level, StockKind kind, bool petrolStation, out int min, out int max)
        {
            min = 1;
            max = 2;
            if (kind == StockKind.Tyres && !petrolStation) { min = 4; max = 4; }
            else if (kind == StockKind.Tyres) { max = 3; }
            if (level >= LevelHardPlus)
            {
                switch (kind)
                {
                    case StockKind.PetrolCan: min = 0; max = 1; break;
                    case StockKind.TyreKit: min = 0; max = 2; break;
                    case StockKind.EngineKit: min = max = petrolStation ? 0 : 2; break;
                    case StockKind.Water: min = max = petrolStation ? 0 : 1; break;
                    case StockKind.Oil: if (petrolStation) { min = 0; max = 1; } break;
                    default: if (petrolStation) { min = max = 0; } break;
                }
            }
            return level != Off;
        }

        // Whether all tyres of a shop are of one hardness (Tyres in shops' "full" does the same).
        // While Hard mode is on this rule replaces the Tyres in shops setting, which it locks off.
        internal static bool TyresOneHardness(int level) => level != Off;

        // The price of an engine repair kit: the game's 15, 20 in Hard+. What a shop pays for one
        // stays the game's.
        internal static float EngineKitPrice(int level, float gamePrice) => Pick(level, gamePrice, gamePrice, 20f);

        // Goods a shop does not buy in Hard+ (their sell value reads 0, which the shop refuses): empty
        // petrol cans, water and oil bottles, the motel's newspaper and its cups.
        internal const int NewspaperID = 208;
        internal const int CupID = 209;

        internal static bool Unsellable(int level, int objectID, bool emptyContainer) =>
            level >= LevelHardPlus && (emptyContainer || objectID == NewspaperID || objectID == CupID);

        // Whether the Laika dealer offers the tool rack to a car with this tool rack level
        // (ExtraUpgrades.toolRackLevel; the game offers the next level). Hard+ never offers level 3
        // (full repair): with level 2 or more fitted it offers no tool rack at all.
        internal static bool ToolRackOffered(int level, int rackLevel) => level < LevelHardPlus || rackLevel < 2;

        // Whether the Laika dealer offers the extra "Digital Dash-Display": not in Hard+.
        internal static bool DashOffered(int level) => level < LevelHardPlus;

        // The text of the notepad's durability line of a car part or tyre: the game's, but none in
        // Hard+ (the player judges wear by the part itself).
        internal static string NotepadDurability(int level, string gameText) => level >= LevelHardPlus ? string.Empty : gameText;

        // The text of a notepad line that tells how much is left (litres of fuel or water, the oil
        // mix, the battery's charge): in Hard+ only the capacity of a fitted tank stays ("7 / 24 Ltr
        // Fuel" becomes "24 Ltr Fuel"), every other line is empty.
        internal static string NotepadLevel(int level, string gameText)
        {
            if (level < LevelHardPlus || gameText == null) { return gameText; }
            int slash = gameText.IndexOf(" / ", StringComparison.Ordinal);
            return slash < 0 ? string.Empty : gameText.Substring(slash + 3);
        }

        // Whether the pause menu's "Return home" works: not in Hard+.
        internal static bool ReturnHomeAllowed(int level) => level < LevelHardPlus;

        // Total loss, Hard+ only (Hard has the pause menu's Return home): the car is complete, fuelled,
        // and charged, so nothing is missing that the player could add, and still no use. With all
        // parts fitted the game refuses to start only with an ignition coil or a battery at condition 0;
        // an engine at 0 still runs, with 40 % of the top speed, and counts too.
        internal const float TotalLossCharge = 1f;
        // The gauge reads 0 long before the tank is dry; the car runs until it is.
        internal const float TotalLossLitres = 0.1f;
        internal const string TotalLossQuestion = "Total loss! Do you want to return to Berlin?";

        internal static bool TotalLoss(int level, bool complete, float charge, float litres, float engine, float coil, float battery)
        {
            return level >= LevelHardPlus && complete && charge >= TotalLossCharge && litres >= TotalLossLitres
                && (engine <= 0f || coil <= 0f || battery <= 0f);
        }

        // Whether the app's one-time actions that put the save at home or in a town (Reset story,
        // Port to city) may be marked: not in Hard+, which forbids returning home.
        internal static bool OneTimeActionsAllowed(int level) => ReturnHomeAllowed(level);

        // The tooltip of those two buttons while Hard+ is selected.
        internal const string OneTimeActionsBlocked = "Not possible because Hard+ is on: returning home is forbidden.";

        // The line shown when the entry is clicked in Hard+.
        internal const string ReturnHomeRefused = "Hard+: you cannot return home.";

        // Share of the trade goods the game rolls for a shop.
        internal static float TradeGoodsShare(int level) => Pick(level, 1f, 0.75f, 0.5f);

        // A shop's count of one trade good: the level's share of the game's count, rounded down.
        internal static int TradeGoods(int level, int gameCount)
        {
            if (level == Off || gameCount <= 0) { return gameCount; }
            // The share as its decimal value, so 4 x 0.75 gives 3 and not 2.
            return (int)System.Math.Floor(gameCount * System.Math.Round(TradeGoodsShare(level), 6) + 1e-9);
        }

        // Factor on the motel room price.
        internal static float MotelPriceFactor(int level) => Pick(level, 1f, 1f, 1.5f);

        // The room price of a motel: the game's times the level's factor, rounded half up to whole
        // money (the price is an int).
        internal static int MotelPrice(int level, int gamePrice) => (int)Math.Floor(gamePrice * (double)MotelPriceFactor(level) + 0.5);

        // Banned goods per border post.
        internal static int IllegalGoods(int level) => Pick(level, 1, 1, 2);

        // The banned-good table slot of a post (FixBannedGoodsRules): off the slot the game computed
        // (the route level, minus 1 after continuing a game in a town); in Hard mode the border's
        // number minus 1 (border: the town of the post's hub, see "Newspaper" below), so a load or
        // the direction never changes it and the newspaper can name it.
        internal static int FirstBannedSlot(int level, int gameSlot, int border) => level == Off ? gameSlot : border - 1;

        // The slot of Hard+'s second banned good, the border's number; -1: none.
        internal static int SecondBannedSlot(int level, int border) => IllegalGoods(level) > 1 ? border : -1;

        // The banned goods of a post in Hard mode from the table of FixBannedGoodsRules (the economy
        // state is saved, so a load gives the same goods): the first at FirstBannedSlot, Hard+'s
        // second at SecondBannedSlot; -1: none (the game's good stays, or no second good).
        internal static int FirstBanned(int level, int gameSlot, int border, int state) =>
            FixBannedGoodsRules.Banned(FirstBannedSlot(level, gameSlot, border), state);

        internal static int SecondBanned(int level, int border, int state)
        {
            int slot = SecondBannedSlot(level, border);
            return slot < 0 ? -1 : FixBannedGoodsRules.Banned(slot, state);
        }

        // ---- Newspaper: the banned goods of the town's posts ----
        //
        // Towns by Hub_CitySpawn.countryHUBCode, the route levels' numbering: 1 Dresden, 2 Sturovo,
        // 3 Letenye, 4 Dubrovnik, 5 Malko Tarnovo, 6 Istanbul. A town hub holds one post with two
        // checks: BorderLogic (out of the town, away from home) and BorderLogicReturn (into the
        // town's country on the way home). Both cross the same border, numbered by the town: border
        // k lies between towns k and k + 1. Hard mode looks the banned goods up by that border
        // (FirstBannedSlot, SecondBannedSlot), so the newspaper can name them before a post is built.

        // The country of a town, as the newspaper names it.
        internal static readonly string[] TownCountries = { "Germany", "Germany", "Czechoslovakia", "Hungary", "Yugoslavia", "Bulgaria", "Turkey" };

        // The trade goods by ObjectPickup.supplyNumber.
        internal static readonly string[] GoodNames = { "alcohol", "pharmaceuticals", "coffee", "textiles", "tobacco", "meat" };

        internal const int FirstTown = 1, LastTown = 6;

        // The newspaper's line when nothing is banned (Goods never banned).
        internal const string NothingBanned = "Nothing banned";

        // Whether a read in town covers a check: the town's own way out (border town) and its way home,
        // which crosses the previous town's border into that town's country.
        internal static bool ReadCovers(int readTown, int postTown, bool homebound) =>
            readTown >= FirstTown && (homebound ? postTown == readTown - 1 : postTown == readTown);

        // The goods banned at border (Hard mode's lookup; distinct, first good first).
        internal static List<int> BannedAt(int level, int border, int state)
        {
            var goods = new List<int>();
            int first = FirstBanned(level, border, border, state);
            int second = SecondBanned(level, border, state);
            if (first >= 0) { goods.Add(first); }
            if (second >= 0 && second != first) { goods.Add(second); }
            return goods;
        }

        // "Banned in <country>: <good>[, <good>]" for one check.
        internal static string BannedLine(int country, IList<int> goods)
        {
            var names = new List<string>();
            foreach (int g in goods) { if (g >= 0 && g < GoodNames.Length) { names.Add(GoodNames[g]); } }
            return "Banned in " + TownCountries[country] + ": " + string.Join(", ", names.ToArray());
        }

        // The newspaper's lines in town (one per check the town reaches: the way out, then the way
        // home); one "Nothing banned" when no good is banned; none outside the towns.
        internal static List<string> NewsLines(int level, int town, int state, bool nothingBanned)
        {
            var lines = new List<string>();
            if (town < FirstTown || town > LastTown) { return lines; }
            if (nothingBanned) { lines.Add(NothingBanned); return lines; }
            if (town < LastTown) { lines.Add(BannedLine(town + 1, BannedAt(level, town, state))); }
            if (town > FirstTown) { lines.Add(BannedLine(town - 1, BannedAt(level, town - 1, state))); }
            return lines;
        }

        // The saved read: the day (Director.daysPassed) and the town, as one number.
        internal const string NewsReadKey = "norasNewspaperRead";
        internal static int NewsReadValue(int day, int town) => day * 10 + town;
        internal static int NewsReadTown(int value, int day) => value >= 0 && value / 10 == day ? value % 10 : -1;

        // The marks of a post's board in Hard mode: hidden until the town's newspaper was read that day.
        // Hard+ hides the whole board.
        internal static bool ShowsBannedMarks(int level, int readTown, int postTown, bool homebound) =>
            level == LevelHard ? ReadCovers(readTown, postTown, homebound) : level == Off;

        internal static bool ShowsBannedBoard(int level) => level != LevelHardPlus;

        // What a shop pays for a tyre or one of the seven engine parts it would buy; 0: the game's
        // price.
        internal static float PartSellPrice(int level) => Pick(level, 0f, 0f, 1f);

        // The seven engine parts by ObjectPickup.engineString (the game's part prefabs; the water
        // tank's is "WaterContainer"). Extras and paints have none.
        internal static readonly string[] EngineParts = { "EngineBlock", "Carburettor", "AirFilter", "IgnitionCoil", "Battery", "FuelTank", "WaterContainer" };

        internal static bool IsEnginePart(string engineString) => engineString != null && EngineParts.Contains(engineString, StringComparer.Ordinal);

        // The share of the game's sell value a shop pays for a tyre (Hard; Hard+ pays PartSellPrice).
        internal static float TyreSellShare(int level) => Pick(level, 1f, 0.5f, 1f);

        // What a shop pays for an item: for a tyre or engine part the shop would buy (game value
        // above 0) Hard+'s fixed part price; in Hard a tyre pays its share of the game's value,
        // rounded to cents (at least 0.01), engine parts the game's; everything else, and a part the
        // shop refuses (0), as the game.
        internal static float PartSellValue(int level, float gameValue, string engineString, bool tyre)
        {
            if (gameValue <= 0f) { return gameValue; }
            float price = PartSellPrice(level);
            if (price > 0f) { return tyre || IsEnginePart(engineString) ? price : gameValue; }
            float share = TyreSellShare(level);
            if (!tyre || share >= 1f) { return gameValue; }
            return Math.Max(0.01f, (float)Math.Round(gameValue * share, 2));
        }

        // Share of the crates along the road that are spawned.
        internal static float CrateChance(int level) => Pick(level, 1f, 1f, 0.5f);

        // The most of its slots a crate is filled with: the game's count of goods is capped at this
        // share of the slots (rounded down).
        internal static float CrateFill(int level) => Pick(level, 1f, 0.8f, 0.7f);

        // Share of the game's chance that a crate holds wine.
        internal static float WineShare(int level) => Pick(level, 1f, 1f, 0.5f);

        // The crates of a road piece: each of the game's count is kept with CrateChance (one draw in
        // [0, 1) per crate).
        internal static int CrateCount(int level, int gameCount, Func<double> draw)
        {
            float chance = CrateChance(level);
            if (chance >= 1f || gameCount <= 0) { return gameCount; }
            int kept = 0;
            for (int i = 0; i < gameCount; i++) { if (draw() < chance) { kept++; } }
            return kept;
        }

        // The slots a crate really fills with its good (BoxContents.SpawnContents): alcohol (good 0)
        // at most 6, 3, or 1 by the box size (2, 1, 0), every other good all its slots.
        internal static int CrateSlots(int good, int boxSize, int slots)
        {
            if (good != 0) { return slots; }
            int bottles = boxSize == 2 ? 6 : boxSize == 1 ? 3 : boxSize == 0 ? 1 : slots;
            return Math.Min(slots, bottles);
        }

        // The goods in a crate: the game's count, never more than CrateFill of the slots the good
        // uses, rounded down, but at least one, so a one-bottle crate the game fills is not emptied.
        internal static int CrateGoodsCount(int level, int gameCount, int slots)
        {
            float fill = CrateFill(level);
            if (fill >= 1f) { return gameCount; }
            // The share as its decimal value, so 10 x 0.7 gives 7 and not 6.
            int cap = Math.Max(1, (int)Math.Floor(slots * Math.Round(fill, 6) + 1e-9));
            return Math.Min(gameCount, cap);
        }

        // The good of a crate (BoxContents.rndContents, 0 alcohol .. 5 munitions) from the game's
        // roll: alcohol is kept with WineShare (keep in [0, 1)), otherwise it becomes other (1..5,
        // drawn equally), so the other goods share what alcohol loses.
        internal static int CrateGood(int level, int gameGood, double keep, int other)
        {
            if (gameGood != 0 || WineShare(level) >= 1f || keep < WineShare(level)) { return gameGood; }
            return other;
        }

        // Whether a crate holds an engine repair kit instead of goods: in Hard+ one in seven of the big
        // crates (BoxContents.boxSize 2), as if the kit were a seventh kind next to the six goods.
        internal const int BigCrate = 2;
        internal static float KitChance(int level) => Pick(level, 0f, 0f, 1f / 7f);
        internal static bool CrateHoldsKit(int level, int boxSize, double draw) => boxSize == BigCrate && draw < KitChance(level);

        // The road conditions a route may roll (RouteGenerator.currentRoadCondition: 0 good, 1 poor,
        // 2 bad).
        internal static bool[] RoadAllowed(int level) => Pick(level, new[] { true, true, true }, new[] { true, true, true }, new[] { false, true, true });

        // Factor on the potholes and oil spills of a bad road.
        internal static float RoadWorse(int level) => Pick(level, 1f, 1f, 1.2f);

        // A bad road piece rolls Random.Range(count + low, count + high) potholes or oil spills from
        // the Director's base count (SpawnContinue.SpawnPotHoles; potholes low 3, high 7; oil 2, 5).
        // The base count that scales the mean of that range by factor, rounded to the nearest:
        // potholes 5 -> 7 (8..11 -> 10..13), oil 2 -> 3 (4..6 -> 5..7).
        internal static int WorseRoadCount(int count, int low, int high, float factor)
        {
            double mean = (low + high - 1) / 2.0;
            return (int)Math.Floor((count + mean) * factor - mean + 0.5);
        }

        // The stop-off of a route: RouteGenerator.routeNStopOff (0 petrol station, 1 scrapyard), or
        // NoStopOff for a route without one (routeNStopOffPoint 0). From the game's roll and the
        // route's length in pieces; draw in [0, 1). Hard: a scrapyard becomes a petrol station (draw
        // below 0.5) or none, and a 4-piece route (280 km) has no petrol station; Hard+: a petrol
        // station only on a 6-piece route (420 km), no scrapyard.
        internal const int NoStopOff = -1;
        internal const int PetrolStationStop = 0;
        internal const int ScrapyardStop = 1;

        internal static int StopOff(int level, int gameKind, double draw, int segments)
        {
            if (level == Off || gameKind == NoStopOff) { return gameKind; }
            int kind = gameKind;
            if (level == LevelHard && kind == ScrapyardStop) { kind = draw < 0.5 ? PetrolStationStop : NoStopOff; }
            else if (level >= LevelHardPlus && kind == ScrapyardStop) { kind = NoStopOff; }
            return kind == PetrolStationStop && !PetrolStationAllowed(level, segments) ? NoStopOff : kind;
        }

        // Whether a route of this length in pieces may have a petrol station.
        internal static bool PetrolStationAllowed(int level, int segments) =>
            level == LevelHard ? segments > 4 : level < LevelHardPlus || segments >= 6;

        // Whether World info leaves out a line: Hard hides the stop-off lines, Hard+ shows Region and
        // Route only.
        internal static bool InfoLineHidden(int level, InfoStrings.Line line)
        {
            if (level == Off || line == InfoStrings.Line.Region || line == InfoStrings.Line.Route) { return false; }
            if (line == InfoStrings.Line.FuelStations || line == InfoStrings.Line.Scrapyards) { return true; }
            return level >= LevelHardPlus;
        }

        // World info's lines (in the order of InfoStrings.Line) without the ones the level hides.
        internal static string[] InfoLines(int level, string[] lines)
        {
            if (level == Off || lines == null) { return lines; }
            var kept = new List<string>(lines.Length);
            for (int i = 0; i < lines.Length; i++)
            {
                if (!InfoLineHidden(level, (InfoStrings.Line)i)) { kept.Add(lines[i]); }
            }
            return kept.ToArray();
        }

        // ---- The pending reset ----

        // The marker in the settings folder, next to mods.ini: the app writes it when Apply turns
        // Hard mode on, the game resets the save at the next title screen and deletes it. A file and
        // not a mods.ini key, so that the selection, its comparison, and the game's own writes of
        // mods.ini do not carry it.
        internal const string MarkerFile = "hardmode-reset.txt";
        const string PendingKey = "pending";

        internal enum MarkerStep { Keep, Write, Delete }

        // What a change of Hard mode from before to after (mods.ini values) does to the marker:
        // off to a level and Hard to Hard+ write it, a level to off deletes it, anything else keeps
        // it as it is (Hard+ to Hard is no reset: Hard+ is the harder run).
        internal static MarkerStep MarkerAction(string before, string after)
        {
            if (!IsLevel(after)) { return MarkerStep.Delete; }
            return LevelOf(after) > LevelOf(before) ? MarkerStep.Write : MarkerStep.Keep;
        }

        // ---- The level in the save ----

        // The reset and a new game in Hard mode write the level into the save (1 Hard, 2 Hard+). A
        // save without it, such as one backed up before the reset and put back afterwards, is reset
        // at the title screen while Hard mode is on; a save of Hard+ counts for Hard too. The app's
        // save editor shows it read only.
        internal const string SaveMarkKey = "norasHardModeLevel";

        // Whether a save marked with mark (0 when the key is missing) may be played at level.
        internal static bool SaveMarkCovers(int mark, string level) => !IsLevel(level) || mark >= LevelOf(level);

        // The marker's text: a comment line and the level it was written for (informative only).
        internal static string FormatMarker(string level)
        {
            return "# Noras Jalopy Mods: Hard mode resets the save when the game shows its title screen next.\r\n"
                + PendingKey + "=" + (level ?? "").ToLowerInvariant() + "\r\n";
        }

        // Whether the marker's text asks for a reset: any "pending=" line, whatever its value, so a
        // damaged value still resets.
        internal static bool ParseMarker(string text)
        {
            if (string.IsNullOrEmpty(text)) { return false; }
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (line.StartsWith("#", StringComparison.Ordinal) || eq <= 0) { continue; }
                if (string.Equals(line.Substring(0, eq).Trim(), PendingKey, StringComparison.OrdinalIgnoreCase)) { return true; }
            }
            return false;
        }

        // ---- The reset of the save ----

        // The money after the reset; also a new game's money in Hard+.
        internal const int HardMoney = 100;
        internal const int HardPlusMoney = 50;

        internal static int StartMoney(string level) => IsHard(level) ? HardMoney : HardPlusMoney;

        // The money a new game starts with when it is not the game's 100: Hard+ only.
        internal static bool NewGameMoney(string value, out int money)
        {
            money = HardPlusMoney;
            return string.Equals(value, HardPlus, StringComparison.OrdinalIgnoreCase);
        }

        // The AI traffic density (ES2 "aiCount") Hard+ holds: the title menu's maximum.
        internal const int TrafficDensity = 4;

        // Whether the level holds the traffic at its maximum.
        internal static bool HoldsTraffic(int level) => level >= LevelHardPlus;

        // The file of the cargo: boot, roof rack, baskets, the home storages, and their shared value
        // lists. The reset deletes it and writes back the flags of the bought home storages, so the
        // storages stay but are empty.
        internal const string InventoryFile = "inventorySave.txt";
        internal static readonly string[] HomeStorageFlags =
        {
            "inventorySave.txt?tag=home1InventoryInstalled", "inventorySave.txt?tag=home2InventoryInstalled", "inventorySave.txt?tag=home3InventoryInstalled",
            "inventorySave.txt?tag=home4InventoryInstalled", "inventorySave.txt?tag=home5InventoryInstalled",
        };

        // The dirt of the car and its windows, deleted as a new game does (MainMenuClickers.EraseSaveData).
        internal static readonly string[] DirtKeys =
        {
            "frntDirt", "rearDirt", "frntlsideDirt", "frntrsideDirt", "rearlsideDirt", "rearrsideDirt",
            "doorlsideDirt", "doorlsideDirt2", "doorrsideDirt", "doorrsideDirt2",
            "frontWindowDirtRim", "frontWindowDirtWipers", "frontWindowDirtSmudge", "frontLeftWindowDirt", "frontRightWindowDirt",
            "rearLeftWindowDirt", "rearRightWindowDirt", "rearWindowDirt",
            "flWheelDirt", "frWheelDirt", "rlWheelDirt", "rrWheelDirt",
        };

        // The save keys the reset writes after the inventory file: the car as a new game has it
        // before the tutorial's assembly (Laika fan's reset: no parts, no tyres, no extras, the right
        // door fitted and dented, no paint, no sticker) and clean; at home in Berlin with the story
        // not done but the tutorial done (without uncleTutorialCompleted the scene runs the tutorial
        // and mainMenu.SaveData leaves the car out of the save), so the uncle offers the journey and
        // the cabinets in the garage hold the starter parts and tyres; the town left behind
        // (hubSpawn.txt), its economy state, and the stolen goods flag (which would put junk into the
        // emptied boot) gone; the AI traffic at its maximum (Hard+ only); and the level's money, the whole part
        // and the cents of Money with cents together, so both agree. Not among them: the odometer,
        // the statistics, the settings and key bindings, the plate, the day counter, the diary stamps,
        // and the country trade statistics.
        internal static List<EcoLaikaFanRules.KeyChange> ResetKeys(string level)
        {
            var list = EcoLaikaFanRules.ResetKeys();
            foreach (string key in DirtKeys) { list.Add(new EcoLaikaFanRules.KeyChange(key, EcoLaikaFanRules.KeyOp.Delete, 0)); }
            list.Add(new EcoLaikaFanRules.KeyChange("uncleStoryCompleted", EcoLaikaFanRules.KeyOp.Delete, 0));
            list.Add(new EcoLaikaFanRules.KeyChange(FixUncleStoryRules.Key, EcoLaikaFanRules.KeyOp.Delete, 0));
            list.Add(new EcoLaikaFanRules.KeyChange("uncleTutorialCompleted", EcoLaikaFanRules.KeyOp.Bool, 1));
            list.Add(new EcoLaikaFanRules.KeyChange("routeLevel", EcoLaikaFanRules.KeyOp.Int, 0));
            list.Add(new EcoLaikaFanRules.KeyChange("hubSpawn.txt", EcoLaikaFanRules.KeyOp.Delete, 0));
            list.Add(new EcoLaikaFanRules.KeyChange("economyState", EcoLaikaFanRules.KeyOp.Delete, 0));
            list.Add(new EcoLaikaFanRules.KeyChange("savedStolenGoods", EcoLaikaFanRules.KeyOp.Delete, 0));
            list.Add(new EcoLaikaFanRules.KeyChange(NewsReadKey, EcoLaikaFanRules.KeyOp.Delete, 0));
            if (!IsHard(level)) { list.Add(new EcoLaikaFanRules.KeyChange("aiCount", EcoLaikaFanRules.KeyOp.Int, TrafficDensity)); }
            int money = StartMoney(level);
            list.Add(new EcoLaikaFanRules.KeyChange(EcoMoneyCentsRules.WholeKey, EcoLaikaFanRules.KeyOp.Int, money));
            list.Add(new EcoLaikaFanRules.KeyChange(EcoMoneyCentsRules.SaveKey, EcoLaikaFanRules.KeyOp.Int, EcoMoneyCentsRules.Encode(money, 0)));
            list.Add(new EcoLaikaFanRules.KeyChange(SaveMarkKey, EcoLaikaFanRules.KeyOp.Int, LevelOf(level)));
            return list;
        }
    }
}
