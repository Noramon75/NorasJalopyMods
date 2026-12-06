using System;

namespace NorasJalopyMods
{
    // MPEG audio frame headers, as far as Mp3Decoder needs them: where the first Layer III frame
    // starts (after an ID3v2 tag) and its sample rate, channels and bit rate, which describe the
    // stream to Windows' MP3 codec. Pure, so the tests check it without Windows.
    internal struct Mp3Header
    {
        public int Version;      // 1 (MPEG-1), 2 (MPEG-2), 25 (MPEG-2.5)
        public int SampleRate;
        public int Channels;
        public int Bitrate;      // bits per second
        public int FrameLength;  // bytes, header included
        public int SamplesPerFrame;
    }

    internal static class Mp3Frames
    {
        static readonly int[] RatesV1 = { 44100, 48000, 32000 };
        static readonly int[] BitratesV1L3 = { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 0 };
        static readonly int[] BitratesV2L3 = { 0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160, 0 };

        // Length of an ID3v2 tag at the start (header, body, optional footer), or 0.
        public static int Id3Length(byte[] data)
        {
            if (data.Length < 10 || data[0] != 'I' || data[1] != 'D' || data[2] != '3') { return 0; }
            // The size is "synchsafe": four bytes of seven bits each.
            int size = (data[6] & 0x7F) << 21 | (data[7] & 0x7F) << 14 | (data[8] & 0x7F) << 7 | (data[9] & 0x7F);
            bool footer = (data[5] & 0x10) != 0;
            return 10 + size + (footer ? 10 : 0);
        }

        // Reads a Layer III frame header at offset; false when the four bytes are none (no sync,
        // another layer, free format, reserved values).
        public static bool TryParse(byte[] data, int offset, out Mp3Header header)
        {
            header = new Mp3Header();
            if (offset < 0 || offset + 4 > data.Length) { return false; }
            if (data[offset] != 0xFF || (data[offset + 1] & 0xE0) != 0xE0) { return false; }
            int versionBits = (data[offset + 1] >> 3) & 3;  // 0: 2.5, 1: reserved, 2: 2, 3: 1
            int layerBits = (data[offset + 1] >> 1) & 3;    // 1: Layer III
            int bitrateIndex = (data[offset + 2] >> 4) & 15;
            int rateIndex = (data[offset + 2] >> 2) & 3;
            int padding = (data[offset + 2] >> 1) & 1;
            int mode = (data[offset + 3] >> 6) & 3;         // 3: mono
            if (versionBits == 1 || layerBits != 1 || bitrateIndex == 0 || bitrateIndex == 15 || rateIndex == 3) { return false; }
            header.Version = versionBits == 3 ? 1 : versionBits == 2 ? 2 : 25;
            int baseRate = RatesV1[rateIndex];
            header.SampleRate = header.Version == 1 ? baseRate : header.Version == 2 ? baseRate / 2 : baseRate / 4;
            header.Bitrate = (header.Version == 1 ? BitratesV1L3[bitrateIndex] : BitratesV2L3[bitrateIndex]) * 1000;
            header.Channels = mode == 3 ? 1 : 2;
            header.SamplesPerFrame = header.Version == 1 ? 1152 : 576;
            header.FrameLength = (header.SamplesPerFrame / 8) * header.Bitrate / header.SampleRate + padding;
            return header.FrameLength > 4;
        }

        // The first frame after the ID3v2 tag that is followed by a second valid frame of the same
        // version, rate and channels (a single match can be a false sync inside the data). -1 when
        // none is found in the first 64 KB after the tag.
        public static int FindFirst(byte[] data, out Mp3Header header)
        {
            int start = Id3Length(data);
            int limit = Math.Min(data.Length - 4, start + 65536);
            for (int i = start; i < limit; i++)
            {
                if (!TryParse(data, i, out header)) { continue; }
                Mp3Header next;
                int j = i + header.FrameLength;
                if (j + 4 > data.Length && i + header.FrameLength <= data.Length) { return i; }
                if (TryParse(data, j, out next) && next.Version == header.Version && next.SampleRate == header.SampleRate && next.Channels == header.Channels) { return i; }
            }
            header = new Mp3Header();
            return -1;
        }
    }
}
