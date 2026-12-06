using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NorasJalopyMods.Core.Tests
{
    // The Easy Save 2 reader and writer on synthetic files built byte by byte as the game writes them.
    public class Es2FileTests
    {
        // Type hashes as they stand in the game's files (little endian).
        static readonly byte[] BoolHash = { 0x9C, 0x7C, 0x4D, 0xAD };
        static readonly byte[] IntHash = { 0x56, 0x08, 0xA8, 0xE2 };
        static readonly byte[] FloatHash = { 0x6B, 0xD7, 0x3E, 0x6E };

        // moneyAmount 923 as the game writes it: empty tag, Int32.
        static readonly byte[] Money = { 0x7E, 0x00, 0x0A, 0x00, 0x00, 0x00, 0xFF, 0x56, 0x08, 0xA8, 0xE2, 0x9B, 0x03, 0x00, 0x00, 0x7B };

        // A record from its parts, independent of the code under test.
        static byte[] Record(string tag, byte collection, byte[] hash, byte[] payload)
        {
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms, new UTF8Encoding(false));
            w.Write((byte)0x7E);
            w.Write(tag);
            int length = (collection != 0 ? 1 : 0) + 1 + hash.Length + payload.Length + 1;
            w.Write(length);
            if (collection != 0) { w.Write(collection); }
            w.Write((byte)0xFF);
            w.Write(hash);
            w.Write(payload);
            w.Write((byte)0x7B);
            w.Flush();
            return ms.ToArray();
        }

        static byte[] Bytes(Action<BinaryWriter> write)
        {
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms, new UTF8Encoding(false));
            write(w);
            w.Flush();
            return ms.ToArray();
        }

        static byte[] Concat(params byte[][] parts)
        {
            var all = new List<byte>();
            foreach (byte[] p in parts) { all.AddRange(p); }
            return all.ToArray();
        }

        static byte[] HashBytes(int hash) => BitConverter.GetBytes(hash);

        [Fact]
        public void The_type_hashes_match_the_game_files()
        {
            Assert.Equal(BoolHash, HashBytes(Es2Hash.Boolean));
            Assert.Equal(IntHash, HashBytes(Es2Hash.Int32));
            Assert.Equal(FloatHash, HashBytes(Es2Hash.Single));
            Assert.Equal(0, Es2Hash.Of(""));
            Assert.Equal(Es2ValueType.Unknown, Es2Hash.TypeOf(12345));
        }

        [Fact]
        public void A_single_int_record_reads_and_writes_back_unchanged()
        {
            Es2File file = Es2File.Parse(Money);

            Es2Record record = Assert.Single(file.Records);
            Assert.Equal("", record.Tag);
            Assert.True(record.IsSingle);
            Assert.Equal(Es2ValueType.Int32, record.Type);
            Assert.Equal(923, record.AsInt());
            Assert.Equal(Money, file.ToBytes());
        }

        [Fact]
        public void Every_value_type_reads_and_a_rebuilt_record_has_the_same_bytes()
        {
            byte[] boolRec = Record("alarmSilent", 0, BoolHash, new byte[] { 1 });
            byte[] floatRec = Record("odometer", 0, FloatHash, BitConverter.GetBytes(597146.0f));
            byte[] stringRec = Record("name", 0, HashBytes(Es2Hash.String), Bytes(w => w.Write("Laika ü")));
            byte[] colorRec = Record("customPaintRoof", 0, HashBytes(Es2Hash.Color), Bytes(w => { w.Write(0.59f); w.Write(0.59f); w.Write(0.52f); w.Write(1f); }));
            byte[] intList = Record("bootInventorySaveList", 0x53, IntHash, Bytes(w => { w.Write((byte)0); w.Write(3); w.Write(151); w.Write(-1); w.Write(7); }));
            byte[] floatList = Record("componentConditions", 0x53, FloatHash, Bytes(w => { w.Write((byte)0); w.Write(2); w.Write(3f); w.Write(0.25f); }));
            byte[] stringList = Record("assignedInputStrings", 0x53, HashBytes(Es2Hash.String), Bytes(w => { w.Write((byte)0); w.Write(2); w.Write("W"); w.Write(""); }));
            byte[] data = Concat(boolRec, floatRec, stringRec, colorRec, intList, floatList, stringList);

            Es2File file = Es2File.Parse(data);

            Assert.True(file.Find("alarmSilent").AsBool());
            Assert.Equal(597146.0f, file.Find("odometer").AsFloat());
            Assert.Equal("Laika ü", file.Find("name").AsString());
            Es2Color c = file.Find("customPaintRoof").AsColor();
            Assert.Equal(new[] { 0.59f, 0.59f, 0.52f, 1f }, new[] { c.R, c.G, c.B, c.A });
            Assert.Equal(new[] { 151, -1, 7 }, file.Find("bootInventorySaveList").AsIntList());
            Assert.Equal(new[] { 3f, 0.25f }, file.Find("componentConditions").AsFloatList());
            Assert.Equal(new[] { "W", "" }, file.Find("assignedInputStrings").AsStringList());
            Assert.Equal(data, file.ToBytes());

            Assert.Equal(boolRec, Es2Record.Create("alarmSilent", true).ToBytes());
            Assert.Equal(floatRec, Es2Record.Create("odometer", 597146.0f).ToBytes());
            Assert.Equal(stringRec, Es2Record.Create("name", "Laika ü").ToBytes());
            Assert.Equal(colorRec, Es2Record.Create("customPaintRoof", new Es2Color(0.59f, 0.59f, 0.52f, 1f)).ToBytes());
            Assert.Equal(intList, Es2Record.Create("bootInventorySaveList", new[] { 151, -1, 7 }).ToBytes());
            Assert.Equal(floatList, Es2Record.Create("componentConditions", new[] { 3f, 0.25f }).ToBytes());
            Assert.Equal(stringList, Es2Record.Create("assignedInputStrings", new[] { "W", "" }).ToBytes());
        }

        [Fact]
        public void Changing_one_record_leaves_the_others_byte_for_byte()
        {
            byte[] a = Record("a", 0, IntHash, BitConverter.GetBytes(1));
            byte[] b = Record("b", 0, FloatHash, BitConverter.GetBytes(2f));
            byte[] c = Record("c", 0, BoolHash, new byte[] { 0 });
            Es2File file = Es2File.Parse(Concat(a, b, c));

            Es2File changed = file.With(file.Find("b").With(4.5f));

            Assert.Equal(Concat(a, Record("b", 0, FloatHash, BitConverter.GetBytes(4.5f)), c), changed.ToBytes());
            Assert.Equal(2f, file.Find("b").AsFloat());
        }

        [Fact]
        public void A_record_of_an_unknown_type_is_kept_as_it_is()
        {
            byte[] odd = Record("vector", 0, new byte[] { 1, 2, 3, 4 }, new byte[] { 9, 8, 7, 6, 5, 4, 3, 2, 1, 0, 1, 2 });
            byte[] dict = Concat(new byte[] { 0x7E, 0x01, (byte)'d', 0x11, 0, 0, 0, 0x52, 0xFF }, IntHash, IntHash, new byte[] { 0, 0, 0, 0, 0, 0, 0x7B });
            Es2File file = Es2File.Parse(Concat(odd, dict));

            Assert.Equal(Es2ValueType.Unknown, file.Find("vector").Type);
            Assert.Contains("unknown format", file.Find("vector").Describe());
            Assert.Throws<InvalidDataException>(() => file.Find("vector").AsInt());
            Assert.False(file.Find("d").IsList);
            Assert.Throws<InvalidDataException>(() => file.Find("d").AsIntList());
            Assert.Equal(Concat(odd, dict), file.ToBytes());
        }

        [Fact]
        public void A_value_of_another_type_is_refused()
        {
            Es2Record money = Es2File.Parse(Money).Records[0];

            Assert.Throws<InvalidDataException>(() => money.AsFloat());
            Assert.Throws<InvalidDataException>(() => money.AsIntList());
            Assert.Throws<InvalidDataException>(() => money.With(1.5f));
            Assert.Throws<InvalidDataException>(() => money.With(new[] { 1 }));
            Assert.Equal(100, money.With(100).AsInt());
        }

        [Fact]
        public void Bytes_after_a_zero_byte_are_kept_and_an_empty_file_has_no_records()
        {
            byte[] data = Concat(Money, new byte[] { 0, 1, 2 });

            Es2File file = Es2File.Parse(data);

            Assert.Single(file.Records);
            Assert.Equal(data, file.ToBytes());
            Assert.Empty(Es2File.Parse(new byte[0]).Records);
        }

        [Fact]
        public void Tags_are_added_replaced_and_removed()
        {
            Es2File file = Es2File.Empty.With(Es2Record.Create("x", 1)).With(Es2Record.Create("y", true));

            file = file.With(Es2Record.Create("x", 2)).Without("y").Without("missing");

            Es2Record x = Assert.Single(file.Records);
            Assert.Equal(2, x.AsInt());
        }

        [Theory]
        [InlineData(new byte[] { 0x7F })]                                                     // no record marker
        [InlineData(new byte[] { 0x7E, 0x00, 0x0A, 0x00, 0x00, 0x00, 0xFF, 0x56 })]           // length beyond the file
        [InlineData(new byte[] { 0x7E, 0x00, 0x06, 0x00, 0x00, 0x00, 0xFF, 1, 2, 3, 4, 0x00 })] // no terminator
        [InlineData(new byte[] { 0x7E, 0x00, 0x06, 0x00, 0x00, 0x00, 0x7F, 1, 2, 3, 4, 0x7B })] // encrypted
        [InlineData(new byte[] { 0x7E, 0x00, 0x06, 0x00, 0x00, 0x00, 0x10, 1, 2, 3, 4, 0x7B })] // unknown type key
        [InlineData(new byte[] { 0x7E, 0x05, 0x41 })]                                         // tag beyond the file
        public void A_broken_file_is_refused_as_a_whole(byte[] data)
        {
            Assert.Throws<InvalidDataException>(() => Es2File.Parse(data));
        }

        // Local copies of real save folders (SaveSamples), when present: every file reads, every
        // record of a known type decodes, and every file writes back to the same bytes. Read only.
        [Fact]
        public void Local_save_copies_read_and_write_back_unchanged()
        {
            Assert.SkipUnless(Directory.Exists(TestData.SaveSamples), "no local save copies (SaveSamples: " + TestData.SaveSamples + ")");
            int files = 0;
            foreach (string path in Directory.GetFiles(TestData.SaveSamples, "*", SearchOption.AllDirectories))
            {
                byte[] data = File.ReadAllBytes(path);
                Es2File file = Es2File.Parse(data);
                foreach (Es2Record record in file.Records)
                {
                    Assert.NotEqual(Es2ValueType.Unknown, record.Type);
                    Assert.DoesNotContain("unknown format", record.Describe());
                }
                Assert.Equal(data, file.ToBytes());
                files++;
            }
            Assert.SkipWhen(files == 0, "SaveSamples holds no files");
        }

        [Fact]
        public void A_payload_longer_than_its_value_is_refused()
        {
            Es2Record record = Es2File.Parse(Record("x", 0, IntHash, new byte[] { 1, 0, 0, 0, 9 })).Records[0];

            Assert.Throws<InvalidDataException>(() => record.AsInt());
            Assert.Contains("unknown format", record.Describe());
        }
    }
}
