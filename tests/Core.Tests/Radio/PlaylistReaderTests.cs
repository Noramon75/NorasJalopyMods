using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace NorasJalopyMods.Core.Tests
{
    public class PlaylistReaderTests
    {
        const string Base = @"D:\Lists";

        static string[] Parse(string ext, string text, Encoding enc = null, bool bom = false)
        {
            byte[] body = (enc ?? new UTF8Encoding(false)).GetBytes(text);
            byte[] data = bom ? new byte[] { 0xEF, 0xBB, 0xBF }.Concat(body).ToArray() : body;
            return PlaylistReader.Parse(ext, data, Base).ToArray();
        }

        [Fact]
        public void M3u_skips_comments_resolves_relative_and_keeps_duplicates()
        {
            string[] r = Parse(".m3u", "#EXTM3U\r\n#EXTINF:1,x\r\nE:\\Music\\a.mp3\r\nsub/b.mp3\r\n..\\c.ogg\r\nE:\\Music\\a.mp3\r\n\r\n");
            Assert.Equal(new[] { @"E:\Music\a.mp3", @"D:\Lists\sub\b.mp3", @"D:\c.ogg", @"E:\Music\a.mp3" }, r);
        }

        [Fact]
        public void M3u8_with_bom_and_umlaut()
        {
            string[] r = Parse(".m3u8", "#EXTM3U\nE:/Müsik/ä.mp3\n", bom: true);
            Assert.Equal(new[] { @"E:\Müsik\ä.mp3" }, r);
        }

        [Fact]
        public void M3u_in_latin1_decodes_the_umlaut()
        {
            string[] r = Parse(".m3u", "E:\\Müsik\\a.mp3\r\n", Encoding.GetEncoding(28591));
            Assert.Equal(new[] { @"E:\Müsik\a.mp3" }, r);
        }

        [Fact]
        public void M3u_skips_http_entries_and_keeps_unc_paths()
        {
            string[] r = Parse(".m3u", "http://example.org/s.mp3\r\nhttps://example.org/t.mp3\r\n\\\\srv\\share\\x.mp3\r\n");
            Assert.Equal(new[] { @"\\srv\share\x.mp3" }, r);
        }

        [Fact]
        public void Pls_is_ordered_by_entry_number()
        {
            string[] r = Parse(".pls", "[playlist]\r\nFile2=E:\\b.mp3\r\nTitle2=B\r\nFile1=E:\\a.mp3\r\nFile10=E:\\j.mp3\r\nFile3=http://x/y.mp3\r\nNumberOfEntries=4\r\n");
            Assert.Equal(new[] { @"E:\a.mp3", @"E:\b.mp3", @"E:\j.mp3" }, r);
        }

        const string Xspf = "<?xml version=\"1.0\"?><playlist version=\"1\" xmlns=\"http://xspf.org/ns/0/\"><trackList>"
            + "<track><location>file:///Y:/Music/Album%20One/01%20-%20I%27m%20Here.mp3</location><title>I&#39;m</title></track>"
            + "<track><location>file:///Y:/Music/M%C3%BCnchen/b.mp3</location></track>"
            + "<track><location>file://server/share/Dir%20X/c.mp3</location></track>"
            + "<track><location>http://example.org/s.mp3</location></track>"
            + "<track><location>rel/d%20e.ogg</location></track>"
            + "<track><location>file:///Y:/a&amp;b.mp3</location></track>"
            + "</trackList></playlist>";

        [Fact]
        public void Xspf_decodes_file_uris()
        {
            string[] r = Parse(".xspf", Xspf);
            Assert.Equal(new[]
            {
                @"Y:\Music\Album One\01 - I'm Here.mp3",
                @"Y:\Music\München\b.mp3",
                @"\\server\share\Dir X\c.mp3",
                @"D:\Lists\rel\d e.ogg",
                @"Y:\a&b.mp3",
            }, r);
        }

        [Fact]
        public void Wpl_and_zpl_read_media_src()
        {
            string wpl = "<?wpl version=\"1.0\"?><smil><body><seq><media src=\"E:\\a &amp; b.mp3\"/><media tid=\"{1}\" src='..\\x.mp3' /></seq></body></smil>";
            Assert.Equal(new[] { @"E:\a & b.mp3", @"D:\x.mp3" }, Parse(".wpl", wpl));
            Assert.Equal(new[] { @"E:\a & b.mp3", @"D:\x.mp3" }, Parse(".zpl", wpl));
        }

        [Fact]
        public void Asx_is_lenient_with_case_and_malformed_markup()
        {
            string asx = "<ASX version=\"3\"><Entry><REF HREF=\"E:\\a.mp3\"></Entry><entry><ref href=\"http://x/y.mp3\"/></entry>"
                + "<entry><Ref Href='sub\\b.wav'/><unclosed></ASX";
            Assert.Equal(new[] { @"E:\a.mp3", @"D:\Lists\sub\b.wav" }, Parse(".asx", asx));
        }

        [Fact]
        public void Unknown_extension_is_rejected()
        {
            Assert.Throws<NotSupportedException>(() => Parse(".txt", "x"));
        }

        [Fact]
        public void Read_resolves_relative_entries_against_the_playlist_file()
        {
            string dir = Path.Combine(Path.GetTempPath(), "njm-pl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                File.WriteAllText(Path.Combine(dir, "l.m3u"), "a.mp3\n");
                Assert.Equal(new[] { Path.Combine(dir, "a.mp3") }, PlaylistReader.Read(Path.Combine(dir, "l.m3u")).ToArray());
            }
            finally { Directory.Delete(dir, true); }
        }
    }
}
