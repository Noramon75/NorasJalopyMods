using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core
{
    public enum ModTab { QualityOfLife, Cheats, Economy }

    public sealed class ModConflict
    {
        public ModConflict(string otherKey, string reason) { OtherKey = otherKey; Reason = reason; }
        public string OtherKey { get; }
        // Shown as "Not possible because <reason>".
        public string Reason { get; }
    }

    public sealed class ModOption
    {
        public ModOption(string value, string label) { Value = value; Label = label; }
        // Written to mods.ini.
        public string Value { get; }
        public string Label { get; }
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
            ["Weather"] = "Which weather can occur when the game rolls it (loading, sleeping, changing the map). All on is the game's weather. " +
                "Fog is a weather of its own in the game.",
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
                Description = "The inspector notepad rates the price of trade goods: the buy value in a shop, the sell value otherwise.\n" +
                    "> to >>>   a good price\n" +
                    "< to <<<   a bad price\n" +
                    "Ø   an average price",
            },
            new ModInfo
            {
                Key = ModKeys.PriceBothValues, Name = "Buy and sell value", Tab = ModTab.QualityOfLife, Category = "Trading",
                Description = "The notepad of a trade good shows its buy value and below it its sell value, also in a shop. " +
                    "With Price info both get the rating and the good's average price, e.g. \"7.3 >>  Ø13.8\".",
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
                Description = "After a repair with the repair kit or the tool rack, a part's sell value follows its new condition, like the game does for tyres.",
            },
            new ModInfo
            {
                Key = ModKeys.SilentAlarmClock, Name = "Silent alarm clock", Tab = ModTab.QualityOfLife, Category = "Home",
                Description = "The alarm clock at home does not ring when the game starts.",
            },
            new ModInfo
            {
                Key = ModKeys.MirrorPosition, Name = "Mirror shows the car", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "After loading, the wing mirror is in its second position (the one a click gives), so it shows the car.",
            },
            new ModInfo
            {
                Key = ModKeys.BatteryWhileEngineRuns, Name = "Battery keeps its charge while the engine runs", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "No drain while the engine runs (in the game only the horn drains then).",
                Conflicts = { new ModConflict(ModKeys.NoWearBattery, "No Wear: battery already keeps the charge in every case.") },
            },
            new ModInfo
            {
                Key = ModKeys.RemoveBackSeatBundle, Name = "Remove the back seat bundle", Tab = ModTab.QualityOfLife, Category = "Car",
                Description = "Hides the covered bundle on the back seat of the car.",
            },
            new ModInfo
            {
                Key = ModKeys.NoWearParts, Name = "Engine parts", Tab = ModTab.Cheats, Category = "No Wear",
                Description = "Engine block, carburettor, and air filter keep their condition, and collisions do not damage parts.",
            },
            new ModInfo
            {
                Key = ModKeys.NoWearFuelAndOil, Name = "Fuel and oil", Tab = ModTab.Cheats, Category = "No Wear",
                Description = "Fuel is not used up, and the fuel-oil mix stays as it is.",
            },
            new ModInfo
            {
                Key = ModKeys.NoWearWater, Name = "Water", Tab = ModTab.Cheats, Category = "No Wear",
                Description = "The radiator water is not used up.",
            },
            new ModInfo
            {
                Key = ModKeys.NoWearBattery, Name = "Battery", Tab = ModTab.Cheats, Category = "No Wear",
                Description = "The battery keeps its charge: no drain from radio, wipers, lights, or ceiling light with the engine off, from the horn, or from starting the engine.",
            },
            new ModInfo
            {
                Key = ModKeys.NoWearTyres, Name = "Tyres", Tab = ModTab.Cheats, Category = "No Wear",
                Description = "Tyres keep their condition (driving, potholes, skidding).",
            },
            new ModInfo
            {
                Key = ModKeys.OpenDoors, Name = "Open all doors", Tab = ModTab.Cheats, Category = "World", Warning = true,
                WarningText = "Doors of buildings without an interior can lead into unbuilt parts of the world.",
                Description = "Every locked door opens without a key.",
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
                Description = "One wipe cleans a part completely (normally three).",
            },
            new ModInfo
            {
                Key = ModKeys.CarNeverDirty, Name = "Car never dirty", Tab = ModTab.Cheats, Category = "Cleaning",
                Description = "Dirt roads, grass, and puddles leave no dirt; the car is clean after loading a save.",
            },
            new ModInfo
            {
                Key = ModKeys.RepairKitUnlimited, Name = "Repair kit unlimited", Tab = ModTab.Cheats, Category = "Repairs",
                Description = "The repair kit is never used up.",
            },
            new ModInfo
            {
                Key = ModKeys.TyreKitUnlimited, Name = "Tyre repair kit unlimited", Tab = ModTab.Cheats, Category = "Repairs",
                Description = "The tyre repair kit stays in your hand after a repair.",
            },
            new ModInfo
            {
                Key = ModKeys.TyreKitAlwaysRepairs, Name = "Tyre repair kit always repairs", Tab = ModTab.Cheats, Category = "Repairs",
                Description = "The tyre repair kit also repairs loose tyres, and a repaired tyre blows out only when fully worn (normally at a random point below half).",
            },
            new ModInfo
            {
                Key = ModKeys.NoBorderSearch, Name = "No border search", Tab = ModTab.Cheats, Category = "Border",
                Description = "The border guard never searches the car and always waves you through, even with contraband or stolen goods.",
            },
            new ModInfo
            {
                Key = ModKeys.NoBorderFines, Name = "No border fines", Tab = ModTab.Cheats, Category = "Border",
                Description = "No fines at the border: driving fines (red lights, hitting cars) and fines for found goods. Found goods are still taken away.",
            },
            new ModInfo
            {
                Key = ModKeys.NoIllegalGoods, Name = "No illegal goods", Tab = ModTab.Cheats, Category = "Border",
                Description = "No trade good is banned: no sign at the border, and searches find no banned goods (unpaid items still count).",
            },
            new ModInfo
            {
                Key = ModKeys.InfiniteMoney, Name = "Infinite money", Tab = ModTab.Cheats, Category = "Money",
                Description = "The wallet always holds 10000; buying, selling, and fines do not change it. Shops still have their own cash limit when buying from you.",
            },
        });
    }
}
