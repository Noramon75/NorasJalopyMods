using System;
using System.Collections.Generic;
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
        // Bigger change to the game, built and tested on its own (plan: "deluxe").
        public bool Deluxe { get; set; }
        // Possible bugs or game breaks; the app shows a warning symbol.
        public bool Warning { get; set; }
        public string WarningText { get; set; }
        public IList<ModConflict> Conflicts { get; set; } = new List<ModConflict>();
        // Choices instead of on/off; the first one is the game's own behavior (mod off).
        public IList<ModOption> Options { get; set; } = new List<ModOption>();
        public bool HasOptions => Options.Count > 0;
        // The options are the three positions of a switch (user, 2026-11-28) instead of a list.
        public bool ThreeWay => Options.Count == 3 && Options.All(o => o.Position >= 0);
        // Steam achievements the mod prevents or endangers (null: none); the app shows a red trophy
        // with this text as its tooltip (user, 2026-11-28).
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
                if (m.Options.Count == 1) { throw new ArgumentException($"{m.Key}: a mod with options needs at least two"); }
                if (m.Options.Any(o => o.Position >= 0) && !(m.Options.Count == 3 && m.Options.Select(o => o.Position).OrderBy(p => p).SequenceEqual(new[] { 0, 1, 2 })))
                {
                    throw new ArgumentException($"{m.Key}: a three-way switch needs exactly the positions 0, 1, and 2");
                }
            }
        }

        public IReadOnlyList<ModInfo> Mods { get; }

        public ModInfo Find(string key) => Mods.FirstOrDefault(m => string.Equals(m.Key, key, StringComparison.OrdinalIgnoreCase));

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
            }
            return result;
        }

        // Notes shown at the top of a category box.
        public static IReadOnlyDictionary<string, string> CategoryNotes { get; } = new Dictionary<string, string>
        {
            ["Weather"] = "Which weather can occur when the game rolls it.",
        };

        static ModInfo Weather(string key, string name) => new ModInfo
        {
            Key = key, Name = name, Tab = ModTab.Cheats, Category = "Weather", Inverted = true, Description = "",
            KeepOne = "at least one weather has to stay possible.",
        };

        public static ModCatalog Current { get; } = new ModCatalog(new[]
        {
            new ModInfo
            {
                Key = ModKeys.PriceInfo, Name = "Price info", Tab = ModTab.QualityOfLife, Category = "Trading",
                Description = "The inspector notepad rates the price of trade goods.",
                Help = "The rating stands after the buy value in a shop and after the sell value once you own the good, " +
                    "followed by the average price, for example \"Buy: 7.3 \u22D9 \u00D813.8\".\n\n" +
                    "> \u226B \u22D9\ta good to very good price\n" +
                    "< \u226A \u22D8\ta bad to very bad price\n" +
                    "no symbol\tan average price\n\n" +
                    "The reference is the good's usual price range over all countries.",
            },
            new ModInfo
            {
                Key = ModKeys.PriceBothValues, Name = "Buy and sell value", Tab = ModTab.QualityOfLife, Category = "Trading",
                Description = "The inspector notepad always shows buy and sell value.",
            },
            new ModInfo
            {
                Key = ModKeys.DoorIcons, Name = "Door icons", Tab = ModTab.QualityOfLife, Category = "World",
                Description = "The game's exit sign floats above every door that can be opened (with Open all doors also above locked doors).",
            },
            new ModInfo
            {
                Key = ModKeys.ExtraButtons, Name = "Extra buttons", Tab = ModTab.QualityOfLife, Category = "Controls",
                Description = "Keys for the controls in the driver's seat, and a key to run.",
                Help = "Default keys:\n\n" +
                    "Space\thandbrake\nF\thazard lights\nH\thorn (hold)\nJ\tignition (hold to crank)\nK\twipers\nL\tlights\nR\tradio\n" +
                    "Left Shift\trun while walking\n\nThe keys work in the driver's seat. Changing them follows in a later version.",
            },
            new ModInfo
            {
                Key = ModKeys.RepairedPartsValue, Name = "Repaired parts gain value", Tab = ModTab.QualityOfLife, Category = "Trading",
                Description = "After a repair with the repair kit or the tool rack, a part's sell value follows its new condition.",
            },
            new ModInfo
            {
                Key = ModKeys.SilentAlarmClock, Name = "Silent alarm clock", Tab = ModTab.QualityOfLife, Category = "Home",
                Description = "The alarm clock at home does not ring when the game starts.",
            },
            new ModInfo
            {
                Key = ModKeys.MirrorPosition, Name = "Wing mirror", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "After loading, the wing mirror is in its second position.",
            },
            new ModInfo
            {
                Key = ModKeys.BatteryWhileEngineRuns, Name = "Battery keeps its charge while the engine runs", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "No drain while the engine runs.",
                Conflicts = { new ModConflict(ModKeys.NoDrainBattery, "No Drain: battery already keeps the charge in every case.") },
            },
            new ModInfo
            {
                Key = ModKeys.ThirdPerson, Name = "Third-person view", Tab = ModTab.QualityOfLife, Category = "Car", Warning = true,
                WarningText = "First version: the camera position is still being tuned and can end up in walls or trees. In this view the mouse still aims from the seat.",
                Description = "In the car, V switches to a view from behind the car and back.",
            },
            new ModInfo
            {
                Key = ModKeys.SlopeAssist, Name = "Less slope braking", Tab = ModTab.QualityOfLife, Category = "Driving", Warning = true,
                WarningText = "Changes the driving physics uphill. First version: the strength is still being tuned; on wet or steep roads the wheels may spin.",
                Description = "Uphill the car loses much less speed.",
            },
            new ModInfo
            {
                Key = ModKeys.MinUphillSpeed, Name = "Minimum uphill speed", Tab = ModTab.QualityOfLife, Category = "Driving", Warning = true,
                WarningText = "Changes the driving physics uphill. On wet or steep roads the wheels may spin.",
                Description = "Below 30 km/h the car climbs as if the road were flat.",
            },
            new ModInfo
            {
                Key = ModKeys.OdometerMapKm, Name = "Odometer counts map km", Tab = ModTab.QualityOfLife, Category = "Odometer",
                Description = "A route adds about its map distance to the odometer.",
            },
            new ModInfo
            {
                Key = ModKeys.OdometerFix, Name = "Odometer fix", Tab = ModTab.QualityOfLife, Category = "Odometer",
                Description = "Fixes the odometer at high total distances.",
                Help = "The game adds up the distance in a number with limited precision.\n\n" +
                    "From about 262,000 km on, the odometer loses part of every step and counts too slowly; " +
                    "from about 524,000 km on, it stops. The 999,999 km achievement is then out of reach.\n\n" +
                    "With this fix the distance is added up exactly. Below 262,000 km nothing changes.",
            },
            new ModInfo
            {
                Key = ModKeys.MotelRoom1A, Name = "Always room 1A", Tab = ModTab.QualityOfLife, Category = "Motel",
                Description = "The motel always gives you room 1A.",
            },
            new ModInfo
            {
                Key = ModKeys.LaikaAllExtras, Name = "Every Laika shop sells all extras", Tab = ModTab.QualityOfLife, Category = "Laika shop",
                Description = "Every Laika shop offers all 7 extras.",
            },
            new ModInfo
            {
                Key = ModKeys.LaikaMorePaints, Name = "More paints and decals", Tab = ModTab.QualityOfLife, Category = "Laika shop",
                Description = "Every Laika shop offers 7 paints and decals instead of 4.",
            },
            new ModInfo
            {
                Key = ModKeys.NoDoubleExtras, Name = "Can't buy extras twice", Tab = ModTab.QualityOfLife, Category = "Laika shop",
                Description = "Extras already on the car are not offered again; the tool rack until its highest level.",
            },
            new ModInfo
            {
                Key = ModKeys.AutoPassport, Name = "Hand over the passport automatically", Tab = ModTab.QualityOfLife, Category = "Border",
                Description = "At the border window the passport is handed over by itself.",
            },
            new ModInfo
            {
                Key = ModKeys.AutoPayFines, Name = "Pay border fines automatically", Tab = ModTab.QualityOfLife, Category = "Border",
                Description = "The fine is paid by itself when the wallet holds enough money.",
            },
            new ModInfo
            {
                Key = ModKeys.AutoRoute, Name = "Choose a route automatically", Tab = ModTab.QualityOfLife, Category = "Border",
                Description = "Arriving at the border without a route, the first one is chosen.",
            },
            new ModInfo
            {
                Key = ModKeys.RemoveBackSeatBundle, Name = "Remove the back seat bundle", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "Hides the covered bundle on the back seat of the car.",
            },
            new ModInfo
            {
                Key = ModKeys.NoWearParts, Name = "Engine parts", Tab = ModTab.Cheats, Category = "No Wear",
                Description = "Engine block, carburettor, air filter, fuel tank, water tank, ignition coil, and battery keep their condition; crashes do not crack the windows.",
            },
            new ModInfo
            {
                Key = ModKeys.NoWearTyres, Name = "Tyres", Tab = ModTab.Cheats, Category = "No Wear",
                Description = "Tyres keep their condition.",
            },
            new ModInfo
            {
                Key = ModKeys.NoDrainFuelAndOil, Name = "Fuel and oil", Tab = ModTab.Cheats, Category = "No Drain",
                Description = "Fuel is not used up, and the fuel-oil mix stays as it is.",
                Achievements = "Prevents: Rite of passage (run out of fuel). The fuel never runs out.",
            },
            new ModInfo
            {
                Key = ModKeys.NoDrainWater, Name = "Water", Tab = ModTab.Cheats, Category = "No Drain",
                Description = "The water in the water tank is not used up by the washer spray and does not leak.",
            },
            new ModInfo
            {
                Key = ModKeys.NoDrainBattery, Name = "Battery", Tab = ModTab.Cheats, Category = "No Drain",
                Description = "The battery keeps its charge.",
            },
            new ModInfo
            {
                Key = ModKeys.OpenDoors, Name = "Open all doors", Tab = ModTab.Cheats, Category = "World", Warning = true,
                WarningText = "Doors of buildings without an interior can lead into unbuilt parts of the world.",
                Description = "Every locked door can be opened (without a key!).",
            },
            // Weather: one switch per weather, on = it can occur (the game's default).
            Weather(ModKeys.WeatherNoSun, "Sun"),
            Weather(ModKeys.WeatherNoLightRain, "Light rain"),
            Weather(ModKeys.WeatherNoHeavyRain, "Heavy rain"),
            Weather(ModKeys.WeatherNoFog, "Fog"),
            new ModInfo
            {
                Key = ModKeys.SpongeUnlimited, Name = "Sponge never runs out", Tab = ModTab.Cheats, Category = "Cleaning",
                Description = "The sponge does not get dirty; no refilling at the bucket.",
            },
            new ModInfo
            {
                Key = ModKeys.SuperCleaner, Name = "Super cleaner", Tab = ModTab.Cheats, Category = "Cleaning",
                Description = "One wipe cleans a part completely.",
            },
            new ModInfo
            {
                Key = ModKeys.CarNeverDirty, Name = "Car never dirty", Tab = ModTab.Cheats, Category = "Cleaning",
                Description = "Dirt roads, grass, and puddles leave no dirt; the car is clean after loading a save.",
                Achievements = "Prevents: Proud Owner (clean dirt off the car 50 times). The car never gets dirty, so no wipe counts.",
            },
            new ModInfo
            {
                Key = ModKeys.RepairKitUnlimited, Name = "Repair kit unlimited", Tab = ModTab.Cheats, Category = "Repairs",
                Description = "The repair kit is never used up.",
            },
            new ModInfo
            {
                Key = ModKeys.SuperRepairKit, Name = "Super repair kit", Tab = ModTab.Cheats, Category = "Repairs",
                Description = "The repair kit, the spanner of the tool rack, and the tyre repair kit repair completely; each repair costs a normal use.",
            },
            new ModInfo
            {
                Key = ModKeys.TyreKitUnlimited, Name = "Tyre repair kit unlimited", Tab = ModTab.Cheats, Category = "Repairs",
                Description = "The tyre repair kit stays in your hand after a repair.",
            },
            new ModInfo
            {
                Key = ModKeys.TyreKitAlwaysRepairs, Name = "Tyre repair kit always repairs", Tab = ModTab.Cheats, Category = "Repairs",
                Description = "The tyre repair kit works like the repair kit: it repairs any tyre by one third, also loose tyres.",
            },
            new ModInfo
            {
                Key = ModKeys.NoBorderSearch, Name = "No border search", Tab = ModTab.Cheats, Category = "Border",
                Description = "The border guard never searches the car and always waves you through.",
            },
            new ModInfo
            {
                Key = ModKeys.NoBorderFines, Name = "No border fines", Tab = ModTab.Cheats, Category = "Border",
                Description = "No fines at the border: driving fines and fines for illegal goods.",
            },
            new ModInfo
            {
                Key = ModKeys.NoIllegalGoods, Name = "No illegal goods", Tab = ModTab.Cheats, Category = "Border",
                Description = "No trade good ever gets banned.",
            },
            new ModInfo
            {
                Key = ModKeys.IgnoreStolenGoods, Name = "Ignore stolen goods", Tab = ModTab.Cheats, Category = "Border",
                Description = "The border search ignores stolen goods.",
            },
            new ModInfo
            {
                Key = ModKeys.ViewDistance, Name = "Longer view distance", Tab = ModTab.Graphics, Category = "View", Warning = true,
                WarningText = "Can lower the frame rate.",
                Description = "You see twice as far: the far view distance is doubled, the fog halved, and distant objects keep their detail longer.",
            },
            new ModInfo
            {
                Key = ModKeys.NoDustClouds, Name = "No dust clouds", Tab = ModTab.Graphics, Category = "Driving",
                Description = "Driving on dirt roads raises no dust clouds, and grass no smoke.",
            },
            new ModInfo
            {
                Key = ModKeys.ScrapyardParts, Name = "Scrapyard parts", Tab = ModTab.Cheats, Category = "Loot",
                Description = "How many shelf slots of the scrapyard hold a part.",
                Options =
                {
                    new ModOption("game", "game", 0, SwitchTone.Off),
                    new ModOption("half", "half of the slots", 1, SwitchTone.Partial),
                    new ModOption("all", "all slots", 2, SwitchTone.On),
                },
            },
            new ModInfo
            {
                Key = ModKeys.WreckParts, Name = "Wrecks with all engine parts", Tab = ModTab.Cheats, Category = "Loot",
                Description = "Abandoned wrecks always have every engine part and four tyres.",
            },
            new ModInfo
            {
                Key = ModKeys.ScrapyardGate, Name = "Scrapyard gate always works", Tab = ModTab.Cheats, Category = "Loot",
                Description = "No part of the scrapyard gate is broken or missing; it has just enough fuel and charge to open once.",
            },
            new ModInfo
            {
                Key = ModKeys.MotelGuestMoney, Name = "Motel guests give money", Tab = ModTab.Cheats, Category = "Money",
                Description = "Knocking on the other motel doors: a guest slides money under the door.",
                Options =
                {
                    new ModOption("game", "at random", 1, SwitchTone.Partial),
                    new ModOption("always", "always", 2, SwitchTone.On),
                    new ModOption("never", "never", 0, SwitchTone.Red),
                },
            },
            new ModInfo
            {
                Key = ModKeys.InfiniteMoney, Name = "Infinite money", Tab = ModTab.Cheats, Category = "Money",
                Description = "The wallet is set to 10,000. Buying or selling does not change it.",
            },
        });
    }
}
