using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;

namespace NorasJalopyMods.Core
{
    // The value types the game stores with Easy Save 2 (game 1.0 saves hold nothing else).
    public enum Es2ValueType { Unknown, Boolean, Int32, Single, String, Color }

    // A Color record: four floats, as Unity's Color.
    public struct Es2Color
    {
        public Es2Color(float r, float g, float b, float a) { R = r; G = g; B = b; A = a; }
        public float R { get; }
        public float G { get; }
        public float B { get; }
        public float A { get; }
        public override string ToString() => string.Format(System.Globalization.CultureInfo.InvariantCulture, "({0}, {1}, {2}, {3})", R, G, B, A);
    }

    // One Easy Save 2 record: tag, optional collection key, value type hash (plus a key type hash for
    // dictionaries), the payload, and the 0x7B terminator. A record is immutable; the With methods
    // return a changed copy. A record read from a file keeps its original bytes and is written back
    // from them unchanged, so a record the reader does not understand still round-trips exactly.
    public sealed class Es2Record
    {
        public const byte ListKey = 0x53;

        internal Es2Record(string tag, byte collection, int valueTypeHash, int? keyTypeHash, byte[] payload, byte[] raw)
        {
            Tag = tag ?? "";
            Collection = collection;
            ValueTypeHash = valueTypeHash;
            KeyTypeHash = keyTypeHash;
            this.payload = payload;
            Raw = raw;
        }

        readonly byte[] payload;

        public string Tag { get; }
        // 0 for a single value, otherwise the collection key byte (0x53 for List<T>).
        public byte Collection { get; }
        public int ValueTypeHash { get; }
        public int? KeyTypeHash { get; }
        public Es2ValueType Type => Es2Hash.TypeOf(ValueTypeHash);
        public bool IsList => Collection == ListKey && KeyTypeHash == null;
        public bool IsSingle => Collection == 0 && KeyTypeHash == null;

        // The record's bytes as read from the file; null for a record built or changed here.
        internal byte[] Raw { get; }

        public byte[] Payload() => (byte[])payload.Clone();

        // The record as written to a file.
        public byte[] ToBytes()
        {
            if (Raw != null) { return (byte[])Raw.Clone(); }
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms, new UTF8Encoding(false)))
            {
                w.Write((byte)0x7E);
                w.Write(Tag);
                long lengthPos = ms.Position;
                w.Write(0);
                if (Collection != 0) { w.Write(Collection); }
                w.Write((byte)0xFF);
                w.Write(ValueTypeHash);
                if (KeyTypeHash != null) { w.Write(KeyTypeHash.Value); }
                w.Write(payload);
                w.Write((byte)0x7B);
                long end = ms.Position;
                ms.Position = lengthPos;
                w.Write((int)(end - lengthPos - 4));
                w.Flush();
                return ms.ToArray();
            }
        }

        // Typed reads. Each checks the record's shape and type and reads the whole payload, so a
        // record of another type is refused instead of read as garbage.
        public bool AsBool() => Single(Es2ValueType.Boolean, r => ReadBool(r));
        public int AsInt() => Single(Es2ValueType.Int32, r => r.ReadInt32());
        public float AsFloat() => Single(Es2ValueType.Single, r => r.ReadSingle());
        public string AsString() => Single(Es2ValueType.String, r => r.ReadString());
        public Es2Color AsColor() => Single(Es2ValueType.Color, ReadColor);
        public IList<int> AsIntList() => List(Es2ValueType.Int32, r => r.ReadInt32());
        public IList<float> AsFloatList() => List(Es2ValueType.Single, r => r.ReadSingle());
        public IList<string> AsStringList() => List(Es2ValueType.String, r => r.ReadString());

        // A text for display: the value, or a short note for a record of an unknown shape.
        public string Describe()
        {
            try
            {
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                if (IsSingle)
                {
                    switch (Type)
                    {
                        case Es2ValueType.Boolean: return AsBool() ? "true" : "false";
                        case Es2ValueType.Int32: return AsInt().ToString(inv);
                        case Es2ValueType.Single: return AsFloat().ToString("R", inv);
                        case Es2ValueType.String: return "\"" + AsString() + "\"";
                        case Es2ValueType.Color: return AsColor().ToString();
                    }
                }
                else if (IsList)
                {
                    switch (Type)
                    {
                        case Es2ValueType.Int32: return "[" + string.Join(", ", ToStrings(AsIntList(), v => v.ToString(inv))) + "]";
                        case Es2ValueType.Single: return "[" + string.Join(", ", ToStrings(AsFloatList(), v => v.ToString("R", inv))) + "]";
                        case Es2ValueType.String: return "[" + string.Join(", ", ToStrings(AsStringList(), v => "\"" + v + "\"")) + "]";
                    }
                }
            }
            catch (InvalidDataException) { }
            return "(" + payload.Length + " bytes, unknown format)";
        }

        // Changed copies of the same tag and type.
        public Es2Record With(bool value) => WithSingle(Es2ValueType.Boolean, w => w.Write((byte)(value ? 1 : 0)));
        public Es2Record With(int value) => WithSingle(Es2ValueType.Int32, w => w.Write(value));
        public Es2Record With(float value) => WithSingle(Es2ValueType.Single, w => w.Write(value));
        public Es2Record With(string value) => WithSingle(Es2ValueType.String, w => w.Write(value ?? ""));
        public Es2Record With(Es2Color value) => WithSingle(Es2ValueType.Color, w => WriteColor(w, value));
        public Es2Record With(IList<int> values) => WithList(Es2ValueType.Int32, values, (w, v) => w.Write(v));
        public Es2Record With(IList<float> values) => WithList(Es2ValueType.Single, values, (w, v) => w.Write(v));
        public Es2Record With(IList<string> values) => WithList(Es2ValueType.String, values, (w, v) => w.Write(v ?? ""));

        // New records, as the game writes them.
        public static Es2Record Create(string tag, bool value) => Build(tag, 0, Es2ValueType.Boolean, w => w.Write((byte)(value ? 1 : 0)));
        public static Es2Record Create(string tag, int value) => Build(tag, 0, Es2ValueType.Int32, w => w.Write(value));
        public static Es2Record Create(string tag, float value) => Build(tag, 0, Es2ValueType.Single, w => w.Write(value));
        public static Es2Record Create(string tag, string value) => Build(tag, 0, Es2ValueType.String, w => w.Write(value ?? ""));
        public static Es2Record Create(string tag, Es2Color value) => Build(tag, 0, Es2ValueType.Color, w => WriteColor(w, value));
        public static Es2Record Create(string tag, IList<int> values) => Build(tag, ListKey, Es2ValueType.Int32, ListWriter(values, (w, v) => w.Write(v)));
        public static Es2Record Create(string tag, IList<float> values) => Build(tag, ListKey, Es2ValueType.Single, ListWriter(values, (w, v) => w.Write(v)));
        public static Es2Record Create(string tag, IList<string> values) => Build(tag, ListKey, Es2ValueType.String, ListWriter(values, (w, v) => w.Write(v ?? "")));

        // True when both records hold the same bytes.
        public bool SameBytes(Es2Record other)
        {
            if (other == null) { return false; }
            byte[] a = ToBytes(), b = other.ToBytes();
            if (a.Length != b.Length) { return false; }
            for (int i = 0; i < a.Length; i++) { if (a[i] != b[i]) { return false; } }
            return true;
        }

        T Single<T>(Es2ValueType type, Func<BinaryReader, T> read)
        {
            Expect(IsSingle, type);
            using (var r = Reader())
            {
                T value = read(r);
                End(r);
                return value;
            }
        }

        IList<T> List<T>(Es2ValueType type, Func<BinaryReader, T> read)
        {
            Expect(IsList, type);
            using (var r = Reader())
            {
                if (r.ReadByte() != 0) { throw Bad("list without its 0x00 prefix"); }
                int count = r.ReadInt32();
                if (count < 0 || count > payload.Length) { throw Bad("list count " + count); }
                var items = new List<T>(count);
                for (int i = 0; i < count; i++) { items.Add(read(r)); }
                End(r);
                return new ReadOnlyCollection<T>(items);
            }
        }

        Es2Record WithSingle(Es2ValueType type, Action<BinaryWriter> write)
        {
            Expect(IsSingle, type);
            return Build(Tag, 0, type, write);
        }

        Es2Record WithList<T>(Es2ValueType type, IList<T> values, Action<BinaryWriter, T> write)
        {
            Expect(IsList, type);
            return Build(Tag, ListKey, type, ListWriter(values, write));
        }

        void Expect(bool shape, Es2ValueType type)
        {
            if (!shape || Type != type)
            {
                throw new InvalidDataException("Record \"" + Tag + "\" is " + Shape() + ", not " + (type == Es2ValueType.Unknown ? "" : type.ToString()) + ".");
            }
        }

        string Shape() => (IsSingle ? "" : IsList ? "a list of " : "a collection of ") + (Type == Es2ValueType.Unknown ? "an unknown type" : Type.ToString());

        BinaryReader Reader() => new BinaryReader(new MemoryStream(payload, false), new UTF8Encoding(false, true));

        void End(BinaryReader r)
        {
            if (r.BaseStream.Position != payload.Length) { throw Bad("payload longer than its value"); }
        }

        InvalidDataException Bad(string what) => new InvalidDataException("Record \"" + Tag + "\": " + what + ".");

        static bool ReadBool(BinaryReader r)
        {
            byte b = r.ReadByte();
            if (b > 1) { throw new InvalidDataException("Boolean byte " + b + "."); }
            return b == 1;
        }

        static Es2Color ReadColor(BinaryReader r) => new Es2Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        static void WriteColor(BinaryWriter w, Es2Color c) { w.Write(c.R); w.Write(c.G); w.Write(c.B); w.Write(c.A); }

        static Action<BinaryWriter> ListWriter<T>(IList<T> values, Action<BinaryWriter, T> write)
        {
            if (values == null) { throw new ArgumentNullException(nameof(values)); }
            return w =>
            {
                w.Write((byte)0);
                w.Write(values.Count);
                foreach (T v in values) { write(w, v); }
            };
        }

        static Es2Record Build(string tag, byte collection, Es2ValueType type, Action<BinaryWriter> write)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms, new UTF8Encoding(false)))
            {
                write(w);
                w.Flush();
                return new Es2Record(tag, collection, Es2Hash.Of(type), null, ms.ToArray(), null);
            }
        }

        static IEnumerable<string> ToStrings<T>(IEnumerable<T> items, Func<T, string> format)
        {
            foreach (T item in items) { yield return format(item); }
        }
    }
}
