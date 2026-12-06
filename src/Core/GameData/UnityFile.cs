using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;

namespace NorasJalopyMods.Core
{
    // One serialized file of the game's data folder (Jalopy_Data/level2, sharedassets*.assets,
    // resources.assets) as Unity 4.5 writes it (serialized file format 9): a big-endian header,
    // then little-endian metadata with the type trees, the object table, and the external file
    // references, then the object data. Only the metadata is read when the file is opened; an
    // object is read when it is asked for, so the 600 MB of sharedassets3.assets are never read as
    // a whole. Other format versions are refused.
    public sealed class UnityFile : IDisposable
    {
        public const int ClassGameObject = 1;
        public const int ClassTextAsset = 49;
        public const int ClassMonoBehaviour = 114;
        public const int ClassMonoScript = 115;

        const int FormatVersion = 9;
        const int HeaderSize = 20;

        readonly Stream stream;
        readonly long dataOffset;
        readonly Dictionary<long, Entry> objects = new Dictionary<long, Entry>();

        struct Entry
        {
            public uint Start;
            public uint Size;
            public int ClassId;
        }

        UnityFile(Stream stream, long dataOffset)
        {
            this.stream = stream;
            this.dataOffset = dataOffset;
        }

        public string UnityVersion { get; private set; }

        // The file names of the external references; a pointer's file ID n > 0 means Externals[n - 1].
        public IList<string> Externals { get; private set; }

        // SHA-256 of the header and the metadata: identifies the file's object table, and with it the
        // place of every object, without reading the data behind it.
        public string MetadataHash { get; private set; }

        public IEnumerable<long> Objects
        {
            get { return objects.Keys; }
        }

        public bool Has(long pathId) => objects.ContainsKey(pathId);

        public int ClassOf(long pathId) => Get(pathId).ClassId;

        public byte[] Read(long pathId)
        {
            Entry e = Get(pathId);
            var data = new byte[e.Size];
            stream.Position = dataOffset + e.Start;
            int done = 0;
            while (done < data.Length)
            {
                int n = stream.Read(data, done, data.Length - done);
                if (n <= 0) { throw new InvalidDataException("object " + pathId + " ends after the end of the file"); }
                done += n;
            }
            return data;
        }

        Entry Get(long pathId)
        {
            if (!objects.TryGetValue(pathId, out Entry e)) { throw new InvalidDataException("no object " + pathId + " in the file"); }
            return e;
        }

        public void Dispose() => stream.Dispose();

        public static UnityFile Open(string path)
        {
            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16);
            try { return Open(stream); }
            catch
            {
                stream.Dispose();
                throw;
            }
        }

        // Takes ownership of the stream.
        public static UnityFile Open(Stream stream)
        {
            var head = new byte[HeaderSize];
            stream.Position = 0;
            if (stream.Read(head, 0, HeaderSize) != HeaderSize) { throw new InvalidDataException("not a Unity data file: too short"); }
            uint metadataSize = BigEndian(head, 0);
            uint fileSize = BigEndian(head, 4);
            uint version = BigEndian(head, 8);
            uint dataOffset = BigEndian(head, 12);
            if (version != FormatVersion) { throw new InvalidDataException("not a Unity 4.5 data file: format " + version); }
            if (head[16] != 0) { throw new InvalidDataException("big-endian Unity data files are not supported"); }
            if (fileSize != stream.Length || metadataSize > fileSize || dataOffset > fileSize) { throw new InvalidDataException("the Unity data file is truncated"); }

            var metadata = new byte[metadataSize];
            if (stream.Read(metadata, 0, metadata.Length) != metadata.Length) { throw new InvalidDataException("the Unity data file is truncated"); }
            var whole = new byte[HeaderSize + metadata.Length];
            Buffer.BlockCopy(head, 0, whole, 0, HeaderSize);
            Buffer.BlockCopy(metadata, 0, whole, HeaderSize, metadata.Length);

            var file = new UnityFile(stream, dataOffset) { MetadataHash = Hashes.Sha256(whole) };
            var r = new UnityReader(metadata);
            try
            {
                file.UnityVersion = r.CString();
                r.Int32(); // target platform
                int types = r.Int32();
                for (int i = 0; i < types; i++)
                {
                    r.Int32(); // class ID
                    SkipTypeTree(r);
                }
                bool bigIds = r.Int32() != 0;
                int count = r.Int32();
                for (int i = 0; i < count; i++)
                {
                    long pathId = bigIds ? r.Int64() : r.Int32();
                    var e = new Entry { Start = (uint)r.Int32(), Size = (uint)r.Int32() };
                    r.Int32(); // type ID
                    e.ClassId = r.UInt16();
                    r.UInt16(); // destroyed
                    if (dataOffset + (long)e.Start + e.Size > fileSize) { throw new InvalidDataException("object " + pathId + " ends after the end of the file"); }
                    file.objects[pathId] = e;
                }
                int externals = r.Int32();
                var names = new List<string>();
                for (int i = 0; i < externals; i++)
                {
                    r.CString(); // empty
                    r.Skip(16 + 4); // GUID, type
                    names.Add(r.CString());
                }
                file.Externals = new ReadOnlyCollection<string>(names);
            }
            catch (ArgumentOutOfRangeException) { throw new InvalidDataException("the metadata of the Unity data file is cut off"); }
            return file;
        }

        // The type tree of format 9 (one node: type, name, size, index, flags, version, meta flags,
        // children). The object layouts are not taken from it: the game's own scripts have no tree
        // in a player build, so their layout comes from the game DLL (ScriptLayout).
        static void SkipTypeTree(UnityReader r)
        {
            r.CString();
            r.CString();
            r.Skip(5 * 4);
            int children = r.Int32();
            for (int i = 0; i < children; i++) { SkipTypeTree(r); }
        }

        static uint BigEndian(byte[] b, int at) => (uint)(b[at] << 24 | b[at + 1] << 16 | b[at + 2] << 8 | b[at + 3]);
    }

    // A pointer to a Unity object: the file (0 = the same file, n = the file's external n) and the
    // object's path ID in it.
    public struct UnityPtr
    {
        public UnityPtr(int file, long pathId)
        {
            File = file;
            PathId = pathId;
        }

        public int File { get; }
        public long PathId { get; }
        public bool IsNull => PathId == 0;
    }

    // Little-endian reads of serialized Unity data, with the 4-byte alignment Unity puts after
    // bytes, booleans, and strings.
    public sealed class UnityReader
    {
        readonly byte[] data;

        public UnityReader(byte[] data) { this.data = data; }

        public int Position { get; private set; }
        public int Length => data.Length;

        void Need(int n)
        {
            if (n < 0 || Position + n > data.Length) { throw new ArgumentOutOfRangeException(nameof(n), "read past the end of the object"); }
        }

        public void Skip(int n)
        {
            Need(n);
            Position += n;
        }

        public void Align() => Position = Math.Min(data.Length, (Position + 3) & ~3);

        public int Int32()
        {
            Need(4);
            int v = BitConverter.ToInt32(data, Position);
            Position += 4;
            return v;
        }

        public long Int64()
        {
            Need(8);
            long v = BitConverter.ToInt64(data, Position);
            Position += 8;
            return v;
        }

        public int UInt16()
        {
            Need(2);
            int v = BitConverter.ToUInt16(data, Position);
            Position += 2;
            return v;
        }

        public float Single()
        {
            Need(4);
            float v = BitConverter.ToSingle(data, Position);
            Position += 4;
            return v;
        }

        public byte Byte()
        {
            Need(1);
            return data[Position++];
        }

        public bool Bool()
        {
            bool v = Byte() != 0;
            Align();
            return v;
        }

        public UnityPtr Ptr() => new UnityPtr(Int32(), Int32());

        public byte[] Bytes()
        {
            int n = Int32();
            Need(n);
            var v = new byte[n];
            Buffer.BlockCopy(data, Position, v, 0, n);
            Position += n;
            Align();
            return v;
        }

        public string String() => Encoding.UTF8.GetString(Bytes());

        public string CString()
        {
            int end = Array.IndexOf(data, (byte)0, Position);
            if (end < 0) { throw new ArgumentOutOfRangeException(nameof(end), "string without its end"); }
            string v = Encoding.UTF8.GetString(data, Position, end - Position);
            Position = end + 1;
            return v;
        }
    }
}
