using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace NorasJalopyMods.Core.Tests
{
    public class RadioSourceTests : IDisposable
    {
        readonly string dir = Path.Combine(Path.GetTempPath(), "njm-radio-" + Guid.NewGuid().ToString("N"));

        public RadioSourceTests() { Directory.CreateDirectory(dir); }
        public void Dispose() { Directory.Delete(dir, true); }

        string Touch(string rel)
        {
            string p = Path.Combine(dir, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllText(p, "x");
            return p;
        }

        [Fact]
        public void Folder_scan_includes_subfolders_sorted_case_insensitively_and_counts_unsupported()
        {
            string b = Touch("b.mp3"), a = Touch("A.OGG"), c = Touch("sub/c.wav"), d = Touch("sub/deep/d.mp3");
            Touch("e.flac"); Touch("sub/f.mpc"); Touch("sub/g.MPC"); Touch("readme");
            RadioSource.Result r = new RadioSource().Build(dir);
            Assert.Equal(new[] { a, b, c, d }, r.Tracks.ToArray());
            Assert.Equal(8, r.Total);
            Assert.Equal(4, r.UnsupportedTotal);
            Assert.Equal("(no extension) 1, .flac 1, .mpc 2", r.UnsupportedText);
            Assert.Equal(0, r.Missing);
        }

        [Fact]
        public void Empty_folder_gives_an_empty_result()
        {
            RadioSource.Result r = new RadioSource().Build(dir);
            Assert.Empty(r.Tracks);
            Assert.Equal(0, r.Total);
            Assert.Equal("", r.UnsupportedText);
        }

        [Fact]
        public void Playlist_keeps_order_and_duplicates_and_counts_missing_and_unsupported()
        {
            string a = Touch("a.mp3"), b = Touch("b.ogg");
            string list = Path.Combine(dir, "l.m3u");
            File.WriteAllText(list, "b.ogg\na.mp3\nmissing.mp3\nx.flac\nhttp://h/s.mp3\nb.ogg\n");
            RadioSource.Result r = new RadioSource().Build(list);
            Assert.Equal(new[] { b, a, b }, r.Tracks.ToArray());
            Assert.Equal(5, r.Total);
            Assert.Equal(1, r.Missing);
            Assert.Equal(".flac 1", r.UnsupportedText);
        }

        [Fact]
        public void Existence_is_checked_once_per_playable_entry()
        {
            var asked = new List<string>();
            var src = new RadioSource(p => { asked.Add(p); return true; });
            RadioSource.Result r = src.FromEntries(new[] { @"E:\a.mp3", @"E:\b.flac", @"E:\a.mp3" });
            Assert.Equal(new[] { @"E:\a.mp3", @"E:\a.mp3" }, asked.ToArray());
            Assert.Equal(2, r.Tracks.Count);
        }

        [Fact]
        public void Missing_source_throws()
        {
            Assert.Throws<FileNotFoundException>(() => new RadioSource().Build(Path.Combine(dir, "nope.m3u")));
        }

        [Fact]
        public void Write_creates_the_list_the_game_parses()
        {
            string a = Touch("a.mp3");
            RadioSource.Result r = new RadioSource().Build(dir);
            RadioSource.Write(dir, r);
            Assert.Equal(new[] { a }, RadioList.Parse(File.ReadAllLines(Path.Combine(dir, RadioList.FileName), Encoding.UTF8)).ToArray());
        }
    }
}
