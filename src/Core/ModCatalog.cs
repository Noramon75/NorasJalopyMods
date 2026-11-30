using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NorasJalopyMods.Core
{
    public enum ModTab { QualityOfLife, Cheats, Economy, Graphics }

    public sealed class ModConflict
    {
        public ModConflict(string otherKey, string reason) { OtherKey = otherKey; Reason = reason; }
        public string OtherKey { get; }
        // Shown as "Not possible because <reason>".
        public string Reason { get; }
    }

    // Colour of a three-way switch position: grey (the game's behavior), amber, green, red.
    public enum SwitchTone { Off, Partial, On, Red }

    public sealed class ModOption
    {
        public ModOption(string value, string label) { Value = value; Label = label; Position = -1; }

        // An option of a three-way switch: position 0 (left), 1 (middle), or 2 (right).
        public ModOption(string value, string label, int position, SwitchTone tone) : this(value, label)
        {
            Position = position;
            Tone = tone;
        }

        // Written to mods.ini.
        public string Value { get; }
        public string Label { get; }
        // -1 for a choice in a drop-down list.
        public int Position { get; }
        public SwitchTone Tone { get; }
    }

    public sealed class ModInfo
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public ModTab Tab { get; set; }
        public string Category { get; set; }
        // Possible bugs or game breaks; the app shows a warning symbol.
        public bool Warning { get; set; }
        public string WarningText { get; set; }
        public IList<ModConflict> Conflicts { get; set; } = new List<ModConflict>();
        // Mods that must be on while this one is set differently from the game
        // (Fully stocked wrecks needs the wreck fix); the app switches them on and keeps them on.
        public IList<string> Requires { get; set; } = new List<string>();
        // Choices instead of on/off; the first one is the game's own behavior (mod off).
        public IList<ModOption> Options { get; set; } = new List<ModOption>();
        public bool HasOptions => Options.Count > 0;
        // The options are the three positions of a switch instead of a list.
        public bool ThreeWay => Options.Count == 3 && Options.All(o => o.Position >= 0);
        // A switch plus a drop-down list: off = the first option (the game),
        // on = the option chosen in the list, which holds the other options.
        public bool SwitchWithList { get; set; }
        // Steam achievements the mod prevents or endangers (null: none); the app shows a trophy with
        // this text as its tooltip: red for "Prevents: " and "Endangers: ", orange for
        // "May prevent: " (only under a condition the player can check, such as items still missing).
        public string Achievements { get; set; }
        // More text behind a "?" next to the name (for example the default keys).
        public string Help { get; set; }
        // The switch shows the opposite of the mods.ini key: on = the game's behavior (key not
        // set), off = key set. Used where "on" is the natural default (Weather: "can occur").
        public bool Inverted { get; set; }
        // Mods of the same category with this set must not all be selected (with Inverted: at
        // least one switch stays on); the text is the reason shown.
        public string KeepOne { get; set; }
    }

    // All mods of this version, in display order. Keys are the mods.ini keys (ModKeys).
    public sealed class ModCatalog
    {
        public ModCatalog(IEnumerable<ModInfo> mods)
        {
            Mods = mods.ToList();
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var m in Mods)
            {
                if (!keys.Add(m.Key)) { throw new ArgumentException("Duplicate mod key " + m.Key); }
            }
            // Conflicts are symmetric: "A conflicts with B" also blocks A while B is selected.
            foreach (var m in Mods)
            {
                foreach (var c in m.Conflicts)
                {
                    if (!keys.Contains(c.OtherKey)) { throw new ArgumentException($"{m.Key}: unknown conflict {c.OtherKey}"); }
                }
                foreach (var r in m.Requires)
                {
                    if (!keys.Contains(r)) { throw new ArgumentException($"{m.Key}: unknown requirement {r}"); }
                }
                if (m.Options.Count == 1) { throw new ArgumentException($"{m.Key}: a mod with options needs at least two"); }
                if (m.Options.Any(o => o.Position >= 0) && !(m.Options.Count == 3 && m.Options.Select(o => o.Position).OrderBy(p => p).SequenceEqual(new[] { 0, 1, 2 })))
                {
                    throw new ArgumentException($"{m.Key}: a three-way switch needs exactly the positions 0, 1, and 2");
                }
            }
        }

        public IReadOnlyList<ModInfo> Mods { get; }

        public ModInfo Find(string key) => Mods.FirstOrDefault(m => string.Equals(m.Key, key, StringComparison.OrdinalIgnoreCase));

        // Pre-compile game code, named in the app's hint at Start game.
        public ModInfo PreCompile => Find(ModKeys.PreCompile);

        // Why the mod cannot be selected together with the current selection, or null.
        public string BlockReason(string key, ICollection<string> selected)
        {
            var mod = Find(key);
            if (mod == null) { return null; }
            foreach (var c in mod.Conflicts)
            {
                if (selected.Contains(c.OtherKey)) { return c.Reason; }
            }
            if (mod.KeepOne != null && KeepOneGroup(mod).All(m => m.Key == mod.Key || selected.Contains(m.Key))) { return mod.KeepOne; }
            foreach (var other in Mods)
            {
                if (other.Key == key || !selected.Contains(other.Key)) { continue; }
                foreach (var c in other.Conflicts)
                {
                    if (string.Equals(c.OtherKey, key, StringComparison.OrdinalIgnoreCase)) { return c.Reason; }
                }
            }
            return null;
        }

        IEnumerable<ModInfo> KeepOneGroup(ModInfo mod) => Mods.Where(m => m.KeepOne != null && m.Category == mod.Category);

        // Why the mod has to stay on with the current settings ("required by <name>."), or null.
        public string RequiredBy(string key, ModSettings settings)
        {
            foreach (var m in Mods)
            {
                if (!settings.IsActive(m)) { continue; }
                if (m.Requires.Any(r => string.Equals(r, key, StringComparison.OrdinalIgnoreCase))) { return "required by " + m.Name + "."; }
            }
            return null;
        }

        // Every pair of selected mods that conflict, as "<name> + <name>: <reason>", and every
        // keep-one group that is selected completely, as "<category>: <reason>".
        public IList<string> Violations(ICollection<string> selected)
        {
            var result = new List<string>();
            foreach (var first in Mods.Where(m => m.KeepOne != null).GroupBy(m => m.Category).Select(g => g.First()))
            {
                if (KeepOneGroup(first).All(m => selected.Contains(m.Key))) { result.Add(first.Category + ": " + first.KeepOne); }
            }
            foreach (var m in Mods)
            {
                if (!selected.Contains(m.Key)) { continue; }
                foreach (var c in m.Conflicts)
                {
                    if (selected.Contains(c.OtherKey)) { result.Add($"{m.Name} + {Find(c.OtherKey).Name}: {c.Reason}"); }
                }
                foreach (var r in m.Requires)
                {
                    if (!selected.Contains(r)) { result.Add($"{m.Name} needs {Find(r).Name}."); }
                }
            }
            return result;
        }

        // Notes shown at the top of a category box.
        public static IReadOnlyDictionary<string, string> CategoryNotes { get; } = new Dictionary<string, string>
        {
            ["Weather"] = "Choose which weather can occur when the game rolls the weather.",
        };

        // "game" (switch off), then the 24 full hours.
        static List<ModOption> FixedTimeOptions()
        {
            var options = new List<ModOption> { new ModOption("game", "game") };
            for (int h = 0; h < 24; h++) { options.Add(new ModOption(h.ToString(CultureInfo.InvariantCulture), h.ToString("00", CultureInfo.InvariantCulture) + ":00")); }
            return options;
        }

        static ModInfo Weather(string key, string name) => new ModInfo
        {
            Key = key, Name = name, Tab = ModTab.Cheats, Category = "Weather", Inverted = true, Description = "",
            KeepOne = "at least one weather has to stay possible.",
        };

        public static ModCatalog Current { get; } = new ModCatalog(new[]
        {
            new ModInfo
            {
                Key = ModKeys.WreckBootFix, Name = "Fix error in wreck generation", Tab = ModTab.QualityOfLife, Category = "Stability",
                Description = "Fixes a game error that leaves about one wreck in 16 without tyres and licence plate.",
                Help = "When the game fills the boot of an abandoned wreck, nine of its ten checks are off by one. About one wreck in 16 then hits an entry that does not exist: the game stops filling that wreck, so it gets no more boot items, no tyres, and no licence plate, and the log shows an IndexOutOfRangeException in abandonCar.SpawnBoot.\n\nWith the fix that roll gives a paint can or a decal instead, as the game's own tenth check already does.\n\nFully stocked wrecks needs it and switches it on.",
            },
            new ModInfo
            {
                Key = ModKeys.PreCompile, Name = "Pre-compile game code", Tab = ModTab.QualityOfLife, Category = "Stability",
                Description = "Makes the game's random crashes (\"Oops! The game crashed\") much rarer.",
                Help = "Jalopy runs on an old 64-bit version of the Mono runtime (Unity 4.5). It translates the game's code into machine code only when a piece of code runs for the first time. Those translated pieces call each other with jumps that reach at most 2 GiB in memory.\n\nThe game uses so much memory that code translated late in a session lands far away from the code translated at the start, close to that 2 GiB limit. When a jump crosses it, it lands in the wrong place and the game stops with \"Oops! The game crashed\". This happens at random at a first action of a session: getting into the car, switching on the lights, choosing a route, buying storage. It is a bug of the game's runtime, not of a mod, and the mods hardly change the risk.\n\nThis option translates the code of the game, of the engine, and of the mods at the title screen, while the memory is still nearly empty, so all of it lies close together. Later actions then need almost no new code, and the long jumps no longer happen.\n\nCost: the title screen takes about one and a half seconds longer once per game start. Saves, achievements, and the game's behavior are not changed. The risk becomes much smaller but not zero: the little code that is still translated later can land near the limit.",
            },
            new ModInfo
            {
                Key = ModKeys.PriceInfo, Name = "Price ratings", Tab = ModTab.QualityOfLife, Category = "Information",
                Description = "Adds a price rating and the average price to trade goods in the inspector notepad.",
                Help = "The rating appears after the buy value in a shop or after the sell value once you own the good, followed by the average price. Example: \"Buy: 7.3 \u22D9 \u00D813.8\".\n\n> \u226B \u22D9\tgood to very good price\n< \u226A \u22D8\tbad to very bad price\nno symbol\taverage price\n\nThe reference is the good's usual price range across all countries.",
            },
            new ModInfo
            {
                Key = ModKeys.PriceBothValues, Name = "Buy and sell value", Tab = ModTab.QualityOfLife, Category = "Information",
                Description = "Always shows both buy and sell values in the inspector notepad.",
            },
            new ModInfo
            {
                Key = ModKeys.DoorIcons, Name = "Door icons", Tab = ModTab.QualityOfLife, Category = "Information",
                Description = "Marks openable doors with an exit sign. Also marks locked doors when Open all doors is on.",
            },
            new ModInfo
            {
                Key = ModKeys.LootMarkers, Name = "Crate and wreck markers", Tab = ModTab.QualityOfLife, Category = "Information",
                Description = "Shows an arrow above unopened crates and above wrecks that still have parts.",
            },
            new ModInfo
            {
                Key = ModKeys.InfoText, Name = "World info", Tab = ModTab.QualityOfLife, Category = "Information",
                Description = "Shows the region, the economy level, and what lies on the current route at the top left.",
                Help = "Shows lines at the top left of the screen: the country you are in (Region), its economy level (Economy), and the route you are driving: its length and road condition, the petrol stations and scrapyards on it, the crates (normal + locked) and the wrecks the game placed along it. The route lines show a dash until a route is chosen in the map book (at home, in town, and after sleeping). The mod's debug messages, if switched on, are drawn below them.\n\nThe crates and wrecks are counted once when the route appears and stay as they are when you open or take them.\n\nThe economy level is one number from 1 to 5 for the whole trip. The game rolls it whenever the game starts at home: a new game, or loading a save made at home. On the road it keeps the saved number, also after loading, and driving from country to country does not change it; the next trip from home gets a new one. The same number gives each country its own prices: it decides, per country, which trade goods the shops and petrol stations stock scarce and dear, which plentiful and cheap, and which they only buy (see docs/trade-prices.md in the project). The game code gives no ranking of the levels, so a higher number is not better or worse, only a different set of prices.",
            },
            new ModInfo
            {
                Key = ModKeys.ExtraButtons, Name = "Extra key bindings", Tab = ModTab.QualityOfLife, Category = "Controls",
                Description = "Adds keyboard controls for the car and a key for running on foot.",
                // Short on purpose: the keys themselves are listed on the game's page.
                Help = "Adds a number of new key functions: in the car (lights, indicators, horn, doors, windows, the key, the travel book and more) and on foot (running).\n\nYou can see and change all of them in the game's options menu: Options > Gameplay > key input, then the KEYS button at the bottom left.",
            },
            new ModInfo
            {
                Key = ModKeys.MirrorPosition, Name = "Wing mirror position", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "Sets the wing mirror to its second position when loading the game.",
            },
            new ModInfo
            {
                Key = ModKeys.CloseBootAndBonnet, Name = "Close boot and bonnet when driving off", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "Releasing the handbrake closes an open boot and bonnet.",
            },
            new ModInfo
            {
                Key = ModKeys.CloseDoors, Name = "Close doors when driving off", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "Releasing the handbrake closes the driver's and passenger's door. Locked doors stay as they are.",
            },
            new ModInfo
            {
                Key = ModKeys.LaikaDriver, Name = "Laika driver", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "Shows a Laika driver in the driver's seat of your car.",
                Help = "off: as in the game, nobody is shown.\nthird person: the driver is shown while you sit in the car with the third-person view on (needs Third-person view).\nin the car: the driver is shown whenever you sit in the car.\n\nWhile driving his hands are on the steering wheel, otherwise in his lap.",
                Options =
                {
                    new ModOption("game", "off", 0, SwitchTone.Off),
                    new ModOption("thirdperson", "third person", 1, SwitchTone.Partial),
                    new ModOption("seated", "in the car", 2, SwitchTone.On),
                }
            },
            new ModInfo
            {
                Key = ModKeys.CloseMapAfterRoute, Name = "Close map after route selection", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "Closes the travel book a moment after you choose a route in it.",
            },
            new ModInfo
            {
                Key = ModKeys.InsertKey, Name = "Insert the key when getting in", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "Sitting down in the driver's seat puts the car key into the ignition. The engine is not started.",
            },
            new ModInfo
            {
                Key = ModKeys.KeepItemsInCar, Name = "Keep items when getting in", Tab = ModTab.QualityOfLife, Category = "Car", Warning = true,
                WarningText = "Held items stay in your hands while you drive; heavy items and loose ones may behave oddly.",
                Description = "Getting into the car keeps the items in your hands.",
            },
            new ModInfo
            {
                Key = ModKeys.PaintWholeCar, Name = "Paint the whole car", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "Spraying a body part paints the whole outside, spraying an interior part the whole interior.",
            },
            new ModInfo
            {
                Key = ModKeys.BatteryWhileEngineRuns, Name = "No battery drain while the engine runs", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "Prevents battery drain while the engine is running.",
                Conflicts = { new ModConflict(ModKeys.NoDrainBattery, "Unlimited battery charge already keeps the charge in every case.") }
            },
            new ModInfo
            {
                Key = ModKeys.RepairedPartsValue, Name = "Repaired parts gain value", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "Updates a part's sell value to its condition after a repair with the repair kit or the tool rack.",
            },
            new ModInfo
            {
                Key = ModKeys.SlopeAssist, Name = "Less slope braking", Tab = ModTab.QualityOfLife, Category = "Driving", Warning = true,
                WarningText = "Wheels may spin on wet or steep roads.",
                Description = "Reduces speed loss when driving uphill.",
                Help = "Uphill, with throttle, the driven wheels get up to half again as much power, depending on the slope. On the flat nothing changes, and the top speed stays the same.",
            },
            new ModInfo
            {
                Key = ModKeys.MinUphillSpeed, Name = "Minimum uphill speed", Tab = ModTab.QualityOfLife, Category = "Driving", Warning = true,
                WarningText = "Wheels may spin on wet or steep roads.",
                Description = "Below 30 km/h the car gets up to twice the power uphill.",
            },
            new ModInfo
            {
                Key = ModKeys.AutoIgnition, Name = "Automatic ignition", Tab = ModTab.QualityOfLife, Category = "Driving",
                Description = "In the driver's seat with the key inserted, holding accelerate or reverse starts the engine and drives off.",
                Help = "Holding accelerate or reverse cranks the engine like holding the ignition key; battery, fuel, and parts decide as in the game whether it starts. After a failed start, press again. Once the engine runs with the key still held, the handbrake is released as with a click on the steering wheel. Gamepads are not covered.",
            },
            new ModInfo
            {
                Key = ModKeys.UncleRidesAlong, Name = "Uncle rides along", Tab = ModTab.QualityOfLife, Category = "Driving",
                Description = "After the story, the uncle sits in the passenger seat again. His suitcase there is hidden.",
                Help = "Only when the story was already finished when you loaded the game, so not on the morning right after his farewell. He is only shown: he does not talk, and the story stays finished.\n\nThe suitcase holds the uncle's letters; while it is hidden they cannot be read.",
                Achievements = "May prevent: the letter achievements (\"State Denial, August 1989\" ... \"Goodbye\", read the uncle's letter in each country) while diary stamps are still missing. After the story the letters are read at the suitcase on the passenger seat, which this mod hides.",
            },
            new ModInfo
            {
                Key = ModKeys.OdometerMapKm, Name = "Map distance on odometer", Tab = ModTab.QualityOfLife, Category = "Odometer",
                Description = "Adds about the route's map distance to the odometer.",
            },
            new ModInfo
            {
                Key = ModKeys.OdometerFix, Name = "Odometer fix", Tab = ModTab.QualityOfLife, Category = "Odometer",
                Description = "Fixes the odometer at high total distances.",
                Help = "The game stores the total distance with limited precision. From about 262,000 km on, the odometer counts too little; from about 524,000 km on, it stops, so the 999,999 km achievement cannot be reached.\n\nThis fix adds the distance exactly. Below 262,000 km nothing changes.",
            },
            new ModInfo
            {
                Key = ModKeys.LaikaAllExtras, Name = "All extras in every Laika shop", Tab = ModTab.QualityOfLife, Category = "Laika shop",
                Description = "Every Laika shop stocks all 7 extras.",
            },
            new ModInfo
            {
                Key = ModKeys.LaikaMorePaints, Name = "More paints and decals", Tab = ModTab.QualityOfLife, Category = "Laika shop",
                Description = "Every Laika shop offers 2 paints, 2 pearl paints, and 3 decals.",
                Help = "The paints and decals page of the Laika catalogue shows 7 offers instead of 4, always in this order:\n\nSlots 1-2\tpaints: colour the part you spray\nSlots 3-4\tpearl paints: change only the shine of the part, its colour stays\nSlots 5-7\tdecals: stickers for the car\n\nThe offers are drawn at random from all paints and decals of the game.",
            },
            new ModInfo
            {
                Key = ModKeys.NoDoubleExtras, Name = "Can't buy extras twice", Tab = ModTab.QualityOfLife, Category = "Laika shop",
                Description = "Hides installed extras from the shop. The tool rack stays available until its highest level.",
            },
            new ModInfo
            {
                Key = ModKeys.MotelRoom1A, Name = "Always room 1A", Tab = ModTab.QualityOfLife, Category = "Motel",
                Description = "Always assigns motel room 1A.",
            },
            new ModInfo
            {
                Key = ModKeys.FourTyresPerKind, Name = "Four tyres per kind", Tab = ModTab.QualityOfLife, Category = "Shops",
                Description = "Every market and petrol station offers 4 road, 4 wet, and 4 off-road tyres, all of one hardness per shop.",
            },
            new ModInfo
            {
                Key = ModKeys.BasketCollects, Name = "Basket collects", Tab = ModTab.QualityOfLife, Category = "Shops", Warning = true,
                WarningText = "Moves items between your hands in a new way; an item may end up in an unexpected hand.",
                Description = "Clicking an item while you carry a basket puts it straight into the basket; one hand must be free.",
                Help = "Works with the shop basket and other carried containers with their own storage, in any hand. One hand must be free: the item passes through it on its way into the basket.\n\nWith several baskets the item goes into the first one in hand order that has room, where the game puts it when you place it yourself. If it fits in none, you pick it up as usual. Items lying in a basket you carry are taken out as usual. The car key, passport, wallet, wheels, and the car jack never go into a basket.",
            },
            new ModInfo
            {
                Key = ModKeys.AutoPassport, Name = "Automatic passport handover", Tab = ModTab.QualityOfLife, Category = "Border & routes",
                Description = "Automatically hands over the passport at the border window.",
            },
            new ModInfo
            {
                Key = ModKeys.AutoPayFines, Name = "Automatic fine payment", Tab = ModTab.QualityOfLife, Category = "Border & routes",
                Description = "Automatically pays border fines when the wallet holds enough money.",
            },
            new ModInfo
            {
                Key = ModKeys.AutoRoute, Name = "Automatic route selection", Tab = ModTab.QualityOfLife, Category = "Border & routes", Warning = true,
                WarningText = "Drive up to a gate slowly: it only starts to open about 12 m before it, and a car that hits it can block it. Near the town gate the route is also chosen before you pick one yourself or turn around, which can get in the way when the motel is close to it.",
                Description = "Selects the first route at the border, the home gate, and the town gates when none is chosen.",
            },
            new ModInfo
            {
                Key = ModKeys.RouteInfo, Name = "Route info", Tab = ModTab.QualityOfLife, Category = "Border & routes",
                Description = "Shows length, stop, weather, and road of the route that Automatic route selection chose.",
            },
            new ModInfo
            {
                Key = ModKeys.BorderDriveOn, Name = "Drive on after border control", Tab = ModTab.QualityOfLife, Category = "Border & routes",
                Description = "When the border lets you pass, the handbrake is released as with a click on the steering wheel.",
            },
            new ModInfo
            {
                Key = ModKeys.InfiniteMoney, Name = "Infinite money", Tab = ModTab.Cheats, Category = "Money",
                Description = "Sets the wallet to 10,000 and keeps it there when buying or selling.",
            },
            new ModInfo
            {
                Key = ModKeys.ShopsBuyEverything, Name = "Shops buy every good", Tab = ModTab.Cheats, Category = "Money",
                Description = "Shops pay for goods they refuse, such as broken parts and empty bottles, at the game's lowest sell value.",
            },
            new ModInfo
            {
                Key = ModKeys.MotelGuestMoney, Name = "Motel guests give money", Tab = ModTab.Cheats, Category = "Money",
                Description = "Controls whether motel guests slide money under the door when you knock.",
                Options =
                {
                    new ModOption("game", "at random", 1, SwitchTone.Partial),
                    new ModOption("always", "always", 2, SwitchTone.On),
                    new ModOption("never", "never", 0, SwitchTone.Red),
                }
            },
            new ModInfo
            {
                Key = ModKeys.NoWearParts, Name = "No engine wear or window cracks", Tab = ModTab.Cheats, Category = "Wear & consumption",
                Description = "Prevents engine part wear and window cracks from crashes.",
                Help = "Protected parts: engine block, carburettor, air filter, fuel tank, water tank, ignition coil, and battery. Crashes also do not crack the windows.",
            },
            new ModInfo
            {
                Key = ModKeys.NoWearTyres, Name = "No tyre wear", Tab = ModTab.Cheats, Category = "Wear & consumption",
                Description = "Prevents tyre wear.",
            },
            new ModInfo
            {
                Key = ModKeys.NoDrainFuelAndOil, Name = "Unlimited fuel and oil", Tab = ModTab.Cheats, Category = "Wear & consumption",
                Description = "Prevents fuel consumption and keeps the fuel-oil mix unchanged.",
                Achievements = "Prevents: Rite of passage (run out of fuel).",
            },
            new ModInfo
            {
                Key = ModKeys.NoDrainWater, Name = "Unlimited water", Tab = ModTab.Cheats, Category = "Wear & consumption",
                Description = "Prevents water loss from the washer spray and from leaks.",
            },
            new ModInfo
            {
                Key = ModKeys.NoDrainBattery, Name = "Unlimited battery charge", Tab = ModTab.Cheats, Category = "Wear & consumption",
                Description = "Prevents the battery from losing charge.",
            },
            new ModInfo
            {
                Key = ModKeys.RepairKitUnlimited, Name = "Unlimited repair kit", Tab = ModTab.Cheats, Category = "Repairs",
                Description = "Prevents the repair kit from being used up.",
            },
            new ModInfo
            {
                Key = ModKeys.TyreKitUnlimited, Name = "Unlimited tyre repair kit", Tab = ModTab.Cheats, Category = "Repairs",
                Description = "Keeps the tyre repair kit in your hand after each repair.",
            },
            new ModInfo
            {
                Key = ModKeys.SuperRepairKit, Name = "Super repair kit", Tab = ModTab.Cheats, Category = "Repairs",
                Description = "Fully restores parts and tyres with the repair kit, the tool rack spanner, or the tyre repair kit; each repair costs one normal use.",
            },
            new ModInfo
            {
                Key = ModKeys.TyreKitAlwaysRepairs, Name = "Tyre repair kit always repairs", Tab = ModTab.Cheats, Category = "Repairs",
                Description = "Repairs any tyre by a third of a new tyre, also unmounted tyres.",
            },
            new ModInfo
            {
                Key = ModKeys.SpongeUnlimited, Name = "Unlimited sponge", Tab = ModTab.Cheats, Category = "Cleaning",
                Description = "Keeps the sponge clean without needing the bucket.",
            },
            new ModInfo
            {
                Key = ModKeys.SuperCleaner, Name = "Super cleaner", Tab = ModTab.Cheats, Category = "Cleaning",
                Description = "Completely cleans a part with one wipe.",
            },
            new ModInfo
            {
                Key = ModKeys.CarNeverDirty, Name = "Car never dirty", Tab = ModTab.Cheats, Category = "Cleaning",
                Description = "Prevents dirt from dirt roads, grass, and puddles, and cleans the car when a save is loaded.",
                Achievements = "Prevents: Proud Owner (clean dirt off the car 50 times).",
            },
            new ModInfo
            {
                Key = ModKeys.ScrapyardParts, Name = "Scrapyard parts", Tab = ModTab.Cheats, Category = "Parts",
                Description = "Controls how many scrapyard shelf slots hold a part.",
                Options =
                {
                    new ModOption("game", "game", 0, SwitchTone.Off),
                    new ModOption("half", "half of the slots", 1, SwitchTone.Partial),
                    new ModOption("all", "all slots", 2, SwitchTone.On),
                }
            },
            new ModInfo
            {
                Key = ModKeys.WreckParts, Name = "Fully stocked wrecks", Tab = ModTab.Cheats, Category = "Parts",
                Description = "Abandoned wrecks always hold every engine part and four tyres.",
                // The game's boot bug would cost such a wreck its tyres.
                Requires = { ModKeys.WreckBootFix },
            },
            new ModInfo
            {
                Key = ModKeys.OpenDoors, Name = "Open all doors", Tab = ModTab.Cheats, Category = "World access", Warning = true,
                WarningText = "Doors without a built interior may lead into unfinished areas.",
                Description = "Allows locked doors to be opened without a key.",
            },
            new ModInfo
            {
                Key = ModKeys.ScrapyardGate, Name = "Scrapyard gate always works", Tab = ModTab.Cheats, Category = "World access",
                Description = "Keeps all scrapyard gate parts intact, with just enough fuel and charge to open it once.",
            },
            new ModInfo
            {
                Key = ModKeys.LaikaBerlin, Name = "Laika shop in Berlin", Tab = ModTab.Cheats, Category = "World access",
                Description = "Opens the closed Laika shop next to your home, with shopkeeper and full catalogue.",
                Help = "closed: as in the game.\nafter Turkey: the shop opens once the uncle's story is over (he leaves you in Istanbul).\nopen: the shop is open from the start.\n\nWhat you buy appears in front of the shop, as in the town shops.",
                Options =
                {
                    new ModOption("game", "closed", 0, SwitchTone.Off),
                    new ModOption("turkey", "after Turkey", 1, SwitchTone.Partial),
                    new ModOption("always", "open", 2, SwitchTone.On),
                }
            },
            new ModInfo
            {
                Key = ModKeys.NoBorderSearch, Name = "No border search", Tab = ModTab.Cheats, Category = "Border",
                Description = "Makes the border guard let you through without searching the car.",
            },
            new ModInfo
            {
                Key = ModKeys.NoBorderFines, Name = "No border fines", Tab = ModTab.Cheats, Category = "Border",
                Description = "Disables border fines for driving offences and illegal goods.",
            },
            new ModInfo
            {
                Key = ModKeys.NoIllegalGoods, Name = "No illegal goods", Tab = ModTab.Cheats, Category = "Border",
                Description = "Prevents trade goods from being banned.",
            },
            new ModInfo
            {
                Key = ModKeys.IgnoreStolenGoods, Name = "Ignore stolen goods", Tab = ModTab.Cheats, Category = "Border",
                Description = "Excludes stolen goods from border searches.",
            },
            new ModInfo
            {
                Key = ModKeys.NoKarma, Name = "Stolen goods stay", Tab = ModTab.Cheats, Category = "Border",
                Description = "Unpaid goods in the boot and on the roof are never swapped for junk overnight.",
                Achievements = "Prevents: Garbage Cannot (experienced karma).",
            },
            new ModInfo
            {
                Key = ModKeys.HighAcceleration, Name = "High acceleration", Tab = ModTab.Cheats, Category = "Driving", Warning = true,
                WarningText = "Wheels may spin, and the car is hard to control on wet roads.",
                Description = "The car accelerates three times as fast, forwards and in reverse, and a push by hand moves it three times as hard; the top speeds stay the same.",
                // Both raise the same torque; together uphill they gave up to 4.5 times.
                Conflicts =
                {
                    new ModConflict(ModKeys.SlopeAssist, "High acceleration already gives the car more power uphill too."),
                    new ModConflict(ModKeys.MinUphillSpeed, "High acceleration already gives the car more power uphill too."),
                },
            },
            new ModInfo
            {
                Key = ModKeys.NoAirTilt, Name = "No tilt in mid-air", Tab = ModTab.Cheats, Category = "Driving",
                Description = "While no wheel touches the ground, the car cannot pitch or roll any further: it keeps the tilt of the take-off and does not tumble.",
            },
            new ModInfo
            {
                Key = ModKeys.WeightlessItems, Name = "Weightless items", Tab = ModTab.Cheats, Category = "Driving",
                Description = "Goods, parts, crates, and other items in the car add no weight. Installed car parts keep their weight.",
            },
            // Weather: one switch per weather, on = it can occur (the game's default).
            Weather(ModKeys.WeatherNoSun, "Sun"),
            Weather(ModKeys.WeatherNoLightRain, "Light rain"),
            Weather(ModKeys.WeatherNoHeavyRain, "Heavy rain"),
            Weather(ModKeys.WeatherNoFog, "Fog"),
            new ModInfo
            {
                Key = ModKeys.ThirdPerson, Name = "Third-person view", Tab = ModTab.Graphics, Category = "Camera & visibility", Warning = true,
                WarningText = "The camera may clip into walls or trees. The mouse still aims from the driver's seat.",
                Description = "Press V in the car to switch between the driver's view and a camera behind the car.",
            },
            new ModInfo
            {
                Key = ModKeys.ViewDistance, Name = "Longer view distance", Tab = ModTab.Graphics, Category = "Camera & visibility", Warning = true,
                WarningText = "May lower the frame rate.",
                Description = "Doubles the far view distance, halves the fog, and keeps object detail at greater distances.",
            },
            new ModInfo
            {
                Key = ModKeys.NoDustClouds, Name = "No particles from the car", Tab = ModTab.Graphics, Category = "Visuals",
                Description = "Removes your car's dust clouds on dirt roads, smoke on grass, tyre smoke when skidding, and exhaust smoke.",
            },
            new ModInfo
            {
                Key = ModKeys.RemoveBackSeatBundle, Name = "Hide back seat bundle", Tab = ModTab.Graphics, Category = "Visuals",
                Description = "Hides the covered bundle on the back seat.",
            },
            new ModInfo
            {
                Key = ModKeys.SilentAlarmClock, Name = "Silent alarm clock", Tab = ModTab.Graphics, Category = "Sounds",
                Description = "Silences the alarm clock at home when the game starts.",
            },
            new ModInfo
            {
                Key = ModKeys.MotelNeighbours, Name = "???", Tab = ModTab.Graphics, Category = "Sounds",
                Description = "Did you hear that?",
            },
            new ModInfo
            {
                Key = ModKeys.MenuRevving, Name = "Revving in the main menu", Tab = ModTab.Graphics, Category = "Sounds",
                Description = "The Laika in the main menu starts its engine and revs it now and then. It does not drive off.",
            },
            new ModInfo
            {
                Key = ModKeys.FixedTime, Name = "Fixed time of day", Tab = ModTab.Graphics, Category = "Time of day", Warning = true,
                WarningText = "Untested combinations of time and weather may light the scene oddly.",
                Description = "Stops the clock at the chosen hour: sun, light, sky, and the clocks stay there. Sleeping still counts the days.",
                SwitchWithList = true,
                Options = FixedTimeOptions(),
            },
        });
    }
}
