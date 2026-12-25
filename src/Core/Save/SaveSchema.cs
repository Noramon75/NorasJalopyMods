using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NorasJalopyMods.Core
{
    public enum SaveKind { Bool, Int, Float, Color, String, IntList, FloatList, StringList }

    // One known save value: its key, where the editor shows it, its type, and whether and in which
    // range it may be edited. Facts from the game 1.0 code (docs/save-format.md).
    public sealed class SaveField
    {
        internal SaveField(string key, string group, string label, SaveKind kind)
        {
            Key = key; Group = group; Label = label; Kind = kind;
        }

        public string Key { get; }
        public string Group { get; }
        public string Label { get; }
        public SaveKind Kind { get; }
        public bool Editable { get; internal set; }
        public double Min { get; internal set; } = double.NaN;
        public double Max { get; internal set; } = double.NaN;
        // The game itself writes values below Min and loads them without trouble (dirt wiped past
        // clean, a debt, a wrecked ignition coil): Min limits only what the editor accepts.
        public bool GameGoesBelowMin { get; internal set; }
        // Names of the int values 0, 1, 2, ... (or from Min on); empty for plain numbers.
        public IList<string> Choices { get; internal set; } = new string[0];
        // Shown with the value: achievements it can trigger, or why it is read only.
        public string Note { get; internal set; } = "";
        // A value a mod keeps in the save (the "Mod values" tab), not one of the game's.
        public bool IsMod { get; internal set; }
        // A key the game writes only as a marker: it exists or not, its value is not read.
        public bool PresenceOnly { get; internal set; }
        // An on/off value whose missing key means off (the game tests it with ES2.Exists): the
        // editor lists it also when the save does not hold it, and switching it off deletes the key.
        public bool OffWhenMissing { get; internal set; }
        // A value changed through CarEdit, with the game's catalogue (GameCatalogue): without the
        // catalogue it is read only and Note says why; with it, CatalogueNote says what the change
        // brings along.
        public bool NeedsCatalogue { get; internal set; }
        public string CatalogueNote { get; internal set; } = "";

        public bool Matches(Es2Record record)
        {
            if (record == null) { return false; }
            switch (Kind)
            {
                case SaveKind.Bool: return record.IsSingle && record.Type == Es2ValueType.Boolean;
                case SaveKind.Int: return record.IsSingle && record.Type == Es2ValueType.Int32;
                case SaveKind.Float: return record.IsSingle && record.Type == Es2ValueType.Single;
                case SaveKind.Color: return record.IsSingle && record.Type == Es2ValueType.Color;
                case SaveKind.String: return record.IsSingle && record.Type == Es2ValueType.String;
                case SaveKind.IntList: return record.IsList && record.Type == Es2ValueType.Int32;
                case SaveKind.FloatList: return record.IsList && record.Type == Es2ValueType.Single;
                case SaveKind.StringList: return record.IsList && record.Type == Es2ValueType.String;
                default: return false;
            }
        }

        // CheckRange for a value found in the save: null also below Min where the game goes there.
        public string CheckStored(double value)
        {
            return GameGoesBelowMin && value < Min ? null : CheckRange(value);
        }

        // Null when the number fits the field's range, otherwise the reason.
        public string CheckRange(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) { return Label + ": not a number."; }
            if (Kind == SaveKind.Int && Math.Floor(value) != value) { return Label + ": a whole number is needed."; }
            if (!double.IsNaN(Min) && value < Min) { return Label + ": at least " + Min.ToString(CultureInfo.InvariantCulture) + "."; }
            if (!double.IsNaN(Max) && value > Max) { return Label + ": at most " + Max.ToString(CultureInfo.InvariantCulture) + "."; }
            return null;
        }
    }

    // The save values the editor knows, in display order, and the rules that tie values together.
    // Keys the schema does not list are shown read only, grouped by their file.
    public static class SaveSchema
    {
        public const string Money = "Money and progress";
        public const string Statistics = "Statistics";
        public const string Story = "Story";
        public const string Parts = "Car parts";
        public const string Tyres = "Tyres";
        public const string Extras = "Extras";
        public const string Body = "Body and paint";
        public const string Dirt = "Dirt";
        public const string Town = "Town";
        public const string Inventory = "Inventory";
        public const string Settings = "Settings";
        public const string Other = "Other";
        public const string ModMoneyCents = "Money with cents";
        public const string ModCameraViews = "Camera views";
        public const string ModCockpit = "Cockpit settings are saved";
        public const string ModHardMode = "Hard mode";
        public const string ModStoryVignettes = "Story vignettes";
        public const string ModStoryRestart = "Restart story";

        public const string CentsKey = "norasMoneyInCents";
        public const string MoneyKey = "moneyAmount";

        const string NoCatalogue = "Read only without the game's data files: a part brings values of its own (capacity, durability, weight) that change with it.";
        const string NoCapacity = "Read only without the game's data files: the capacity comes from the fitted part.";
        const string NewPart = "A new part comes in full condition and is no original part; fuel and water stay up to its capacity.";
        const string TutorialNote = "Read only: before the tutorial is done the game does not save the car, so a save without it cannot go on.";
        const string StoryNote = "Off: the uncle comes along again from the next load on, as after a new game. Restart story in the pause menu also starts the trip again at home and gives a reward.";
        const string StampNote = "The stamp in the diary; the game only tests whether it is saved.";
        const string RouteNote = "Moves the save to that town as Port to city in the Cheat tab does: the player wakes in its motel, and the town is built afresh. The uncle stays where he was. Needs the tutorial done.";
        const string PuristNote = "The achievement Purist checks this flag of all parts and tyres when sleeping in Turkey.";
        const string DeadNote = "The game writes this value but never reads it.";

        // Condition: the unit of EngineComponent.durability, 3 or 4 for every part and tyre of the
        // catalogues; 0 is broken.
        const double MaxCondition = 4;

        static readonly string[] Countries = { "Germany", "Czechoslovakia", "Hungary", "Yugoslavia", "Bulgaria", "Turkey" };
        static readonly string[] CountryKeys = { "ger", "csfr", "hun", "yugo", "bul", "turk" };

        static readonly string[] PaintParts = { "Bonnet", "Frame", "IntFloor", "LDoor", "RDoor", "LHLight", "RHLight", "Roof", "Trunk" };

        // Built after the tables above (static fields initialise in order).
        public static readonly IList<SaveField> Fields = Build().AsReadOnly();

        static readonly Dictionary<string, SaveField> ByKey = Fields.ToDictionary(f => f.Key, StringComparer.Ordinal);

        // The groups in display order: the game's values first, then the mods'.
        public static IList<string> Groups => new[] { Money, Statistics, Story, Parts, Tyres, Extras, Body, Dirt, Town, Inventory, Settings, Other, ModMoneyCents, ModCameraViews, ModCockpit, ModHardMode, ModStoryVignettes, ModStoryRestart };

        // The field of a key: the known one, or a read-only one for a key the schema does not list.
        public static SaveField Describe(string key, Es2Record record)
        {
            if (ByKey.TryGetValue(key, out SaveField known)) { return known; }
            SaveGame.SplitKey(key, out string file, out string tag);
            string group = file.Equals("inventorySave.txt", StringComparison.OrdinalIgnoreCase) ? Inventory
                : file.Equals("hubSpawn.txt", StringComparison.OrdinalIgnoreCase) ? Town
                : Other;
            bool mod = (tag.Length > 0 ? tag : file).StartsWith("noras", StringComparison.Ordinal);
            return new SaveField(key, mod ? Other : group, tag.Length > 0 ? tag : file, KindOf(record))
            {
                IsMod = mod,
                Note = "Read only: the editor does not know this value.",
            };
        }

        public static SaveField Find(string key) => ByKey.TryGetValue(key, out SaveField f) ? f : null;

        // Every key of a save with its record, the known fields first in schema order, then the rest
        // by file and tag. Fields that are not saved are left out.
        public const string KeyBindingsKey = "keyboardInputs.txt?tag=assignedInputStrings";

        // The game's key bindings as rows of action, first key, second key: the list holds two keys
        // per action in the order of the game's key page (KeyBindingsFormat.SlotNames). Keys past
        // the known actions get the row "Slot n". Null when the record is no list of strings.
        public static IList<string[]> KeyBindingRows(Es2Record record)
        {
            if (record == null || !record.IsList || record.Type != Es2ValueType.String) { return null; }
            IList<string> keys = record.AsStringList();
            var rows = new List<string[]>();
            for (int i = 0; i < keys.Count; i += 2)
            {
                int action = i / 2;
                string name = action < KeyBindingsFormat.SlotNames.Length ? KeyBindingsFormat.SlotNames[action] : "Slot " + (action + 1);
                rows.Add(new[] { name, keys[i], i + 1 < keys.Count ? keys[i + 1] : "" });
            }
            return rows;
        }

        // The entries plus the on/off values that are off by their missing key (OffWhenMissing),
        // with a null record, so the editor can switch them on.
        public static IList<KeyValuePair<SaveField, Es2Record>> EditorEntries(SaveGame save)
        {
            var list = Entries(save).ToList();
            var shown = new HashSet<string>(list.Select(e => e.Key.Key), StringComparer.Ordinal);
            foreach (SaveField field in Fields.Where(f => f.OffWhenMissing && !shown.Contains(f.Key)))
            {
                list.Add(new KeyValuePair<SaveField, Es2Record>(field, null));
            }
            return list;
        }

        public static IList<KeyValuePair<SaveField, Es2Record>> Entries(SaveGame save)
        {
            var list = new List<KeyValuePair<SaveField, Es2Record>>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (SaveField field in Fields)
            {
                Es2Record record = save.Get(field.Key);
                if (record == null) { continue; }
                list.Add(new KeyValuePair<SaveField, Es2Record>(field, record));
                seen.Add(field.Key);
            }
            foreach (string file in save.FileNames)
            {
                foreach (Es2Record record in save.GetFile(file).Records)
                {
                    string key = record.Tag.Length == 0 ? file : file + "?tag=" + record.Tag;
                    if (seen.Add(key)) { list.Add(new KeyValuePair<SaveField, Es2Record>(Describe(key, record), record)); }
                }
            }
            return list;
        }

        // Problems the game would meet when loading the save: values of the wrong type, values
        // outside their range, and values missing beside the ones that need them (the game reads
        // those without checking and stops loading). Empty when nothing is wrong.
        public static IList<string> Check(SaveGame save)
        {
            var problems = new List<string>();
            foreach (SaveField field in Fields)
            {
                Es2Record record = save.Get(field.Key);
                if (record == null || field.PresenceOnly) { continue; }
                if (!field.Matches(record)) { problems.Add(field.Label + " (" + field.Key + ") is stored as another type than the game reads."); continue; }
                string range = null;
                if (field.Kind == SaveKind.Int) { range = field.CheckStored(record.AsInt()); }
                else if (field.Kind == SaveKind.Float) { range = field.CheckStored(record.AsFloat()); }
                if (range != null) { problems.Add(range); }
            }
            Need(save, problems, "waterTankWaterCharges", "a fitted water tank", () => IntOf(save, "waterTankID") > 0);
            foreach (string extra in new[] { "roofRack", "bullBar", "mudGuards", "dashUI", "lightRack", "toolRack" })
            {
                Need(save, problems, extra + "Weight", "the extra " + extra, () => save.Get(extra + "Installed") != null);
            }
            Need(save, problems, "toolRackLevel", "the tool rack", () => save.Get("toolRackInstalled") != null);
            Need(save, problems, "trabbiPaint.txt?tag=customDecalColor", "a sticker", () => IntOf(save, "customDecal") > 0);
            foreach (string part in PaintParts)
            {
                Need(save, problems, "trabbiPaint.txt?tag=customMetallicPaint" + part, "the paint of " + part, () => save.Get("trabbiPaint.txt?tag=customPaint" + part) != null);
            }
            foreach (string where in new[] { "boot", "roof" })
            {
                SameLength(save, problems, "inventorySave.txt?tag=" + where + "InventorySaveList", "inventorySave.txt?tag=" + where + "InventorySaveLocsSingle");
                SameLength(save, problems, "inventorySave.txt?tag=" + where + "InventorySaveList", "inventorySave.txt?tag=" + where + "InventoryTradeGoodsSmallIDSaveList");
            }
            return problems;
        }

        static int IntOf(SaveGame save, string key)
        {
            Es2Record r = save.Get(key);
            return r != null && r.IsSingle && r.Type == Es2ValueType.Int32 ? r.AsInt() : 0;
        }

        static void Need(SaveGame save, List<string> problems, string key, string what, Func<bool> needed)
        {
            if (needed() && save.Get(key) == null) { problems.Add(key + " is missing, but " + what + " needs it; the game stops loading without it."); }
        }

        static void SameLength(SaveGame save, List<string> problems, string a, string b)
        {
            Es2Record ra = save.Get(a), rb = save.Get(b);
            if (ra == null && rb == null) { return; }
            int na = Count(ra), nb = Count(rb);
            if (na != nb) { problems.Add(a + " and " + b + " belong together but hold " + na + " and " + nb + " entries."); }
        }

        static int Count(Es2Record r) => r != null && r.IsList && r.Type == Es2ValueType.Int32 ? r.AsIntList().Count : 0;

        static SaveKind KindOf(Es2Record r)
        {
            if (r == null) { return SaveKind.Int; }
            switch (r.Type)
            {
                case Es2ValueType.Boolean: return SaveKind.Bool;
                case Es2ValueType.Single: return r.IsList ? SaveKind.FloatList : SaveKind.Float;
                case Es2ValueType.String: return r.IsList ? SaveKind.StringList : SaveKind.String;
                case Es2ValueType.Color: return SaveKind.Color;
                default: return r.IsList ? SaveKind.IntList : SaveKind.Int;
            }
        }

        static List<SaveField> Build()
        {
            var f = new List<SaveField>();
            SaveField Add(string key, string group, string label, SaveKind kind, bool editable, double min = double.NaN, double max = double.NaN, string note = "")
            {
                var field = new SaveField(key, group, label, kind) { Editable = editable, Min = min, Max = max, Note = note };
                f.Add(field);
                return field;
            }

            void ByCatalogue(SaveField field, string note)
            {
                field.NeedsCatalogue = true;
                field.CatalogueNote = note;
            }

            // Money and progress
            Add(MoneyKey, Money, "Money", SaveKind.Int, true, 0, int.MaxValue).GameGoesBelowMin = true;
            Add("daysPassed", Money, "Days passed", SaveKind.Int, true, 0, 100000);
            Add("routeLevel", Money, "Position on the route", SaveKind.Int, true, 0, 6, RouteNote).Choices =
                new[] { "Home (Berlin)", "Dresden", "Sturovo", "Letenye", "Dubrovnik", "Malko Tarnovo", "Istanbul" };
            Add("economyState", Money, "Economy state", SaveKind.Int, false, 1, 6, "Read only: rolled by the game at home for the whole trip.");
            for (int i = 0; i < Countries.Length; i++)
            {
                Add(CountryKeys[i] + "GoodTracker", Money, "Trade earnings in " + Countries[i], SaveKind.Int, true, 0, int.MaxValue);
            }
            Add("odometerTotalDistance", Money, "Odometer (game units, 32 per km)", SaveKind.Float, true, 0, 999999 * 32.0,
                "The drive achievements unlock when the car drives on past 10,000, 50,000, 100,000, and 999,999 km.");
            Add("cleanedTimes", Money, "Times the car was cleaned", SaveKind.Int, true, 0, 100000,
                "The achievement Proud Owner unlocks at 50 cleanings.");

            // Statistics
            Add("footStepsCounter", Statistics, "Steps walked", SaveKind.Int, true, 0, int.MaxValue);
            Add("fuelUsedStats", Statistics, "Fuel used", SaveKind.Float, true, 0, 1e9);
            Add("tyrePoppedStats", Statistics, "Tyres popped", SaveKind.Int, true, 0, int.MaxValue);
            Add("topSpeedStats", Statistics, "Top speed", SaveKind.Float, true, 0, 1000);
            Add("repairKitsUsedStats", Statistics, "Repair kits used", SaveKind.Int, true, 0, int.MaxValue);

            // Story
            Add("uncleTutorialCompleted", Story, "Tutorial finished", SaveKind.Bool, false, note: TutorialNote);
            Add("uncleStoryCompleted", Story, "Story finished", SaveKind.Bool, true, note: StoryNote).OffWhenMissing = true;
            for (int i = 0; i < Countries.Length; i++)
            {
                SaveField stamp = Add("stampSave" + i, Story, "Diary stamp " + Countries[i], SaveKind.Bool, true, note: StampNote);
                stamp.PresenceOnly = true;
                stamp.OffWhenMissing = true;
            }
            Add("shopIsWelcomed", Story, "Shopkeeper greeted", SaveKind.Bool, true);
            Add("alarmSilent", Story, "Alarm clock muted", SaveKind.Bool, true);
            Add("savedStolenGoods", Story, "Stolen goods taken overnight", SaveKind.Bool, false, note: "Read only: the game clears it on the next load.");

            // Car parts
            foreach (var part in new[] { ("carEngine", "Engine"), ("ignitionCoil", "Ignition coil"), ("fuelTank", "Fuel tank"), ("carburettor", "Carburettor"), ("airFilter", "Air filter"), ("waterTank", "Water tank"), ("battery", "Battery") })
            {
                ByCatalogue(Add(part.Item1 + "ID", Parts, part.Item2 + ": part", SaveKind.Int, false, 0, double.NaN, NoCatalogue), part.Item1 == "battery" ? "A new battery comes in full condition and charged, and is no original part. The four batteries differ only in their maker." : NewPart);
                Add(part.Item1 + "Condition", Parts, part.Item2 + ": condition", SaveKind.Float, true, 0, MaxCondition).GameGoesBelowMin = part.Item1 == "ignitionCoil";
                Add(part.Item1 + "Purist", Parts, part.Item2 + ": original part", SaveKind.Bool, true, note: part.Item1 == "carburettor" ? DeadNote : PuristNote);
            }
            ByCatalogue(Add("fuelTankFuelAmount", Parts, "Fuel tank: litres", SaveKind.Float, false, 0, double.NaN, NoCapacity), "Up to the capacity of the fitted tank.");
            Add("fuelTankFuelMix", Parts, "Fuel tank: oil in the fuel", SaveKind.Int, true, 0, 3).Choices = new[] { "No oil", "Lean", "Optimal", "Rich" };
            ByCatalogue(Add("waterTankWaterCharges", Parts, "Water tank: charges", SaveKind.Int, false, 0, double.NaN, NoCapacity), "Up to the capacity of the fitted tank.");
            ByCatalogue(Add("batteryCharges", Parts, "Battery: charge", SaveKind.Float, false, 0, double.NaN, NoCapacity), "Up to the charge of a new battery of this kind.");

            // Tyres
            foreach (var wheel in new[] { ("fl", "Front left"), ("fr", "Front right"), ("rl", "Rear left"), ("rr", "Rear right") })
            {
                ByCatalogue(Add(wheel.Item1 + "WheelID", Tyres, wheel.Item2 + ": tyre", SaveKind.Int, false, 0, double.NaN, NoCatalogue), "A new tyre comes in full condition and is no original tyre; without a tyre the wheel stands on bricks.");
                ByCatalogue(Add(wheel.Item1 + "CompoundID", Tyres, wheel.Item2 + ": compound", SaveKind.Int, false, 0, 3, NoCatalogue), "The condition stays up to the durability of the tyre with this compound.");
                Add(wheel.Item1 + "WheelCondition", Tyres, wheel.Item2 + ": condition", SaveKind.Float, true, 0, MaxCondition);
                Add(wheel.Item1 + "TyrePurist", Tyres, wheel.Item2 + ": original tyre", SaveKind.Bool, true, note: PuristNote);
                Add(wheel.Item1 + "WheelDirt", Tyres, wheel.Item2 + ": dirt", SaveKind.Float, true, 0, 1).GameGoesBelowMin = true;
            }

            // Extras
            foreach (var extra in new[] { ("roofRack", "Roof rack"), ("bullBar", "Bull bar"), ("mudGuards", "Mud guards"), ("dashUI", "Digital dash"), ("lightRack", "Light rack"), ("toolRack", "Tool rack") })
            {
                SaveField fitted = Add(extra.Item1 + "Installed", Extras, extra.Item2 + ": fitted", SaveKind.Bool, false, note: "Read only without the game's data files: an extra brings its weight along.");
                fitted.PresenceOnly = true;
                fitted.OffWhenMissing = true;
                ByCatalogue(fitted, extra.Item1 == "roofRack" ? "Taking the roof rack off deletes the items on it." : "Fitting it adds its weight to the car.");
                Add(extra.Item1 + "Weight", Extras, extra.Item2 + ": weight", SaveKind.Int, false);
            }
            ByCatalogue(Add("toolRackLevel", Extras, "Tool rack: level", SaveKind.Int, false, 1, 3, "Read only without the game's data files: each level has a weight of its own."), "The weight changes with the level.");

            // Body and paint
            Add("doorFitted", Body, "Right door fitted", SaveKind.Bool, false);
            Add("carDoorRepaired", Body, "Right door repaired", SaveKind.Bool, false);
            ByCatalogue(Add("customDecal", Body, "Sticker", SaveKind.Int, false, 0, double.NaN, "Read only without the game's data files, which name the stickers."), "A sticker without a colour gets white.");
            Add("plateStringID", Body, "Licence plate", SaveKind.Int, false);
            Add("plateStringIDDate", Body, "Registration date", SaveKind.Int, false);
            foreach (string part in PaintParts)
            {
                Add("trabbiPaint.txt?tag=customPaint" + part, Body, "Paint: " + PaintName(part), SaveKind.Color, true);
                Add("trabbiPaint.txt?tag=customMetallicPaint" + part, Body, "Shine: " + PaintName(part), SaveKind.Color, true);
            }
            Add("trabbiPaint.txt?tag=customDecalColor", Body, "Sticker colour", SaveKind.Color, true);

            // Dirt
            foreach (var dirt in new[] { ("frntDirt", "Front"), ("rearDirt", "Rear"), ("frntlsideDirt", "Front left side"), ("frntrsideDirt", "Front right side"), ("rearlsideDirt", "Rear left side"), ("rearrsideDirt", "Rear right side"), ("doorlsideDirt", "Left door"), ("doorlsideDirt2", "Left door, lower"), ("doorrsideDirt", "Right door"), ("doorrsideDirt2", "Right door, lower"), ("frontWindowDirtRim", "Windscreen rim"), ("frontWindowDirtWipers", "Windscreen wiper area"), ("frontWindowDirtSmudge", "Windscreen smudge"), ("frontLeftWindowDirt", "Front left window"), ("frontRightWindowDirt", "Front right window"), ("rearLeftWindowDirt", "Rear left window"), ("rearRightWindowDirt", "Rear right window"), ("rearWindowDirt", "Rear window") })
            {
                Add(dirt.Item1, Dirt, dirt.Item2, SaveKind.Float, true, 0, 1).GameGoesBelowMin = true;
            }

            // Town
            Add("hubSpawn.txt?tag=motelRoomAssigned", Town, "Motel room", SaveKind.Int, false);
            for (int i = 1; i <= 6; i++)
            {
                Add("hubSpawn.txt?tag=primaryBuildingsSaveList" + i, Town, "Buildings of town " + i, SaveKind.IntList, false);
                Add("hubSpawn.txt?tag=hollowBuildingIndexSaveList" + i, Town, "Closed buildings of town " + i, SaveKind.IntList, false);
            }

            // Settings
            Add("lookInvert", Settings, "Invert look", SaveKind.Bool, true);
            Add("mouseSensitivity", Settings, "Mouse sensitivity", SaveKind.Float, true, 0, 1);
            Add("padInput2", Settings, "Controller", SaveKind.Int, true, 0, 3).Choices = new[] { "Keyboard and mouse", "Gamepad", "Wheel, off", "Wheel, on" };
            Add("aiCount", Settings, "Traffic density", SaveKind.Int, true, 0, 4);
            Add("resolutionX", Settings, "Resolution width", SaveKind.Int, true, 640, 7680);
            Add("resolutionY", Settings, "Resolution height", SaveKind.Int, true, 480, 4320);
            Add("vSyncState", Settings, "Vertical sync", SaveKind.Int, true, 0, 1).Choices = new[] { "Off", "On" };
            Add("qualityState", Settings, "Quality", SaveKind.Int, true, 0, 4);
            Add("preventFlickeringLights", Settings, "No flickering street lights", SaveKind.Bool, true);
            Add("ssaoSetting", Settings, "Ambient occlusion", SaveKind.Bool, true);
            Add("aaSetting", Settings, "Antialiasing", SaveKind.Bool, true);
            Add("mirrorEnabled", Settings, "Mirrors", SaveKind.Bool, true);
            Add("fov", Settings, "Field of view", SaveKind.Float, false);
            Add("masterVolume", Settings, "Master volume", SaveKind.Float, true, 0, 1);
            Add("effectsVolume", Settings, "Effects volume", SaveKind.Float, true, 0, 1);
            Add("musicVolume", Settings, "Music volume", SaveKind.Float, true, 0, 1);
            Add(KeyBindingsKey, Settings, "Key bindings", SaveKind.StringList, false);
            Add("mouseSmooth", Settings, "Mouse smoothing", SaveKind.Bool, false, note: DeadNote);
            Add("padInput", Settings, "Controller (old)", SaveKind.Int, false, note: DeadNote);
            Add("fullScreenState", Settings, "Full screen", SaveKind.Bool, false, note: DeadNote);
            Add("newMonitorIndex", Settings, "Monitor", SaveKind.Int, false, note: DeadNote);

            // Mod values
            var cents = Add(CentsKey, ModMoneyCents, "Money in cents", SaveKind.Int, true, 0, int.MaxValue,
                "The whole amount in cents; it counts only while its whole part equals Money.");
            cents.IsMod = true;
            cents.GameGoesBelowMin = true;
            var view = Add("norasCameraView", ModCameraViews, "Camera view after loading", SaveKind.Int, true, 0, 2);
            view.IsMod = true;
            view.Choices = new[] { "Driver's seat", "Behind the car", "Bumper" };
            // One string of "name=1;name=0" entries; the editor shows one switch per entry (SaveCockpit).
            Add(SaveCockpit.Key, ModCockpit, "Cockpit settings", SaveKind.String, false).IsMod = true;
            // Read only: Hard mode resets a save that lacks it, so editing it would undo that check.
            var hard = Add(BigHardModeRules.SaveMarkKey, ModHardMode, "Level of the run", SaveKind.Int, false, 1, 2,
                "Written by Hard mode's reset and a new game in Hard mode; read only.");
            hard.IsMod = true;
            hard.Choices = new[] { "Hard", "Hard+" };
            string[] levels = { "Normal", "Hard", "Hard+" };
            for (int i = 0; i < levels.Length; i++)
            {
                // Read only: the points of Restart story follow from them.
                Add(AutoStoryVignettesRules.Keys[i], ModStoryVignettes, "Story finished on " + levels[i], SaveKind.Int, false, note: "How often the story was finished; read only.").IsMod = true;
                int restart = AutoStoryRestartRules.KeyIndex(i);
                if (restart < 0) { continue; }
                Add(AutoStoryRestartRules.UsedKeys[restart], ModStoryRestart, "Points spent up to restart on " + levels[i], SaveKind.Int, false, note: "The restart whose points are spent; read only.").IsMod = true;
                Add(AutoStoryRestartRules.UpgradeKeys[restart], ModStoryRestart, "Permanent upgrades on " + levels[i], SaveKind.Int, false, note: "Ones: tyres in Berlin (1 medium, 2 hard). Tens: digital dash. Hundreds: tool rack level. Thousands: roof rack. Ten thousands: start money (1 to 4 for x2 to x5). Read only.").IsMod = true;
            }
            return f;
        }

        static string PaintName(string part)
        {
            switch (part)
            {
                case "IntFloor": return "interior";
                case "LDoor": return "left door";
                case "RDoor": return "right door";
                case "LHLight": return "left headlight";
                case "RHLight": return "right headlight";
                default: return part.ToLowerInvariant();
            }
        }
    }
}
