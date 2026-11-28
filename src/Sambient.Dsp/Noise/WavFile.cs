using System.Buffers.Binary;
using System.Text;

namespace Sambient.Dsp.Noise;

/// <summary>Decoded audio of a WAV file: one or two channels as floats (mono -> <see cref="Right"/> is the same array as <see cref="Left"/>).</summary>
public sealed class WavData
{
    public WavData(int sampleRate, int sourceChannels, float[] left, float[] right)
    { SampleRate = sampleRate; SourceChannels = sourceChannels; Left = left; Right = right; }
    public int SampleRate { get; }
    /// <summary>Channel count of the file (only the first two are used).</summary>
    public int SourceChannels { get; }
    public float[] Left { get; }
    public float[] Right { get; }
    public int Frames => Left.Length;
    public bool IsMono => ReferenceEquals(Left, Right);
}

/// <summary>Outcome of a WAV read: the data or a human-readable reason.</summary>
public sealed record WavReadResult(WavData? Data, string? Error)
{
    public bool Ok => Data != null;
}

/// <summary>
/// Robust RIFF/WAVE reader (PCM 8/16/24/32 bit, IEEE float 32/64, WAVE_FORMAT_EXTENSIBLE; 1..8 channels, 1 kHz..384 kHz) and a small
/// writer. Chunks are walked (odd sizes padded, unknown chunks like LIST / bext / smpl skipped); a "data" chunk whose declared size
/// exceeds the file is read as far as the file goes. Never throws for bad input: malformed files give an error message. Size caps keep a
/// hostile or accidental huge file from exhausting memory (<see cref="MaxFileBytes"/>); only the first
/// <see cref="SampleDsp.MaxSeconds"/> seconds are decoded.
/// </summary>
public static class WavFile
{
    /// <summary>Largest file that is read at all (256 MB; a 10 minute 48 kHz stereo 24-bit file is ~170 MB).</summary>
    public const long MaxFileBytes = 256L * 1024 * 1024;

    private const ushort FmtPcm = 1, FmtFloat = 3, FmtExtensible = 0xFFFE;

    public static WavReadResult Read(string path)
    {
        try
        {
            var fi = new FileInfo(path);
            if (!fi.Exists) return Fail("The file does not exist.");
            if (fi.Length > MaxFileBytes) return Fail($"The file is too large ({fi.Length / (1024 * 1024)} MB; the limit is {MaxFileBytes / (1024 * 1024)} MB).");
            return Parse(File.ReadAllBytes(path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            return Fail("Cannot read the file: " + e.Message);
        }
    }

    private static WavReadResult Fail(string m) => new(null, m);

    /// <summary>Parses a complete WAV file held in memory.</summary>
    public static WavReadResult Parse(ReadOnlySpan<byte> b)
    {
        if (b.Length < 12) return Fail("The file is too short to be a WAV file.");
        if (!Tag(b, 0, "RIFF") && !Tag(b, 0, "RF64")) return Fail("Not a WAV file (no RIFF header).");
        if (!Tag(b, 8, "WAVE")) return Fail("Not a WAV file (no WAVE tag).");

        bool haveFmt = false;
        ushort format = 0, channels = 0, bits = 0, blockAlign = 0;
        int rate = 0;
        int dataOff = -1; long dataLen = 0;

        long pos = 12;
        while (pos + 8 <= b.Length)
        {
            uint size = BinaryPrimitives.ReadUInt32LittleEndian(b.Slice((int)pos + 4, 4));
            long body = pos + 8;
            if (Tag(b, (int)pos, "fmt "))
            {
                if (size < 16 || body + 16 > b.Length) return Fail("The fmt chunk is truncated.");
                var f = b.Slice((int)body);
                format = BinaryPrimitives.ReadUInt16LittleEndian(f);
                channels = BinaryPrimitives.ReadUInt16LittleEndian(f.Slice(2));
                rate = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(f.Slice(4)), int.MaxValue);
                blockAlign = BinaryPrimitives.ReadUInt16LittleEndian(f.Slice(12));
                bits = BinaryPrimitives.ReadUInt16LittleEndian(f.Slice(14));
                if (format == FmtExtensible)
                {
                    // cbSize(2) validBits(2) channelMask(4) subFormat GUID (first 2 bytes = the real format tag)
                    if (size < 40 || body + 26 > b.Length) return Fail("The WAVE_FORMAT_EXTENSIBLE header is truncated.");
                    format = BinaryPrimitives.ReadUInt16LittleEndian(f.Slice(24));
                }
                haveFmt = true;
            }
            else if (Tag(b, (int)pos, "data"))
            {
                dataOff = (int)Math.Min(body, int.MaxValue);
                long avail = b.Length - body;
                // 0 / 0xFFFFFFFF (streamed files) or a size beyond the end of file: use what is there
                dataLen = size == 0 || size == 0xFFFFFFFF || size > avail ? avail : size;
                if (haveFmt) break;      // fmt normally precedes data; if not, keep scanning for it
            }
            long next = body + size + (size & 1u);
            if (next <= pos || next > b.Length) break;
            pos = next;
        }

        if (!haveFmt) return Fail("The WAV file has no fmt chunk.");
        if (dataOff < 0) return Fail("The WAV file has no data chunk.");
        if (channels < 1 || channels > 8) return Fail($"Unsupported channel count ({channels}).");
        if (rate < 1000 || rate > 384000) return Fail($"Unsupported sample rate ({rate} Hz).");
        bool isFloat = format == FmtFloat;
        if (format != FmtPcm && !isFloat) return Fail($"Unsupported WAV encoding (format tag {format}); only PCM and float are supported.");
        if (isFloat ? bits is not (32 or 64) : bits is not (8 or 16 or 24 or 32)) return Fail($"Unsupported bit depth ({bits}) for this encoding.");
        int bytesPer = bits / 8;
        int frameBytes = channels * bytesPer;
        if (blockAlign != 0 && blockAlign != frameBytes && blockAlign < frameBytes) return Fail("The fmt chunk is inconsistent (block align).");
        long frames = dataLen / frameBytes;
        if (frames < 1) return Fail("The WAV file contains no audio data.");
        long cap = (long)rate * SampleDsp.MaxSeconds;
        if (frames > cap) frames = cap;                   // only the first 8 s are of any use

        var l = new float[frames];
        var r = channels >= 2 ? new float[frames] : l;
        var d = b.Slice(dataOff);
        for (long i = 0; i < frames; i++)
        {
            int o = (int)(i * frameBytes);
            l[i] = Sample(d, o, bits, isFloat);
            if (channels >= 2) r[i] = Sample(d, o + bytesPer, bits, isFloat);
        }
        return new WavReadResult(new WavData(rate, channels, l, r), null);
    }

    private static float Sample(ReadOnlySpan<byte> d, int o, int bits, bool isFloat)
    {
        float v;
        switch (bits)
        {
            case 8: return (d[o] - 128) * (1f / 128f);
            case 16: return BinaryPrimitives.ReadInt16LittleEndian(d.Slice(o)) * (1f / 32768f);
            case 24:
            {
                int x = d[o] | (d[o + 1] << 8) | (d[o + 2] << 16);
                if ((x & 0x800000) != 0) x |= unchecked((int)0xFF000000);
                return x * (1f / 8388608f);
            }
            case 32:
                if (isFloat) { v = BinaryPrimitives.ReadSingleLittleEndian(d.Slice(o)); return float.IsFinite(v) ? v : 0f; }
                return BinaryPrimitives.ReadInt32LittleEndian(d.Slice(o)) * (1f / 2147483648f);
            default:    // 64-bit float
                double dv = BinaryPrimitives.ReadDoubleLittleEndian(d.Slice(o));
                return double.IsFinite(dv) ? (float)dv : 0f;
        }
    }

    private static bool Tag(ReadOnlySpan<byte> b, int o, string t)
        => o + 4 <= b.Length && b[o] == t[0] && b[o + 1] == t[1] && b[o + 2] == t[2] && b[o + 3] == t[3];

    // ------------------------------------------------------------ writing

    /// <summary>Serialises a slot sample as a stereo WAV: 16-bit PCM (clipped, rounded) or 32-bit float.</summary>
    public static byte[] ToBytes(NoiseSample s, bool float32 = false)
    {
        int frames = Math.Min(s.Left.Length, s.Right.Length);
        int bytesPer = float32 ? 4 : 2;
        int dataLen = frames * 2 * bytesPer;
        var buf = new byte[44 + dataLen + (dataLen & 1)];
        var w = buf.AsSpan();
        Encoding.ASCII.GetBytes("RIFF").CopyTo(w);
        BinaryPrimitives.WriteUInt32LittleEndian(w.Slice(4), (uint)(buf.Length - 8));
        Encoding.ASCII.GetBytes("WAVEfmt ").CopyTo(w.Slice(8));
        BinaryPrimitives.WriteUInt32LittleEndian(w.Slice(16), 16);
        BinaryPrimitives.WriteUInt16LittleEndian(w.Slice(20), float32 ? FmtFloat : FmtPcm);
        BinaryPrimitives.WriteUInt16LittleEndian(w.Slice(22), 2);
        BinaryPrimitives.WriteUInt32LittleEndian(w.Slice(24), (uint)s.SampleRate);
        BinaryPrimitives.WriteUInt32LittleEndian(w.Slice(28), (uint)(s.SampleRate * 2 * bytesPer));
        BinaryPrimitives.WriteUInt16LittleEndian(w.Slice(32), (ushort)(2 * bytesPer));
        BinaryPrimitives.WriteUInt16LittleEndian(w.Slice(34), (ushort)(bytesPer * 8));
        Encoding.ASCII.GetBytes("data").CopyTo(w.Slice(36));
        BinaryPrimitives.WriteUInt32LittleEndian(w.Slice(40), (uint)dataLen);
        int o = 44;
        for (int i = 0; i < frames; i++)
        {
            for (int c = 0; c < 2; c++)
            {
                float v = c == 0 ? s.Left[i] : s.Right[i];
                if (float32) BinaryPrimitives.WriteSingleLittleEndian(w.Slice(o), v);
                else BinaryPrimitives.WriteInt16LittleEndian(w.Slice(o), ToPcm16(v));
                o += bytesPer;
            }
        }
        return buf;
    }

    /// <summary>Writes <see cref="ToBytes"/> to a file. Returns null on success or the error text.</summary>
    public static string? Write(string path, NoiseSample s, bool float32 = false)
    {
        try { File.WriteAllBytes(path, ToBytes(s, float32)); return null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException) { return e.Message; }
    }

    public static short ToPcm16(float v)
    {
        if (float.IsNaN(v)) return 0;
        float x = MathF.Round(Math.Clamp(v, -1f, 1f) * 32767f);
        return (short)x;
    }

    // ------------------------------------------------------------ import

    /// <summary>
    /// Reads a WAV file and builds a slot sample (resample to 32 kHz, first 8 s, optional crossfade / normalise). The result has the
    /// error text instead of a sample when the file is unusable.
    /// </summary>
    public static (NoiseSample? Sample, string? Error) Import(string path, SampleProcessing processing)
    {
        var r = Read(path);
        if (!r.Ok) return (null, r.Error);
        return (SampleDsp.Build(r.Data!.Left, r.Data.Right, r.Data.SampleRate, processing), null);
    }
}
