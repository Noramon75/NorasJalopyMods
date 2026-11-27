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

        // Every pair of selected mods that conflict, as "<name> + <name>: <reason>".
        public IList<string> Violations(ICollection<string> selected)
        {
            var result = new List<string>();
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

        public static ModCatalog Current { get; } = new ModCatalog(new[]
        {
            new ModInfo
            {
                Key = ModKeys.PriceInfo, Name = "Price info", Tab = ModTab.QualityOfLife, Category = "Trading",
                Description = "The inspector notepad rates the buy and sell value of trade goods, e.g. \"7.3 (Ø13.8 >>>)\": " +
                    "> to >>> is a good price, < to <<< a bad one, Ø the average price of the good.",
            },
            new ModInfo
            {
                Key = ModKeys.DoorIcons, Name = "Door icons", Tab = ModTab.QualityOfLife, Category = "World",
                Description = "The game's exit sign floats above every door that can be opened (with Open all doors also above locked doors).",
            },
            new ModInfo
            {
                Key = ModKeys.ExtraButtons, Name = "Extra buttons", Tab = ModTab.QualityOfLife, Category = "Controls",
                Description = "Keys in the driver's seat: Space handbrake, F hazard lights, H horn, J ignition, K wipers, L lights, R radio; " +
                    "Left Shift runs while walking. Fixed keys; rebinding follows in version 2.1.",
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
                Description = "After loading, the adjustable mirror is in its second position (the one a click gives), not in the first.",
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
                Key = ModKeys.NoWearTyres, Name = "No Wear: tyres", Tab = ModTab.Cheats, Category = "No Wear",
                Description = "Tyres keep their condition (driving, potholes, skidding).",
            },
            new ModInfo
            {
                Key = ModKeys.NoWearFuelAndOil, Name = "No Wear: fuel and oil", Tab = ModTab.Cheats, Category = "No Wear",
                Description = "Fuel is not used up, and the fuel-oil mix stays as it is.",
            },
            new ModInfo
            {
                Key = ModKeys.NoWearWater, Name = "No Wear: water", Tab = ModTab.Cheats, Category = "No Wear",
                Description = "The radiator water is not used up.",
            },
            new ModInfo
            {
                Key = ModKeys.NoWearParts, Name = "No Wear: engine parts", Tab = ModTab.Cheats, Category = "No Wear",
                Description = "Engine block, carburettor, and air filter keep their condition, and collisions do not damage parts.",
            },
            new ModInfo
            {
                Key = ModKeys.NoWearBattery, Name = "No Wear: battery", Tab = ModTab.Cheats, Category = "No Wear",
                Description = "The battery keeps its charge: no drain from radio, wipers, lights, or ceiling light with the engine off, from the horn, or from starting the engine.",
            },
            new ModInfo
            {
                Key = ModKeys.OpenDoors, Name = "Open all doors", Tab = ModTab.Cheats, Category = "World", Warning = true,
                WarningText = "Doors of buildings without an interior can lead into unbuilt parts of the world.",
                Description = "Every locked door opens without a key.",
            },
            new ModInfo
            {
                Key = ModKeys.Weather, Name = "Weather", Tab = ModTab.Cheats, Category = "Weather",
                Description = "Fixes the weather of the routes whenever the game rolls it (loading, sleeping, changing the map). Fog is a weather of its own in the game.",
                Options =
                {
                    new ModOption("default", "Game default"), new ModOption("sun", "Always sun"), new ModOption("lightrain", "Always light rain"),
                    new ModOption("heavyrain", "Always heavy rain"), new ModOption("fog", "Always fog"), new ModOption("nofog", "Never fog"),
                },
            },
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
