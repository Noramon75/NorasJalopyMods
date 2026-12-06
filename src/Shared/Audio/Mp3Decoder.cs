using System;
using System.Runtime.InteropServices;

namespace NorasJalopyMods
{
    // Decodes MP3 to 16-bit PCM with Windows' own MP3 codec through the Audio Compression Manager
    // (msacm32.dll; the codec is l3codecp.acm, part of Windows' media features). Unity 4.5's
    // Windows player cannot load MP3 at runtime ("Streaming of 'mp3' on this platform is not
    // supported"), so the radio decodes it here. The app uses Available to block the mod when the
    // codec is missing (Windows N editions without the Media Feature Pack).
    // Thread-safe as far as each call opens its own ACM stream; Decode is meant for a worker thread.
    internal static class Mp3Decoder
    {
        const int MmSysErrNoError = 0;
        const int AcmStreamOpenQuery = 0x1;
        const int AcmStreamOpenNonRealtime = 0x4;
        const int AcmStreamSizeSource = 0x0;
        const int AcmConvertBlockAlign = 0x4;
        const int AcmConvertStart = 0x10;
        const int AcmConvertEnd = 0x20;
        const int SourceChunk = 64 * 1024;

        [DllImport("msacm32.dll")] static extern int acmStreamOpen(out IntPtr stream, IntPtr driver, IntPtr source, IntPtr destination, IntPtr filter, IntPtr callback, IntPtr instance, int flags);
        [DllImport("msacm32.dll")] static extern int acmStreamSize(IntPtr stream, int input, out int output, int flags);
        [DllImport("msacm32.dll")] static extern int acmStreamPrepareHeader(IntPtr stream, IntPtr header, int flags);
        [DllImport("msacm32.dll")] static extern int acmStreamUnprepareHeader(IntPtr stream, IntPtr header, int flags);
        [DllImport("msacm32.dll")] static extern int acmStreamConvert(IntPtr stream, IntPtr header, int flags);
        [DllImport("msacm32.dll")] static extern int acmStreamClose(IntPtr stream, int flags);

        // Whether Windows can decode MP3 here: asks ACM for a stream from a common MP3 format
        // (44.1 kHz stereo, 128 kbit/s) to PCM without opening it. reason says why not.
        public static bool Available(out string reason)
        {
            reason = null;
            IntPtr source = IntPtr.Zero, destination = IntPtr.Zero;
            try
            {
                var header = new Mp3Header { Version = 1, SampleRate = 44100, Channels = 2, Bitrate = 128000, FrameLength = 417, SamplesPerFrame = 1152 };
                source = Mp3Format(header);
                destination = PcmFormat(header.SampleRate, header.Channels);
                IntPtr stream;
                int result = acmStreamOpen(out stream, IntPtr.Zero, source, destination, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, AcmStreamOpenQuery | AcmStreamOpenNonRealtime);
                if (result != MmSysErrNoError) { reason = "Windows has no MP3 decoder (ACM error " + result + ")"; return false; }
                return true;
            }
            catch (Exception e) { reason = "Windows' audio codecs could not be asked: " + e.Message; return false; }
            finally { Free(source); Free(destination); }
        }

        // The whole file as interleaved 16-bit samples; channels and rate describe them. Null and
        // error when the data is no MP3 or the codec refuses it.
        public static short[] Decode(byte[] data, out int channels, out int rate, out string error)
        {
            channels = 0; rate = 0; error = null;
            Mp3Header header;
            int first = Mp3Frames.FindFirst(data, out header);
            if (first < 0) { error = "no MPEG Layer III frame found"; return null; }
            channels = header.Channels;
            rate = header.SampleRate;
            IntPtr source = IntPtr.Zero, destination = IntPtr.Zero, stream = IntPtr.Zero, ash = IntPtr.Zero, src = IntPtr.Zero, dst = IntPtr.Zero;
            bool prepared = false;
            try
            {
                source = Mp3Format(header);
                destination = PcmFormat(header.SampleRate, header.Channels);
                int result = acmStreamOpen(out stream, IntPtr.Zero, source, destination, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, AcmStreamOpenNonRealtime);
                if (result != MmSysErrNoError) { stream = IntPtr.Zero; error = "the MP3 codec refuses " + rate + " Hz, " + channels + " channels (ACM error " + result + ")"; return null; }
                int dstSize;
                result = acmStreamSize(stream, SourceChunk, out dstSize, AcmStreamSizeSource);
                if (result != MmSysErrNoError || dstSize <= 0) { error = "ACM stream size failed (" + result + ")"; return null; }
                src = Marshal.AllocHGlobal(SourceChunk);
                dst = Marshal.AllocHGlobal(dstSize);
                ash = StreamHeader(src, SourceChunk, dst, dstSize);
                result = acmStreamPrepareHeader(stream, ash, 0);
                if (result != MmSysErrNoError) { error = "ACM prepare failed (" + result + ")"; return null; }
                prepared = true;

                // Room for the expected samples (duration by the first frame's bit rate, plus a margin
                // for variable bit rates); grows when that is too little.
                long expected = (long)(data.Length - first) * 8L * rate / Math.Max(8000, header.Bitrate) * channels;
                var pcm = new short[(int)Math.Min(int.MaxValue / 2, expected + expected / 4 + 65536)];
                int count = 0, position = first, filled = 0;
                var chunk = new byte[SourceChunk];
                bool started = false;
                while (true)
                {
                    int take = Math.Min(SourceChunk - filled, data.Length - position);
                    if (take > 0) { Buffer.BlockCopy(data, position, chunk, filled, take); position += take; filled += take; }
                    bool last = position >= data.Length;
                    Marshal.Copy(chunk, 0, src, filled);
                    SetSourceLength(ash, filled);
                    int flags = last ? AcmConvertEnd : AcmConvertBlockAlign;
                    if (!started) { flags |= AcmConvertStart; started = true; }
                    result = acmStreamConvert(stream, ash, flags);
                    if (result != MmSysErrNoError) { error = "ACM convert failed (" + result + ") at byte " + position; break; }
                    int used = SourceUsed(ash), produced = DestinationUsed(ash) / 2;
                    if (produced > 0)
                    {
                        if (count + produced > pcm.Length) { Array.Resize(ref pcm, Math.Max(pcm.Length * 3 / 2, count + produced)); }
                        Marshal.Copy(dst, pcm, count, produced);
                        count += produced;
                    }
                    if (used > 0 && used < filled) { Buffer.BlockCopy(chunk, used, chunk, 0, filled - used); }
                    filled = used >= filled ? 0 : filled - used;
                    // Done when the input is used up; also stop when the codec takes nothing more
                    // (broken data at the end), keeping what was decoded.
                    if (last && (filled == 0 || (used == 0 && produced == 0))) { break; }
                    if (!last && used == 0 && produced == 0 && filled == SourceChunk) { error = "the MP3 codec stopped at byte " + position; break; }
                }
                if (count == 0) { error = error ?? "the MP3 codec gave no samples"; return null; }
                Array.Resize(ref pcm, count);
                return pcm;
            }
            catch (Exception e) { error = "MP3 decoding failed: " + e.Message; return null; }
            finally
            {
                if (prepared) { SetSourceLength(ash, SourceChunk); acmStreamUnprepareHeader(stream, ash, 0); }
                if (stream != IntPtr.Zero) { acmStreamClose(stream, 0); }
                Free(source); Free(destination); Free(ash); Free(src); Free(dst);
            }
        }

        // MPEGLAYER3WAVEFORMAT: WAVEFORMATEX (18 bytes, packed) plus wID, fdwFlags, nBlockSize,
        // nFramesPerBlock, nCodecDelay (30 bytes in all).
        static IntPtr Mp3Format(Mp3Header h)
        {
            IntPtr p = Marshal.AllocHGlobal(30);
            WaveFormat(p, 0x55, h.Channels, h.SampleRate, h.Bitrate / 8, 1, 0, 12);
            Marshal.WriteInt16(p, 18, 1);                        // MPEGLAYER3_ID_MPEG
            Marshal.WriteInt32(p, 20, 0);                        // MPEGLAYER3_FLAG_PADDING_ISO
            Marshal.WriteInt16(p, 24, (short)h.FrameLength);     // nBlockSize
            Marshal.WriteInt16(p, 26, 1);                        // nFramesPerBlock
            Marshal.WriteInt16(p, 28, 0);                        // nCodecDelay
            return p;
        }

        static IntPtr PcmFormat(int rate, int channels)
        {
            IntPtr p = Marshal.AllocHGlobal(18);
            WaveFormat(p, 1, channels, rate, rate * channels * 2, channels * 2, 16, 0);
            return p;
        }

        static void WaveFormat(IntPtr p, int tag, int channels, int rate, int bytesPerSecond, int blockAlign, int bits, int extra)
        {
            Marshal.WriteInt16(p, 0, (short)tag);
            Marshal.WriteInt16(p, 2, (short)channels);
            Marshal.WriteInt32(p, 4, rate);
            Marshal.WriteInt32(p, 8, bytesPerSecond);
            Marshal.WriteInt16(p, 12, (short)blockAlign);
            Marshal.WriteInt16(p, 14, (short)bits);
            Marshal.WriteInt16(p, 16, (short)extra);
        }

        // ACMSTREAMHEADER, laid out for the process: DWORD_PTR and pointers are 8 bytes in 64 bit
        // (the game's player) and 4 in 32 bit; dwReservedDriver has 15 DWORDs in 64 bit, 10 in 32 bit.
        static int P => IntPtr.Size;
        static int OffSrc => 8 + P;                 // after cbStruct, fdwStatus, dwUser
        static int OffSrcLength => OffSrc + P;
        static int OffSrcUsed => OffSrcLength + 4;
        static int OffDst => OffSrcUsed + 4 + P;    // after dwSrcUser
        static int OffDstLength => OffDst + P;
        static int OffDstUsed => OffDstLength + 4;
        static int Size => Align(OffDstUsed + 4 + P + 4 * (P == 8 ? 15 : 10));

        static int Align(int n) { return (n + P - 1) / P * P; }

        static IntPtr StreamHeader(IntPtr src, int srcLength, IntPtr dst, int dstLength)
        {
            IntPtr h = Marshal.AllocHGlobal(Size);
            for (int i = 0; i < Size; i++) { Marshal.WriteByte(h, i, 0); }
            Marshal.WriteInt32(h, 0, Size);
            Marshal.WriteIntPtr(h, OffSrc, src);
            Marshal.WriteInt32(h, OffSrcLength, srcLength);
            Marshal.WriteIntPtr(h, OffDst, dst);
            Marshal.WriteInt32(h, OffDstLength, dstLength);
            return h;
        }

        static void SetSourceLength(IntPtr h, int length) { Marshal.WriteInt32(h, OffSrcLength, length); }
        static int SourceUsed(IntPtr h) { return Marshal.ReadInt32(h, OffSrcUsed); }
        static int DestinationUsed(IntPtr h) { return Marshal.ReadInt32(h, OffDstUsed); }

        static void Free(IntPtr p)
        {
            if (p != IntPtr.Zero) { Marshal.FreeHGlobal(p); }
        }
    }
}
