using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace NorasJalopyMods.Core
{
    // The names behind the IDs of a save, read at run time from the game's own data files, so no
    // list of game names is shipped. The tables are serialized fields of three scripts in the scene
    // level2: CarPerformance (one catalogue of part prefabs per slot and the tyre catalogue),
    // mainMenu (objectIDCatalogue, the items of the inventories; decalMatCatalogue, the stickers),
    // and ExtraUpgrades (licencePlateStrings, language keys of the plates; plateDateStrings). A
    // prefab's name is the English text of its EngineComponent.componentHeader, else of its
    // ObjectPickup.componentHeader (language file EN_Inspector_UI in resources.assets). The tyre
    // compounds are named by the texts the game's item inspector shows for them (ui_pickup_37 to 39).
    //
    // Only the data files of game 1.0 are read: each file's header and object table must have the
    // known SHA-256, which also fixes where every object is. The script layouts come from the game
    // DLL (ScriptLayout), whose data must then match byte for byte.
    public sealed class GameCatalogue
    {
        public const string Language = "EN_Inspector_UI";

        // SHA-256 of header and metadata (UnityFile.MetadataHash) of the 1.0 data files the catalogue reads.
        public static readonly IDictionary<string, string> KnownFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["level2"] = "fb03c4104c41b19b1b1901589be6d74a96a036f789780c7176b27497d34fa2e3",
            ["resources.assets"] = "7d77dcb1311476b70ca8ef8cc2448246f94da3236bf3231b46f77b015bfde23d",
            ["sharedassets0.assets"] = "490b791e7496f97753f5e842aca45cfb507a70a5ae828367d70c43bc151d7d59",
            ["sharedassets1.assets"] = "bdac946ff5417401806187e7802723497d34011728b69ffe2546a0a9a6cf5b8c",
            ["sharedassets3.assets"] = "9959063b5776b583fbdcd11a916b395b32950331baeaea971e60d5872c85f947",
        };

        // The part slots: save key of the ID and the CarPerformance field of its catalogue.
        public static readonly IList<KeyValuePair<string, string>> PartCatalogues = new ReadOnlyCollection<KeyValuePair<string, string>>(new[]
        {
            Pair("carEngineID", "engineCatalogue"),
            Pair("ignitionCoilID", "ignitionCoilCatalogue"),
            Pair("fuelTankID", "fuelTankCatalogue"),
            Pair("carburettorID", "carburettorCatalogue"),
            Pair("airFilterID", "airFilterCatalogue"),
            Pair("waterTankID", "waterTankCatalogue"),
            Pair("batteryID", "batteryCatalogue"),
        });

        public static readonly IList<string> Countries = new ReadOnlyCollection<string>(new[] { "Germany", "Czechoslovakia", "Hungary", "Yugoslavia", "Bulgaria", "Turkey" });

        static KeyValuePair<string, string> Pair(string a, string b) => new KeyValuePair<string, string>(a, b);

        public sealed class Item
        {
            public Item(string name, bool tradeGood)
            {
                Name = name;
                TradeGood = tradeGood;
            }

            public string Name { get; }       // null: the prefab has no name text (crates, the basket, bricks)
            public bool TradeGood { get; }

            // From the prefab's EngineComponent (parts, tyres, extras, most tools); IsPart is false
            // without one, and the other values are then 0.
            public bool IsPart { get; internal set; }
            public float Durability { get; internal set; }     // a new part's condition, the most it holds
            public float FuelCapacity { get; internal set; }   // totalFuelAmount of a fuel tank
            public int WaterCharges { get; internal set; }     // totalWaterCharges of a water tank
            public float Charge { get; internal set; }         // charge of a new battery
            public bool IsBattery { get; internal set; }
            public float Weight { get; internal set; }
            // The part's tier in its catalogue: the 28-entry catalogues are four lines of seven
            // brands and colours (IDs 1-7 tier 1 ... 22-28 tier 4); the four water tanks rise with
            // the ID (charges, weight, price), so the ID is their tier. 0 for the batteries, which
            // differ only in their maker, and outside the part catalogues.
            public int Tier { get; internal set; }
            // The inventory slot class the item fills, by its ObjectPickup dimensions as
            // InventoryLogic places it: "" for the single slots (1x1x1 and 1x2x1), "2x2x1", "2x2x3",
            // ...; null when it fits none (tyres go to the wheel holders).
            public string SlotClass { get; internal set; }
            // ExtraComponent.componentID of a car extra (0 roof rack .. 4 light rack, 5-7 tool rack
            // level 1-3); -1 for anything else, stickers included.
            public int ExtraId { get; internal set; } = -1;

            internal Item Copy(string name) => new Item(name, TradeGood)
            {
                IsPart = IsPart, Durability = Durability, FuelCapacity = FuelCapacity, WaterCharges = WaterCharges, Charge = Charge,
                IsBattery = IsBattery, Weight = Weight, Tier = Tier, SlotClass = SlotClass, ExtraId = ExtraId,
            };
        }

        internal GameCatalogue(IDictionary<string, IList<Item>> parts, IList<Item> tyres, IList<string> compounds, IList<Item> objects, IList<string> decals, IList<string> plates, IList<string> plateDates)
        {
            Compounds = compounds;
            Parts = parts;
            Tyres = tyres;
            Objects = objects;
            Decals = decals;
            Plates = plates;
            PlateDates = plateDates;
        }

        // Per part ID key: the names by saved ID (index 0 is the empty slot).
        public IDictionary<string, IList<Item>> Parts { get; }
        public IList<Item> Tyres { get; }
        public IList<string> Compounds { get; }   // compound 1 to 3 at index 0 to 2

        // The compounds by their hardness alone; the game's item texts add "Compound" to each.
        static readonly IList<string> CompoundNames = new ReadOnlyCollection<string>(new[] { "Soft", "Medium", "Hard" });
        public IList<Item> Objects { get; }
        public IList<string> Decals { get; }
        public IList<string> Plates { get; }
        public IList<string> PlateDates { get; }

        // Throws InvalidDataException when the files are not the ones of game 1.0 or do not match
        // the layouts, IOException when they cannot be read.
        public static GameCatalogue Load(string gameDir)
        {
            string data = Path.Combine(gameDir, "Jalopy_Data");
            return Load(data, Path.Combine(data, "Managed", PatchInfo.GameDllName));
        }

        // The data folder and the game DLL whose script layouts apply (the installed one, or a copy).
        public static GameCatalogue Load(string data, string dll)
        {
            if (!File.Exists(dll)) { throw new FileNotFoundException("the game DLL is missing", dll); }
            ScriptLayout layout = ScriptLayout.Load(dll, "CarPerformance", "mainMenu", "ExtraUpgrades", "EngineComponent", "ObjectPickup", "ExtraComponent");
            using (var files = new FileSet(data))
            {
                return Build(files, layout);
            }
        }

        static GameCatalogue Build(FileSet files, ScriptLayout layout)
        {
            UnityFile scene = files.Get("level2");
            Dictionary<string, KeyValuePair<UnityFile, long>> behaviours = files.FindScripts(scene, "CarPerformance", "mainMenu", "ExtraUpgrades");
            IDictionary<string, object> car = Read(behaviours, layout, "CarPerformance");
            IDictionary<string, object> menu = Read(behaviours, layout, "mainMenu");
            IDictionary<string, object> extras = Read(behaviours, layout, "ExtraUpgrades");
            IDictionary<string, string> texts = files.Language();

            var cache = new Dictionary<string, Prefab>();
            Func<UnityPtr, Prefab> prefab = p => files.Prefab(scene, p, layout, texts, cache);
            // The four batteries are one part in four looks: the game names each "Battery", and
            // the maker is printed only on the label of batteries 2 to 4 (texture Signage). Their
            // names here carry it, in the part list and in the inventories alike.
            IList<UnityPtr> batteries = Ptrs(car, "batteryCatalogue");
            for (int id = 1; id < batteries.Count && id < BatteryMakers.Length; id++)
            {
                Prefab battery = prefab(batteries[id]);
                if (BatteryMakers[id] != null && battery.Item?.Name == "Battery") { battery.Item = battery.Item.Copy(BatteryMakers[id] + " Battery"); }
            }
            var parts = new Dictionary<string, IList<Item>>(StringComparer.Ordinal);
            foreach (var slot in PartCatalogues)
            {
                IList<UnityPtr> ptrs = Ptrs(car, slot.Value);
                // A copy per catalogue entry: the same prefab may stand in several lists, and the
                // tier belongs to the entry.
                parts[slot.Key] = ptrs.Select((p, id) => WithTier(prefab(p).Item, id, ptrs.Count, slot.Key)).ToList().AsReadOnly();
            }
            List<Prefab> objects = Ptrs(menu, "objectIDCatalogue").Select(prefab).ToList();
            return new GameCatalogue(
                parts,
                Ptrs(car, "tyreCatalogue").Select(p => prefab(p).Item).ToList().AsReadOnly(),
                CompoundNames,
                objects.Select(o => o.Item).ToList().AsReadOnly(),
                DecalNames(objects, Ptrs(menu, "decalMatCatalogue").Count),
                Strings(extras, "licencePlateStrings").Select(k => texts.TryGetValue(k, out string t) ? t : null).ToList().AsReadOnly(),
                Strings(extras, "plateDateStrings").ToList().AsReadOnly());
        }

        static readonly string[] BatteryMakers = { null, null, "Krone Kong", "HSK", "Carbolyte" };

        static Item WithTier(Item item, int id, int count, string slot)
        {
            if (item == null || id == 0) { return null; }
            Item copy = item.Copy(item.Name);
            copy.Tier = count == 29 ? (id - 1) / 7 + 1 : slot == "waterTankID" ? id : 0;
            return copy;
        }

        static IDictionary<string, object> Read(Dictionary<string, KeyValuePair<UnityFile, long>> found, ScriptLayout layout, string type)
        {
            if (!found.TryGetValue(type, out var at)) { throw new InvalidDataException("the scene has no " + type); }
            return layout.Read(at.Key.Read(at.Value), type);
        }

        static IList<UnityPtr> Ptrs(IDictionary<string, object> values, string field)
        {
            if (!values.TryGetValue(field, out object v) || !(v is IList<object> list)) { throw new InvalidDataException("the field " + field + " is missing"); }
            return list.Cast<UnityPtr>().ToList();
        }

        static IList<string> Strings(IDictionary<string, object> values, string field)
        {
            if (!values.TryGetValue(field, out object v) || !(v is IList<object> list)) { throw new InvalidDataException("the field " + field + " is missing"); }
            return list.Cast<string>().ToList();
        }

        // A sticker's name: the sticker items (ExtraComponent.isCustomDecal) set the saved sticker
        // number to their componentID; the items of one number differ only by colour ("Decal : Red
        // Go Fast!", "Decal : Blue Go Fast!"), and the colour is saved apart, so the name is the part
        // their texts share. Number 0 is no sticker.
        static IList<string> DecalNames(IList<Prefab> objects, int count)
        {
            var names = new List<string>();
            for (int i = 0; i < count; i++)
            {
                if (i == 0) { names.Add("None"); continue; }
                var texts = objects.Where(o => o.DecalId == i && o.Item.Name != null).Select(o => StripPrefix(o.Item.Name)).Distinct().ToList();
                names.Add(texts.Count == 0 ? null : texts.Count == 1 ? texts[0] : CommonEnd(texts));
            }
            return names.AsReadOnly();
        }

        static string StripPrefix(string name)
        {
            int colon = name.IndexOf(':');
            return colon >= 0 ? name.Substring(colon + 1).Trim() : name;
        }

        static string CommonEnd(IList<string> texts)
        {
            var words = texts.Select(t => t.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)).ToList();
            var end = new List<string>();
            for (int k = 1; words.All(w => w.Length >= k) && words.Select(w => w[w.Length - k]).Distinct().Count() == 1; k++)
            {
                end.Insert(0, words[0][words[0].Length - k]);
            }
            return end.Count == 0 ? texts[0] : string.Join(" ", end);
        }

        // ---- Names for the save editor ----

        // The text for a saved value whose number is an ID, or null when the key holds none or the
        // value is not of the expected type. Lists give one line per element.
        public string Describe(SaveGame save, string key, Es2Record record)
        {
            if (record == null) { return null; }
            try
            {
                if (Parts.TryGetValue(key, out IList<Item> part) && record.IsSingle && record.Type == Es2ValueType.Int32)
                {
                    int id = record.AsInt();
                    return id == 0 ? "None (0)" : PartName(part, id);
                }
                if (key.EndsWith("WheelID", StringComparison.Ordinal) && key.Length == 9 && record.IsSingle && record.Type == Es2ValueType.Int32)
                {
                    return TyreName(save, key.Substring(0, 2), record.AsInt());
                }
                if (key.EndsWith("CompoundID", StringComparison.Ordinal) && key.Length == 12 && record.IsSingle && record.Type == Es2ValueType.Int32)
                {
                    // The game loads compound 0 (written by a new game without the tutorial) like 1.
                    int c = record.AsInt();
                    int index = c == 0 ? 0 : c - 1;
                    return index >= 0 && index < Compounds.Count && Compounds[index] != null ? Compounds[index] : Named(null, c);
                }
                if (key == "customDecal" && record.IsSingle && record.Type == Es2ValueType.Int32)
                {
                    int id = record.AsInt();
                    return Named(id >= 0 && id < Decals.Count ? Decals[id] : null, id);
                }
                if (key == "plateStringID" && record.IsSingle && record.Type == Es2ValueType.Int32) { return Named(At(Plates, record.AsInt()), record.AsInt()); }
                if (key == "plateStringIDDate" && record.IsSingle && record.Type == Es2ValueType.Int32) { return Named(At(PlateDates, record.AsInt()), record.AsInt()); }
                if (!record.IsList || record.Type != Es2ValueType.Int32) { return null; }
                string tag = TagOf(key);
                if (tag == null) { return null; }
                if (IsItemList(tag))
                {
                    IList<int> ids = record.AsIntList();
                    IList<int> countries = CountriesFor(save, tag, ids.Count);
                    return string.Join("\n", ids.Select((id, i) =>
                    {
                        Item item = At(Objects, id);
                        string name = item?.Name;
                        if (name != null && item.TradeGood && countries != null && countries[i] >= 0 && countries[i] < Countries.Count) { name += " from " + Countries[countries[i]]; }
                        return Named(name, id);
                    }));
                }
                if (tag.EndsWith("InventoryTradeGoodsSmallIDSaveList", StringComparison.Ordinal))
                {
                    // Per item of the matching item list: the country of a trade good; other items have 0.
                    string items = key.Substring(0, key.Length - "TradeGoodsSmallIDSaveList".Length) + "SaveList";
                    Es2Record itemRecord = save?.Get(items);
                    IList<int> ids = itemRecord != null && itemRecord.IsList && itemRecord.Type == Es2ValueType.Int32 ? itemRecord.AsIntList() : null;
                    IList<int> codes = record.AsIntList();
                    return string.Join("\n", codes.Select((c, i) =>
                    {
                        bool trade = ids != null && i < ids.Count && At(Objects, ids[i])?.TradeGood == true;
                        string name = trade && c >= 0 && c < Countries.Count ? Countries[c] : ids == null ? null : "no trade good";
                        return Named(name, c);
                    }));
                }
                return null;
            }
            catch (InvalidDataException) { return null; }
        }

        // The game's rule (CarPerformance.LoadTyreComponents): the catalogue index is the saved ID
        // plus 3 for compound 2 and 6 for compound 3; an index past the catalogue loads entry 1.
        // ID 0 is no tyre (the car stands on bricks).
        string TyreName(SaveGame save, string wheel, int id)
        {
            if (id == 0) { return "No tyre, on bricks (0)"; }
            Es2Record compound = save?.Get(wheel + "CompoundID");
            int c = compound != null && compound.IsSingle && compound.Type == Es2ValueType.Int32 ? compound.AsInt() : 0;
            int index = id + (c == 2 ? 3 : c == 3 ? 6 : 0);
            if (index < 0) { return Named(null, id); }
            if (index >= Tyres.Count) { return Named(NameAt(Tyres, 1), id) + ", outside the catalogue: the game loads this tyre"; }
            return Named(Tyres[index].Name, id);
        }

        static bool IsItemList(string tag) =>
            tag == "basketInventorySaveList"
            || tag.EndsWith("InventorySaveList", StringComparison.Ordinal)
            || tag.IndexOf("InventorySaveLists", StringComparison.Ordinal) >= 0;

        // The trade goods' countries for the single-size item list of a container.
        static IList<int> CountriesFor(SaveGame save, string tag, int count)
        {
            if (save == null || !tag.EndsWith("InventorySaveList", StringComparison.Ordinal)) { return null; }
            string key = "inventorySave.txt?tag=" + tag.Substring(0, tag.Length - "SaveList".Length) + "TradeGoodsSmallIDSaveList";
            Es2Record r = save.Get(key);
            if (r == null || !r.IsList || r.Type != Es2ValueType.Int32) { return null; }
            IList<int> codes = r.AsIntList();
            return codes.Count == count ? codes : null;
        }

        static string TagOf(string key)
        {
            const string prefix = "inventorySave.txt?tag=";
            return key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? key.Substring(prefix.Length) : null;
        }

        static T At<T>(IList<T> list, int index) where T : class => index >= 0 && index < list.Count ? list[index] : null;

        static string NameAt(IList<Item> list, int index) => index >= 0 && index < list.Count ? list[index]?.Name : null;

        // "Name (ID)"; the editor's part lists group the parts under their tier.
        public static string PartName(IList<Item> catalogue, int id)
        {
            Item item = id > 0 && id < catalogue.Count ? catalogue[id] : null;
            return Named(item?.Name, id);
        }

        static string Named(string name, int id) => name == null ? id + " (unknown)" : name + " (" + id + ")";

        // ---- Reading ----

        sealed class Prefab
        {
            public Item Item;
            public int DecalId = -1;
        }

        static readonly string[] SlotClasses = { "2x2x1", "3x2x1", "2x1x2", "2x2x2", "2x2x3", "2x1x3", "3x2x3", "4x2x2", "4x2x3", "4x1x1", "4x2x1" };

        static string SlotClassOf(int x, int y, int z)
        {
            if (x == 1 && z == 1 && (y == 1 || y == 2)) { return ""; }
            string name = x + "x" + y + "x" + z;
            return Array.IndexOf(SlotClasses, name) >= 0 ? name : null;
        }

        // The data files, each opened once and checked against its known hash.
        sealed class FileSet : IDisposable
        {
            readonly string dir;
            readonly Dictionary<string, UnityFile> open = new Dictionary<string, UnityFile>(StringComparer.OrdinalIgnoreCase);
            readonly Dictionary<string, string> scriptNames = new Dictionary<string, string>(StringComparer.Ordinal);

            public FileSet(string dir) { this.dir = dir; }

            public UnityFile Get(string name)
            {
                if (open.TryGetValue(name, out UnityFile f)) { return f; }
                if (!KnownFiles.TryGetValue(name, out string hash)) { throw new InvalidDataException("the game data refers to " + name + ", which the reader does not know"); }
                string path = Path.Combine(dir, name);
                if (!File.Exists(path)) { throw new FileNotFoundException("a data file of the game is missing", path); }
                f = UnityFile.Open(path);
                if (!string.Equals(f.MetadataHash, hash, StringComparison.OrdinalIgnoreCase))
                {
                    f.Dispose();
                    throw new InvalidDataException("Jalopy_Data\\" + name + " is not the one of game 1.0");
                }
                open[name] = f;
                return f;
            }

            public UnityFile Target(UnityFile from, UnityPtr p)
            {
                if (p.File == 0) { return from; }
                if (p.File < 0 || p.File > from.Externals.Count) { throw new InvalidDataException("a pointer refers to file " + p.File + ", which does not exist"); }
                return Get(Path.GetFileName(from.Externals[p.File - 1]));
            }

            // The name of the script of a MonoBehaviour (the m_Name of its MonoScript).
            public string ScriptOf(UnityFile file, long pathId)
            {
                var r = new UnityReader(file.Read(pathId));
                r.Ptr();
                r.Bool();
                UnityPtr script = r.Ptr();
                if (script.IsNull) { return null; }
                UnityFile target = Target(file, script);
                string cacheKey = target.MetadataHash + ":" + script.PathId;
                if (scriptNames.TryGetValue(cacheKey, out string name)) { return name; }
                if (!target.Has(script.PathId) || target.ClassOf(script.PathId) != UnityFile.ClassMonoScript) { throw new InvalidDataException("a MonoBehaviour has no MonoScript"); }
                name = new UnityReader(target.Read(script.PathId)).String();
                scriptNames[cacheKey] = name;
                return name;
            }

            // The first MonoBehaviour of each script in the file.
            public Dictionary<string, KeyValuePair<UnityFile, long>> FindScripts(UnityFile file, params string[] types)
            {
                var found = new Dictionary<string, KeyValuePair<UnityFile, long>>(StringComparer.Ordinal);
                foreach (long id in file.Objects.OrderBy(i => i))
                {
                    if (file.ClassOf(id) != UnityFile.ClassMonoBehaviour) { continue; }
                    string name = ScriptOf(file, id);
                    if (name != null && Array.IndexOf(types, name) >= 0 && !found.ContainsKey(name))
                    {
                        found[name] = new KeyValuePair<UnityFile, long>(file, id);
                        if (found.Count == types.Length) { break; }
                    }
                }
                return found;
            }

            // The English texts by language key.
            public IDictionary<string, string> Language()
            {
                UnityFile res = Get("resources.assets");
                foreach (long id in res.Objects.OrderBy(i => i))
                {
                    if (res.ClassOf(id) != UnityFile.ClassTextAsset) { continue; }
                    var r = new UnityReader(res.Read(id));
                    if (r.String() != GameCatalogue.Language) { continue; }
                    string xml = Encoding.UTF8.GetString(r.Bytes());
                    var texts = new Dictionary<string, string>(StringComparer.Ordinal);
                    foreach (Match m in Regex.Matches(xml, "<entry name=\"([^\"]*)\">(.*?)</entry>", RegexOptions.Singleline))
                    {
                        texts[m.Groups[1].Value] = WebUtility.HtmlDecode(m.Groups[2].Value);
                    }
                    return texts;
                }
                throw new InvalidDataException("resources.assets has no " + GameCatalogue.Language);
            }

            // A prefab of a catalogue: its name text, whether it is a trade good, its sticker number.
            public Prefab Prefab(UnityFile from, UnityPtr p, ScriptLayout layout, IDictionary<string, string> texts, Dictionary<string, Prefab> cache)
            {
                if (p.IsNull) { return new Prefab { Item = null }; }
                UnityFile file = Target(from, p);
                string cacheKey = file.MetadataHash + ":" + p.PathId;
                if (cache.TryGetValue(cacheKey, out Prefab known)) { return known; }
                if (!file.Has(p.PathId) || file.ClassOf(p.PathId) != UnityFile.ClassGameObject) { throw new InvalidDataException("a catalogue entry is no game object"); }
                var r = new UnityReader(file.Read(p.PathId));
                int count = r.Int32();
                var components = new List<UnityPtr>();
                for (int i = 0; i < count; i++)
                {
                    int classId = r.Int32();
                    UnityPtr c = r.Ptr();
                    if (classId == UnityFile.ClassMonoBehaviour) { components.Add(c); }
                }
                string engineHeader = null, pickupHeader = null;
                bool trade = false;
                int decal = -1, extra = -1;
                IDictionary<string, object> engine = null;
                string slotClass = null;
                foreach (UnityPtr c in components)
                {
                    UnityFile cf = Target(file, c);
                    switch (ScriptOf(cf, c.PathId))
                    {
                        case "EngineComponent":
                            engine = layout.Read(cf.Read(c.PathId), "EngineComponent");
                            engineHeader = engine["componentHeader"] as string;
                            break;
                        case "ObjectPickup":
                        {
                            IDictionary<string, object> v = layout.Read(cf.Read(c.PathId), "ObjectPickup");
                            pickupHeader = v["componentHeader"] as string;
                            trade = v["isTradeGood"] is bool t && t;
                            slotClass = SlotClassOf((int)v["dimensionX"], (int)v["dimensionY"], (int)v["dimensionZ"]);
                            break;
                        }
                        case "ExtraComponent":
                        {
                            IDictionary<string, object> v = layout.Read(cf.Read(c.PathId), "ExtraComponent");
                            if (v["isCustomDecal"] is bool d && d) { decal = (int)v["componentID"]; }
                            else { extra = (int)v["componentID"]; }
                            break;
                        }
                    }
                }
                string name = Text(texts, engineHeader) ?? Text(texts, pickupHeader);
                var item = new Item(name, trade) { SlotClass = slotClass, ExtraId = extra };
                if (engine != null)
                {
                    item.IsPart = true;
                    item.Durability = (float)engine["durability"];
                    item.FuelCapacity = (float)engine["totalFuelAmount"];
                    item.WaterCharges = (int)engine["totalWaterCharges"];
                    item.Charge = (float)engine["charge"];
                    item.IsBattery = engine["isBattery"] is bool b && b;
                    item.Weight = (float)engine["weight"];
                }
                var prefab = new Prefab { Item = item, DecalId = decal };
                cache[cacheKey] = prefab;
                return prefab;
            }

            static string Text(IDictionary<string, string> texts, string key) =>
                !string.IsNullOrEmpty(key) && texts.TryGetValue(key, out string t) && t.Length > 0 ? t : null;

            public void Dispose()
            {
                foreach (UnityFile f in open.Values) { f.Dispose(); }
                open.Clear();
            }
        }
    }
}
