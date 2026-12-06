using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NorasJalopyMods.Core.Tests
{
    public class TrackTagsTests
    {
        static byte[] Cat(params byte[][] parts) => parts.SelectMany(p => p).ToArray();
        static byte[] Ascii(string s) => Encoding.ASCII.GetBytes(s);
        static byte[] Audio => new byte[] { 0xFF, 0xFB, 0x90, 0x00, 1, 2, 3, 4 };

        static byte[] SyncSafe(int v) => new[] { (byte)(v >> 21 & 0x7F), (byte)(v >> 14 & 0x7F), (byte)(v >> 7 & 0x7F), (byte)(v & 0x7F) };
        static byte[] BigEndian(int v, int n) => Enumerable.Range(0, n).Select(i => (byte)(v >> (8 * (n - 1 - i)))).ToArray();
        static byte[] LittleEndian(int v) => BitConverter.GetBytes(v);

        // An ID3v2 tag of the given version with text frames (encoding byte + text bytes).
        static byte[] Id3v2(int version, params (string Id, byte Encoding, byte[] Text)[] frames)
        {
            var body = new List<byte>();
            foreach (var f in frames)
            {
                int size = 1 + f.Text.Length;
                body.AddRange(Ascii(f.Id));
                body.AddRange(version == 2 ? BigEndian(size, 3) : version == 4 ? SyncSafe(size) : BigEndian(size, 4));
                if (version != 2) { body.AddRange(new byte[2]); }
                body.Add(f.Encoding);
                body.AddRange(f.Text);
            }
            body.AddRange(new byte[16]);   // padding
            return Cat(Ascii("ID3"), new[] { (byte)version, (byte)0, (byte)0 }, SyncSafe(body.Count), body.ToArray());
        }

        static byte[] Id3v1(string title, string artist)
        {
            var tag = new byte[128];
            Ascii("TAG").CopyTo(tag, 0);
            Encoding.GetEncoding(28591).GetBytes(title).CopyTo(tag, 3);
            Encoding.GetEncoding(28591).GetBytes(artist).CopyTo(tag, 33);
            return tag;
        }

        [Fact]
        public void Id3v23_latin1()
        {
            var data = Cat(Id3v2(3, ("TIT2", 0, Encoding.GetEncoding(28591).GetBytes("Für Elise")), ("TPE1", 0, Ascii("Beethoven"))), Audio);
            Assert.Equal("Beethoven - Für Elise", TrackTags.Line(data, @"C:\m\x.mp3"));
        }

        [Fact]
        public void Id3v24_utf8_takes_the_first_of_several_values()
        {
            var data = Cat(Id3v2(4, ("TPE1", 3, Encoding.UTF8.GetBytes("Мумий Тролль\0Other")), ("TIT2", 3, Encoding.UTF8.GetBytes("Владивосток 2000"))), Audio);
            Assert.Equal("Мумий Тролль - Владивосток 2000", TrackTags.Line(data, "x.mp3"));
        }

        [Fact]
        public void Id3v23_utf16_with_bom()
        {
            var data = Cat(Id3v2(3, ("TPE1", 1, Cat(new byte[] { 0xFF, 0xFE }, Encoding.Unicode.GetBytes("Kraftwerk\0"))), ("TIT2", 1, Cat(new byte[] { 0xFE, 0xFF }, Encoding.BigEndianUnicode.GetBytes("Autobahn")))), Audio);
            Assert.Equal("Kraftwerk - Autobahn", TrackTags.Line(data, "x.mp3"));
        }

        [Fact]
        public void Id3v22_three_letter_frames()
        {
            var data = Cat(Id3v2(2, ("TT2", 0, Ascii("Title")), ("TP1", 0, Ascii("Artist"))), Audio);
            Assert.Equal("Artist - Title", TrackTags.Line(data, "x.mp3"));
        }

        [Fact]
        public void Id3v1_at_the_end()
        {
            Assert.Equal("Artist - Song", TrackTags.Line(Cat(Audio, Id3v1("Song", "Artist")), "x.mp3"));
        }

        [Fact]
        public void Id3v1_fills_what_the_id3v2_tag_lacks()
        {
            var data = Cat(Id3v2(3, ("TIT2", 0, Ascii("From v2"))), Audio, Id3v1("From v1", "Artist v1"));
            Assert.Equal("Artist v1 - From v2", TrackTags.Line(data, "x.mp3"));
        }

        [Fact]
        public void Ogg_vorbis_comments_with_any_key_case()
        {
            var comments = new[] { "title=Song", "ARTIST=Band", "ALBUM=X" }.Select(Encoding.UTF8.GetBytes).ToList();
            var header = Cat(new byte[] { 3 }, Ascii("vorbis"), LittleEndian(6), Ascii("vendor"), LittleEndian(comments.Count),
                Cat(comments.Select(c => Cat(LittleEndian(c.Length), c)).ToArray()));
            var data = Cat(Ascii("OggS"), new byte[40], new byte[] { 1 }, Ascii("vorbis"), new byte[30], header, new byte[100]);
            Assert.Equal("Band - Song", TrackTags.Line(data, "x.ogg"));
        }

        [Fact]
        public void Wav_info_list_in_utf8_or_latin1()
        {
            byte[] Sub(string id, byte[] text) => Cat(Ascii(id), LittleEndian(text.Length), text, text.Length % 2 == 1 ? new byte[1] : new byte[0]);
            var info = Cat(Ascii("INFO"), Sub("INAM", Encoding.UTF8.GetBytes("Grüße\0")), Sub("IART", Encoding.GetEncoding(28591).GetBytes("Mädchen\0")));
            var fmt = Cat(Ascii("fmt "), LittleEndian(16), new byte[16]);
            var dataChunk = Cat(Ascii("data"), LittleEndian(4), new byte[4]);
            var list = Cat(Ascii("LIST"), LittleEndian(info.Length), info);
            var body = Cat(Ascii("WAVE"), fmt, dataChunk, list);
            Assert.Equal("Mädchen - Grüße", TrackTags.Line(Cat(Ascii("RIFF"), LittleEndian(body.Length), body), "x.wav"));
        }

        [Fact]
        public void Title_alone_without_an_artist()
        {
            Assert.Equal("Only Title", TrackTags.Line(Cat(Id3v2(3, ("TIT2", 0, Ascii("Only Title"))), Audio), "x.mp3"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(new byte[0])]
        [InlineData(new byte[] { 0x49, 0x44, 0x33, 3, 0, 0, 0x7F, 0x7F, 0x7F, 0x7F, 0x54, 0x49 })]   // "ID3" with a size beyond the file
        public void Without_tags_the_file_name_is_used(byte[] data)
        {
            Assert.Equal("Artist - Song", TrackTags.Line(data, @"Y:\Musik\Artist - Song.mp3"));
        }

        [Fact]
        public void Line_breaks_and_blank_values_are_cleaned()
        {
            var data = Cat(Id3v2(3, ("TIT2", 0, Ascii(" Two\r\nLines ")), ("TPE1", 0, Ascii("   "))), Audio);
            Assert.Equal("Two  Lines", TrackTags.Line(data, "x.mp3"));
        }
    }
}
