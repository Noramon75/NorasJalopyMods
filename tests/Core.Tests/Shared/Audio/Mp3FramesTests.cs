using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class Mp3FramesTests
    {

        // MPEG-1 Layer III, 128 kbit/s, 44.1 kHz, stereo: FF FB 90 00, 417 bytes.
        static byte[] V1Frame(int padding = 0)
        {
            var f = new byte[417 + padding];
            f[0] = 0xFF; f[1] = 0xFB; f[2] = (byte)(0x90 | (padding << 1)); f[3] = 0x00;
            return f;
        }

        static byte[] Cat(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

        static byte[] Id3(int size, bool footer = false)
        {
            var t = new byte[10 + size + (footer ? 10 : 0)];
            t[0] = (byte)'I'; t[1] = (byte)'D'; t[2] = (byte)'3'; t[3] = 4;
            t[5] = (byte)(footer ? 0x10 : 0);
            t[6] = (byte)((size >> 21) & 0x7F); t[7] = (byte)((size >> 14) & 0x7F);
            t[8] = (byte)((size >> 7) & 0x7F); t[9] = (byte)(size & 0x7F);
            return t;
        }

        [Fact]
        public void Id3_length_is_zero_without_a_tag()
        {
            Assert.Equal(0, Mp3Frames.Id3Length(V1Frame()));
            Assert.Equal(0, Mp3Frames.Id3Length(new byte[5]));
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(127, 137)]
        [InlineData(128, 138)]
        [InlineData(300, 310)]
        public void Id3_length_reads_the_synchsafe_size(int size, int total)
        {
            Assert.Equal(total, Mp3Frames.Id3Length(Id3(size)));
        }

        [Fact]
        public void Id3_length_counts_the_footer()
        {
            Assert.Equal(10 + 50 + 10, Mp3Frames.Id3Length(Id3(50, true)));
        }

        [Fact]
        public void Parses_mpeg1_layer3_128k_44100_stereo()
        {
            Mp3Header h;
            Assert.True(Mp3Frames.TryParse(V1Frame(), 0, out h));
            Assert.Equal(1, h.Version);
            Assert.Equal(44100, h.SampleRate);
            Assert.Equal(2, h.Channels);
            Assert.Equal(128000, h.Bitrate);
            Assert.Equal(417, h.FrameLength);
            Assert.Equal(1152, h.SamplesPerFrame);
        }

        [Fact]
        public void Padding_adds_one_byte()
        {
            Mp3Header h;
            Assert.True(Mp3Frames.TryParse(V1Frame(1), 0, out h));
            Assert.Equal(418, h.FrameLength);
        }

        [Fact]
        public void Parses_mpeg2_at_22050_hz()
        {
            // FF F3: MPEG-2, Layer III; bitrate index 8 = 64 kbit/s, rate index 0 = 22050 Hz.
            Mp3Header h;
            Assert.True(Mp3Frames.TryParse(new byte[] { 0xFF, 0xF3, 0x80, 0x00 }, 0, out h));
            Assert.Equal(2, h.Version);
            Assert.Equal(22050, h.SampleRate);
            Assert.Equal(64000, h.Bitrate);
            Assert.Equal(576, h.SamplesPerFrame);
            Assert.Equal(72 * 64000 / 22050, h.FrameLength);
        }

        [Fact]
        public void Parses_mpeg25_at_11025_hz()
        {
            Mp3Header h;
            Assert.True(Mp3Frames.TryParse(new byte[] { 0xFF, 0xE3, 0x80, 0x00 }, 0, out h));
            Assert.Equal(25, h.Version);
            Assert.Equal(11025, h.SampleRate);
        }

        [Fact]
        public void Mono_mode_gives_one_channel()
        {
            Mp3Header h;
            Assert.True(Mp3Frames.TryParse(new byte[] { 0xFF, 0xFB, 0x90, 0xC0 }, 0, out h));
            Assert.Equal(1, h.Channels);
        }

        [Theory]
        [InlineData(new byte[] { 0xFF, 0xFD, 0x90, 0x00 })]  // Layer II
        [InlineData(new byte[] { 0xFF, 0xFF, 0x90, 0x00 })]  // Layer I
        [InlineData(new byte[] { 0xFF, 0xFB, 0xF0, 0x00 })]  // bitrate index 15
        [InlineData(new byte[] { 0xFF, 0xFB, 0x00, 0x00 })]  // free format
        [InlineData(new byte[] { 0xFF, 0xFB, 0x9C, 0x00 })]  // reserved sample rate
        [InlineData(new byte[] { 0xFF, 0xEB, 0x90, 0x00 })]  // reserved version
        [InlineData(new byte[] { 0xFE, 0xFB, 0x90, 0x00 })]  // no sync
        [InlineData(new byte[] { 0xFF, 0xDB, 0x90, 0x00 })]  // sync bits incomplete
        public void Rejects_what_is_not_a_layer3_header(byte[] bytes)
        {
            Mp3Header h;
            Assert.False(Mp3Frames.TryParse(bytes, 0, out h));
        }

        [Fact]
        public void Rejects_offsets_outside_the_data()
        {
            Mp3Header h;
            var data = V1Frame();
            Assert.False(Mp3Frames.TryParse(data, -1, out h));
            Assert.False(Mp3Frames.TryParse(data, data.Length - 3, out h));
        }

        [Fact]
        public void Finds_the_first_frame_directly_at_the_start()
        {
            Mp3Header h;
            Assert.Equal(0, Mp3Frames.FindFirst(Cat(V1Frame(), V1Frame()), out h));
            Assert.Equal(44100, h.SampleRate);
        }

        [Fact]
        public void Finds_the_first_frame_after_the_id3_tag()
        {
            Mp3Header h;
            var tag = Id3(200);
            Assert.Equal(tag.Length, Mp3Frames.FindFirst(Cat(tag, V1Frame(), V1Frame()), out h));
        }

        [Fact]
        public void Skips_a_false_sync_that_is_not_followed_by_a_second_frame()
        {
            Mp3Header h;
            var junk = new byte[] { 0x00, 0x11, 0xFF, 0xFB, 0x90, 0x00, 0x22, 0x33 };
            var junk2 = new byte[600];
            int expected = junk.Length + junk2.Length;
            Assert.Equal(expected, Mp3Frames.FindFirst(Cat(junk, junk2, V1Frame(), V1Frame()), out h));
        }

        [Fact]
        public void Second_frame_must_match_version_rate_and_channels()
        {
            Mp3Header h;
            var mono = V1Frame();
            mono[3] = 0xC0;
            Assert.Equal(-1, Mp3Frames.FindFirst(Cat(V1Frame(), mono, new byte[300]), out h));
        }

        [Fact]
        public void Returns_minus_one_without_any_frame()
        {
            Mp3Header h;
            Assert.Equal(-1, Mp3Frames.FindFirst(new byte[2000], out h));
            Assert.Equal(0, h.FrameLength);
        }

        [Fact]
        public void Accepts_a_single_last_frame_that_ends_the_file()
        {
            Mp3Header h;
            Assert.Equal(0, Mp3Frames.FindFirst(V1Frame(), out h));
        }
    }
}
