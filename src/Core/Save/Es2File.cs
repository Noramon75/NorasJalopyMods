using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;

namespace NorasJalopyMods.Core
{
    // One file of the save folder as Easy Save 2 writes it: records one after another, no header and
    // no checksum. A file without "?tag=" in the game's key holds one record with an empty tag; the
    // four .txt files hold several tagged records. Reading stops at the end or at a 0x00 byte where a
    // record should start, as ES2 does; bytes from there on are kept as they are. The format is
    // documented in docs/save-format.md.
    public sealed class Es2File
    {
        Es2File(IList<Es2Record> records, byte[] trailer)
        {
            Records = new ReadOnlyCollection<Es2Record>(records);
            this.trailer = trailer;
        }

        readonly byte[] trailer;

        public IList<Es2Record> Records { get; }

        public static readonly Es2File Empty = new Es2File(new List<Es2Record>(), new byte[0]);

        // Throws InvalidDataException for anything that is not a plain (unencrypted) ES2 file.
        public static Es2File Parse(byte[] data)
        {
            if (data == null) { throw new ArgumentNullException(nameof(data)); }
            var records = new List<Es2Record>();
            int pos = 0;
            while (pos < data.Length && data[pos] != 0x00)
            {
                records.Add(ReadRecord(data, ref pos));
            }
            byte[] trailer = new byte[data.Length - pos];
            Array.Copy(data, pos, trailer, 0, trailer.Length);
            return new Es2File(records, trailer);
        }

        public byte[] ToBytes()
        {
            using (var ms = new MemoryStream())
            {
                foreach (Es2Record record in Records)
                {
                    byte[] bytes = record.ToBytes();
                    ms.Write(bytes, 0, bytes.Length);
                }
                ms.Write(trailer, 0, trailer.Length);
                return ms.ToArray();
            }
        }

        // The first record with the tag, or null.
        public Es2Record Find(string tag)
        {
            foreach (Es2Record record in Records)
            {
                if (record.Tag == (tag ?? "")) { return record; }
            }
            return null;
        }

        // A copy with the record put in place of the record with the same tag, or appended.
        public Es2File With(Es2Record record)
        {
            if (record == null) { throw new ArgumentNullException(nameof(record)); }
            var records = new List<Es2Record>(Records);
            int index = records.FindIndex(r => r.Tag == record.Tag);
            if (index >= 0) { records[index] = record; } else { records.Add(record); }
            return new Es2File(records, trailer);
        }

        // A copy without the record of that tag (unchanged when there is none).
        public Es2File Without(string tag)
        {
            var records = new List<Es2Record>(Records);
            records.RemoveAll(r => r.Tag == (tag ?? ""));
            return new Es2File(records, trailer);
        }

        static Es2Record ReadRecord(byte[] data, ref int pos)
        {
            int start = pos;
            if (data[pos] != 0x7E) { throw Bad(start, "no record marker 0x7E"); }
            pos++;
            string tag = ReadString(data, ref pos, start);
            int length = ReadInt(data, ref pos, start);
            int end = pos + length;
            if (length < 6 || end > data.Length) { throw Bad(start, "record length " + length + " beyond the file"); }
            if (data[end - 1] != 0x7B) { throw Bad(start, "no terminator 0x7B"); }
            byte collection = 0;
            byte key = data[pos++];
            if (key == 0x7F || key == 0x79) { throw Bad(start, "encrypted record"); }
            if (key >= 0x51 && key <= 0x56)
            {
                collection = key;
                key = data[pos++];
            }
            if (key != 0xFF) { throw Bad(start, "type key 0x" + key.ToString("X2") + " instead of 0xFF"); }
            int valueHash = ReadInt(data, ref pos, start);
            int? keyHash = null;
            if (collection == 0x52) { keyHash = ReadInt(data, ref pos, start); }
            if (pos > end - 1) { throw Bad(start, "header longer than the record"); }
            byte[] payload = new byte[end - 1 - pos];
            Array.Copy(data, pos, payload, 0, payload.Length);
            byte[] raw = new byte[end - start];
            Array.Copy(data, start, raw, 0, raw.Length);
            pos = end;
            return new Es2Record(tag, collection, valueHash, keyHash, payload, raw);
        }

        // .NET BinaryWriter string: 7-bit encoded byte length, then UTF-8.
        static string ReadString(byte[] data, ref int pos, int start)
        {
            int length = 0, shift = 0;
            while (true)
            {
                if (pos >= data.Length || shift > 28) { throw Bad(start, "broken tag length"); }
                byte b = data[pos++];
                length |= (b & 0x7F) << shift;
                if ((b & 0x80) == 0) { break; }
                shift += 7;
            }
            if (length < 0 || pos + length > data.Length) { throw Bad(start, "tag beyond the file"); }
            string s;
            try { s = new UTF8Encoding(false, true).GetString(data, pos, length); }
            catch (DecoderFallbackException) { throw Bad(start, "tag is not UTF-8"); }
            pos += length;
            return s;
        }

        static int ReadInt(byte[] data, ref int pos, int start)
        {
            if (pos + 4 > data.Length) { throw Bad(start, "file ends inside the record"); }
            int v = data[pos] | (data[pos + 1] << 8) | (data[pos + 2] << 16) | (data[pos + 3] << 24);
            pos += 4;
            return v;
        }

        static InvalidDataException Bad(int offset, string what) => new InvalidDataException("Not a readable save file: " + what + " at byte " + offset + ".");
    }
}
