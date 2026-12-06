using System;
using System.Text;

namespace NorasJalopyMods
{
    // Artist and title of a music file, read from its own tags: ID3v2 (2.2, 2.3, 2.4) or ID3v1 in MP3
    // files, the Vorbis comments of an OGG file, the INFO list of a WAV file. Line gives what the
    // uncle says ("<artist> - <title>"), falling back to the file name. Shared by the game and the
    // tests (net35, no Unity).
    internal static class TrackTags
    {
        // OGG: the comment header follows the identification header in the first pages.
        const int OggSearch = 64 * 1024;

        // "<artist> - <title>", the title alone without an artist, else the file name without its
        // extension (often "Artist - Title" already).
        public static string Line(byte[] data, string path)
        {
            string artist = null, title = null;
            if (data != null)
            {
                try { Read(data, out artist, out title); }
                catch (Exception) { artist = title = null; }   // a damaged tag is no reason to fail
            }
            artist = Clean(artist);
            title = Clean(title);
            if (title != null) { return artist != null ? artist + " - " + title : title; }
            // The track list holds Windows paths; split by hand so the tests behave alike on Linux.
            string name = path ?? "";
            name = name.Substring(Math.Max(name.LastIndexOf('\\'), name.LastIndexOf('/')) + 1);
            int dot = name.LastIndexOf('.');
            return dot > 0 ? name.Substring(0, dot) : name;
        }

        public static void Read(byte[] data, out string artist, out string title)
        {
            artist = title = null;
            if (StartsWith(data, 0, "ID3")) { ReadId3v2(data, ref artist, ref title); }
            else if (StartsWith(data, 0, "OggS")) { ReadVorbis(data, ref artist, ref title); }
            else if (StartsWith(data, 0, "RIFF") && StartsWith(data, 8, "WAVE")) { ReadWavInfo(data, ref artist, ref title); }
            if ((artist == null || title == null) && data.Length >= 128 && StartsWith(data, data.Length - 128, "TAG"))
            {
                // ID3v1 at the end of an MP3 (also behind an ID3v2 without these frames).
                if (title == null) { title = Latin1(data, data.Length - 125, 30); }
                if (artist == null) { artist = Latin1(data, data.Length - 95, 30); }
            }
        }

        static void ReadId3v2(byte[] d, ref string artist, ref string title)
        {
            if (d.Length < 10) { return; }
            int version = d[3];
            int flags = d[5];
            int end = Math.Min(d.Length, 10 + SyncSafe(d, 6));
            int pos = 10;
            if ((flags & 0x40) != 0 && version >= 3)
            {
                // Extended header: 2.3 gives its size without the size field, 2.4 with it (syncsafe).
                pos += version == 3 ? 4 + BigEndian(d, pos, 4) : SyncSafe(d, pos);
            }
            int idLength = version == 2 ? 3 : 4;
            int headerLength = version == 2 ? 6 : 10;
            while (pos + headerLength <= end)
            {
                if (d[pos] == 0) { break; }   // padding
                string id = Encoding.ASCII.GetString(d, pos, idLength);
                int size = version == 2 ? BigEndian(d, pos + 3, 3) : version == 4 ? SyncSafe(d, pos + 4) : BigEndian(d, pos + 4, 4);
                int body = pos + headerLength;
                if (size <= 0 || body + size > end) { break; }
                if (id == "TPE1" || id == "TP1") { artist = artist ?? Id3Text(d, body, size); }
                else if (id == "TIT2" || id == "TT2") { title = title ?? Id3Text(d, body, size); }
                pos = body + size;
            }
        }

        // A text frame: an encoding byte (0 Latin-1, 1 UTF-16 with BOM, 2 UTF-16BE, 3 UTF-8), then the
        // text; several values (2.4) are separated by a null, the first one is taken.
        static string Id3Text(byte[] d, int offset, int size)
        {
            if (size < 2) { return null; }
            int encoding = d[offset];
            int start = offset + 1, length = size - 1;
            string text;
            switch (encoding)
            {
                case 1:
                    if (length >= 2 && d[start] == 0xFE && d[start + 1] == 0xFF) { text = Encoding.BigEndianUnicode.GetString(d, start + 2, length - 2); }
                    else if (length >= 2 && d[start] == 0xFF && d[start + 1] == 0xFE) { text = Encoding.Unicode.GetString(d, start + 2, length - 2); }
                    else { text = Encoding.Unicode.GetString(d, start, length); }
                    break;
                case 2: text = Encoding.BigEndianUnicode.GetString(d, start, length); break;
                case 3: text = Encoding.UTF8.GetString(d, start, length); break;
                default: text = Latin1(d, start, length); break;
            }
            int nul = text.IndexOf('\0');
            return nul >= 0 ? text.Substring(0, nul) : text;
        }

        // The Vorbis comment header ("\x03vorbis"): vendor string, then "KEY=value" entries in UTF-8,
        // all lengths little-endian. Assumed within the first pages (it may span a page boundary
        // only for very large headers, such as embedded cover art after the names).
        static void ReadVorbis(byte[] d, ref string artist, ref string title)
        {
            int limit = Math.Min(d.Length, OggSearch);
            int at = IndexOf(d, Encoding.ASCII.GetBytes("\u0003vorbis"), 0, limit);
            if (at < 0) { return; }
            int pos = at + 7;
            if (pos + 4 > d.Length) { return; }
            pos += 4 + LittleEndian(d, pos);
            if (pos + 4 > d.Length) { return; }
            int count = LittleEndian(d, pos);
            pos += 4;
            for (int i = 0; i < count && pos + 4 <= d.Length; i++)
            {
                int length = LittleEndian(d, pos);
                pos += 4;
                if (length < 0 || pos + length > d.Length) { return; }
                string entry = Encoding.UTF8.GetString(d, pos, length);
                pos += length;
                int eq = entry.IndexOf('=');
                if (eq <= 0) { continue; }
                string key = entry.Substring(0, eq).ToUpperInvariant();
                if (key == "ARTIST") { artist = artist ?? entry.Substring(eq + 1); }
                else if (key == "TITLE") { title = title ?? entry.Substring(eq + 1); }
            }
        }

        // RIFF chunks; a "LIST" chunk of type "INFO" holds IART (artist) and INAM (title), null
        // terminated, in UTF-8 or Latin-1.
        static void ReadWavInfo(byte[] d, ref string artist, ref string title)
        {
            int pos = 12;
            while (pos + 8 <= d.Length)
            {
                int size = LittleEndian(d, pos + 4);
                if (size < 0) { return; }
                if (StartsWith(d, pos, "LIST") && pos + 12 <= d.Length && StartsWith(d, pos + 8, "INFO"))
                {
                    int sub = pos + 12, end = Math.Min(d.Length, pos + 8 + size);
                    while (sub + 8 <= end)
                    {
                        int length = LittleEndian(d, sub + 4);
                        if (length < 0 || sub + 8 + length > end) { break; }
                        if (StartsWith(d, sub, "IART")) { artist = artist ?? Text(d, sub + 8, length); }
                        else if (StartsWith(d, sub, "INAM")) { title = title ?? Text(d, sub + 8, length); }
                        sub += 8 + length + (length & 1);
                    }
                }
                pos += 8 + size + (size & 1);
            }
        }

        // UTF-8 when the bytes are valid UTF-8, else Latin-1; up to the first null.
        static string Text(byte[] d, int offset, int length)
        {
            string text;
            try { text = new UTF8Encoding(false, true).GetString(d, offset, length); }
            catch (ArgumentException) { text = Latin1(d, offset, length); }
            int nul = text.IndexOf('\0');
            return nul >= 0 ? text.Substring(0, nul) : text;
        }

        static string Latin1(byte[] d, int offset, int length)
        {
            var chars = new char[length];
            int n = 0;
            for (int i = 0; i < length && d[offset + i] != 0; i++) { chars[n++] = (char)d[offset + i]; }
            return new string(chars, 0, n);
        }

        static string Clean(string s)
        {
            if (s == null) { return null; }
            s = s.Replace('\r', ' ').Replace('\n', ' ').Trim();
            return s.Length == 0 ? null : s;
        }

        static bool StartsWith(byte[] d, int offset, string ascii)
        {
            if (offset < 0 || offset + ascii.Length > d.Length) { return false; }
            for (int i = 0; i < ascii.Length; i++) { if (d[offset + i] != ascii[i]) { return false; } }
            return true;
        }

        static int IndexOf(byte[] d, byte[] pattern, int from, int limit)
        {
            for (int i = from; i + pattern.Length <= limit; i++)
            {
                int j = 0;
                while (j < pattern.Length && d[i + j] == pattern[j]) { j++; }
                if (j == pattern.Length) { return i; }
            }
            return -1;
        }

        static int SyncSafe(byte[] d, int o) => (d[o] & 0x7F) << 21 | (d[o + 1] & 0x7F) << 14 | (d[o + 2] & 0x7F) << 7 | (d[o + 3] & 0x7F);

        static int BigEndian(byte[] d, int o, int n)
        {
            int v = 0;
            for (int i = 0; i < n; i++) { v = v << 8 | d[o + i]; }
            return v;
        }

        static int LittleEndian(byte[] d, int o) => d[o] | d[o + 1] << 8 | d[o + 2] << 16 | d[o + 3] << 24;
    }
}
