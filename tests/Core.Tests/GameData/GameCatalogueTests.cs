using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace NorasJalopyMods.Core.Tests
{
    // The reader of the game's Unity 4.5 data files, the script layouts from the game DLL, and the
    // names the save editor shows for saved IDs.
    public class GameCatalogueTests
    {
        // A format 9 file: header, metadata without type trees, the objects (path ID, class, data),
        // and the external references.
        static byte[] UnityFileBytes(IList<(long Id, int Class, byte[] Data)> objects, IList<string> externals, uint version = 9)
        {
            var meta = new MemoryStream();
            var w = new BinaryWriter(meta);
            w.Write(Encoding.UTF8.GetBytes("4.5.3f3\0"));
            w.Write(5);       // platform
            w.Write(0);       // types
            w.Write(0);       // no 64-bit IDs
            w.Write(objects.Count);
            uint at = 0;
            foreach (var o in objects)
            {
                w.Write((int)o.Id);
                w.Write(at);
                w.Write((uint)o.Data.Length);
                w.Write(o.Class);
                w.Write((ushort)o.Class);
                w.Write((ushort)0);
                at += (uint)((o.Data.Length + 7) & ~7);
            }
            w.Write(externals.Count);
            foreach (string e in externals)
            {
                w.Write((byte)0);
                w.Write(new byte[20]);
                w.Write(Encoding.UTF8.GetBytes(e + "\0"));
            }
            byte[] metadata = meta.ToArray();
            uint dataOffset = (uint)((20 + metadata.Length + 15) & ~15);
            var file = new byte[dataOffset + at];
            void Big(int pos, uint v) { file[pos] = (byte)(v >> 24); file[pos + 1] = (byte)(v >> 16); file[pos + 2] = (byte)(v >> 8); file[pos + 3] = (byte)v; }
            Big(0, (uint)metadata.Length);
            Big(4, (uint)file.Length);
            Big(8, version);
            Big(12, dataOffset);
            Buffer.BlockCopy(metadata, 0, file, 20, metadata.Length);
            at = 0;
            foreach (var o in objects)
            {
                Buffer.BlockCopy(o.Data, 0, file, (int)(dataOffset + at), o.Data.Length);
                at += (uint)((o.Data.Length + 7) & ~7);
            }
            return file;
        }

        sealed class Writer
        {
            readonly MemoryStream s = new MemoryStream();
            public Writer Int(int v) { s.Write(BitConverter.GetBytes(v), 0, 4); return this; }
            public Writer Float(float v) { s.Write(BitConverter.GetBytes(v), 0, 4); return this; }
            public Writer Bool(bool v) { s.WriteByte(v ? (byte)1 : (byte)0); return Align(); }
            public Writer Ptr(int file, int id) => Int(file).Int(id);
            public Writer Str(string v)
            {
                byte[] b = Encoding.UTF8.GetBytes(v);
                Int(b.Length);
                s.Write(b, 0, b.Length);
                return Align();
            }
            Writer Align() { while (s.Length % 4 != 0) { s.WriteByte(0); } return this; }
            public Writer MonoBehaviourHeader() => Ptr(0, 1).Bool(true).Ptr(0, 2).Str("");
            public byte[] Bytes => s.ToArray();
        }

        [Fact]
        public void A_unity_file_gives_its_objects_classes_and_externals()
        {
            byte[] bytes = UnityFileBytes(new[] { (7L, UnityFile.ClassTextAsset, new byte[] { 1, 2, 3 }), (9L, UnityFile.ClassGameObject, new byte[] { 4, 5 }) }, new[] { "sharedassets1.assets" });

            using (UnityFile file = UnityFile.Open(new MemoryStream(bytes)))
            {
                Assert.Equal("4.5.3f3", file.UnityVersion);
                Assert.Equal(new[] { 7L, 9L }, file.Objects.OrderBy(i => i));
                Assert.Equal(UnityFile.ClassGameObject, file.ClassOf(9));
                Assert.Equal(new byte[] { 4, 5 }, file.Read(9));
                Assert.Equal(new[] { "sharedassets1.assets" }, file.Externals);
                Assert.Equal(64, file.MetadataHash.Length);
                Assert.Throws<InvalidDataException>(() => file.Read(8));
            }
        }

        [Fact]
        public void Other_formats_and_cut_files_are_refused()
        {
            var objects = new[] { (1L, UnityFile.ClassTextAsset, new byte[] { 1 }) };
            Assert.Throws<InvalidDataException>(() => UnityFile.Open(new MemoryStream(UnityFileBytes(objects, new string[0], version: 17))));
            byte[] bytes = UnityFileBytes(objects, new string[0]);
            Assert.Throws<InvalidDataException>(() => UnityFile.Open(new MemoryStream(bytes.Take(bytes.Length - 1).ToArray())));
            Assert.Throws<InvalidDataException>(() => UnityFile.Open(new MemoryStream(new byte[5])));
        }

        // The layout comes from the original game DLL: ExtraComponent begins with carLogic and
        // componentID and has a list of sprites at the end.
        [Fact]
        public void A_script_is_read_by_the_layout_of_the_game_dll()
        {
            TestData.RequireOriginal();
            ScriptLayout layout = ScriptLayout.Load(TestData.OriginalDll, "ExtraComponent");
            Writer extra = new Writer().MonoBehaviourHeader();
            foreach (ScriptLayout.Field f in layout.Fields("ExtraComponent"))
            {
                switch (f.Name)
                {
                    case "componentID": extra.Int(5); continue;
                    case "isCustomDecal": extra.Bool(true); continue;
                }
                if (f.IsList) { extra.Int(1); }
                switch (f.Kind)
                {
                    case ScriptLayout.Kind.Ptr: extra.Ptr(1, 42); break;
                    case ScriptLayout.Kind.Int: extra.Int(0); break;
                    case ScriptLayout.Kind.Float: extra.Float(0); break;
                    case ScriptLayout.Kind.Bool: extra.Bool(false); break;
                    case ScriptLayout.Kind.Vector4: extra.Float(1).Float(1).Float(1).Float(1); break;
                    default: throw new InvalidOperationException("ExtraComponent has a field of kind " + f.Kind);
                }
            }

            IDictionary<string, object> values = layout.Read(extra.Bytes, "ExtraComponent");

            Assert.Equal(5, values["componentID"]);
            Assert.Equal(true, values["isCustomDecal"]);
            Assert.Equal(42L, Assert.IsType<UnityPtr>(Assert.Single((IList<object>)values["sprites"])).PathId);
            Assert.Throws<InvalidDataException>(() => layout.Read(extra.Bytes.Concat(new byte[4]).ToArray(), "ExtraComponent"));
            Assert.Throws<InvalidDataException>(() => layout.Read(extra.Bytes.Take(extra.Bytes.Length - 4).ToArray(), "ExtraComponent"));
        }

        static GameCatalogue Sample()
        {
            GameCatalogue.Item I(string name, bool trade = false) => new GameCatalogue.Item(name, trade);
            var parts = GameCatalogue.PartCatalogues.ToDictionary(p => p.Key, p => (IList<GameCatalogue.Item>)new[] { null, I("Part A"), I("Part B") });
            var tyres = new[] { I(null), I("Road 1"), I("Off 1"), I("Wet 1"), I("Road 2"), I("Off 2"), I("Wet 2") };
            var objects = new[] { I("Bull Bar"), I("Wine", true), I(null), I("Road Tyres") };
            return new GameCatalogue(parts, tyres, new[] { "Soft", "Medium", "Hard" }, objects, new[] { "None", "Go Fast!" }, new[] { "AA 30 - 17", "AT 27 - 05" }, new[] { "14-Sep-1963" });
        }

        static SaveGame Save(TempDir dir, params (string Key, Es2Record Record)[] entries)
        {
            string saves = dir.Sub("saves");
            Directory.CreateDirectory(saves);
            SaveGame save = SaveGame.Load(saves);
            foreach (var e in entries) { save.Set(e.Key, e.Record); }
            return save;
        }

        [Fact]
        public void Single_ids_are_named_with_their_number()
        {
            using var dir = new TempDir();
            SaveGame save = Save(dir, ("flCompoundID", Es2Record.Create("", 2)));
            GameCatalogue cat = Sample();

            Assert.Equal("Part B (2)", cat.Describe(save, "carEngineID", Es2Record.Create("", 2)));
            Assert.Equal("None (0)", cat.Describe(save, "batteryID", Es2Record.Create("", 0)));
            Assert.Equal("9 (unknown)", cat.Describe(save, "batteryID", Es2Record.Create("", 9)));
            Assert.Equal("Road 2 (1)", cat.Describe(save, "flWheelID", Es2Record.Create("", 1)));
            Assert.Equal("Road 1 (1)", cat.Describe(save, "frWheelID", Es2Record.Create("", 1)));
            Assert.Equal("No tyre, on bricks (0)", cat.Describe(save, "rlWheelID", Es2Record.Create("", 0)));
            Assert.StartsWith("Road 1 (222), outside", cat.Describe(save, "rrWheelID", Es2Record.Create("", 222)));
            Assert.Equal("Medium", cat.Describe(save, "flCompoundID", Es2Record.Create("", 2)));
            Assert.Equal("Soft", cat.Describe(save, "frCompoundID", Es2Record.Create("", 0)));
            Assert.Equal("4 (unknown)", cat.Describe(save, "rlCompoundID", Es2Record.Create("", 4)));
            Assert.Equal("Go Fast! (1)", cat.Describe(save, "customDecal", Es2Record.Create("", 1)));
            Assert.Equal("AT 27 - 05 (1)", cat.Describe(save, "plateStringID", Es2Record.Create("", 1)));
            Assert.Equal("14-Sep-1963 (0)", cat.Describe(save, "plateStringIDDate", Es2Record.Create("", 0)));
            Assert.Null(cat.Describe(save, "moneyAmount", Es2Record.Create("", 2)));
            Assert.Null(cat.Describe(save, "carEngineID", Es2Record.Create("", 2f)));
        }

        [Fact]
        public void Item_lists_name_one_item_per_line_with_the_country_of_trade_goods()
        {
            using var dir = new TempDir();
            const string items = "inventorySave.txt?tag=bootInventorySaveList";
            const string countries = "inventorySave.txt?tag=bootInventoryTradeGoodsSmallIDSaveList";
            SaveGame save = Save(dir, (items, Es2Record.Create("bootInventorySaveList", new[] { 1, 0, 2 })), (countries, Es2Record.Create("bootInventoryTradeGoodsSmallIDSaveList", new[] { 2, 0, 0 })));
            GameCatalogue cat = Sample();

            Assert.Equal("Wine from Hungary (1)\nBull Bar (0)\n2 (unknown)", cat.Describe(save, items, save.Get(items)));
            Assert.Equal("Hungary (2)\nno trade good (0)\nno trade good (0)", cat.Describe(save, countries, save.Get(countries)));
            Assert.Equal("Road Tyres (3)\nRoad Tyres (3)", cat.Describe(save, "inventorySave.txt?tag=home1InventorySaveListsTyres", Es2Record.Create("home1InventorySaveListsTyres", new[] { 3, 3 })));
            Assert.Null(cat.Describe(save, "inventorySave.txt?tag=bootInventorySaveLocsSingle", Es2Record.Create("bootInventorySaveLocsSingle", new[] { 0, 1, 2 })));
        }

        // The local game folder (GameFolder), when present: the data files are the known ones of
        // game 1.0, and the tables have the sizes of game 1.0 with a name for every filled entry.
        [Fact]
        public void The_catalogue_of_the_local_game_folder_names_every_part()
        {
            string data = Path.Combine(TestData.GameFolder, "Jalopy_Data");
            Assert.SkipUnless(File.Exists(Path.Combine(data, "level2")), "no local game folder (GameFolder: " + TestData.GameFolder + ")");
            TestData.RequireOriginal();
            foreach (var known in GameCatalogue.KnownFiles)
            {
                using (UnityFile f = UnityFile.Open(Path.Combine(data, known.Key)))
                {
                    Assert.True(known.Value == f.MetadataHash, known.Key + " has the metadata hash " + f.MetadataHash);
                }
            }

            GameCatalogue cat = GameCatalogue.Load(data, TestData.OriginalDll);

            Assert.Equal(29, cat.Parts["carEngineID"].Count);
            Assert.Equal(5, cat.Parts["batteryID"].Count);
            Assert.Equal(new[] { "Battery", "Krone Kong Battery", "HSK Battery", "Carbolyte Battery" }, cat.Parts["batteryID"].Skip(1).Select(b => b.Name));
            Assert.All(cat.Parts["batteryID"].Skip(1), b => Assert.Equal(0, b.Tier));
            Assert.Equal(new[] { 1, 2, 3, 4 }, cat.Parts["waterTankID"].Skip(1).Select(t => t.Tier));
            Assert.Equal(new[] { 8, 12, 24, 48 }, cat.Parts["waterTankID"].Skip(1).Select(t => t.WaterCharges));
            Assert.Equal("Carbolyte Battery", cat.Objects[34].Name);
            Assert.All(cat.Parts.Values, list => Assert.All(list.Skip(1), item => Assert.False(string.IsNullOrEmpty(item.Name))));
            Assert.Equal(10, cat.Tyres.Count);
            Assert.Equal(3, cat.Compounds.Count);
            Assert.All(cat.Compounds, c => Assert.False(string.IsNullOrEmpty(c)));
            Assert.All(cat.Tyres.Skip(1), t => Assert.False(string.IsNullOrEmpty(t.Name)));
            Assert.Equal(224, cat.Objects.Count);
            Assert.Equal(6, cat.Objects.Count(o => o.TradeGood));
            Assert.Equal(8, cat.Decals.Count);
            Assert.All(cat.Decals, d => Assert.False(string.IsNullOrEmpty(d)));
            Assert.Equal(81, cat.Plates.Count);
            Assert.All(cat.Plates, p => Assert.False(string.IsNullOrEmpty(p)));
            Assert.Equal(15, cat.PlateDates.Count);
        }
    }
}
