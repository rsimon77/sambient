using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;

namespace Sambient.Dsp.Flux;

/// <summary>One raw source of a FLUXY pack: mono int16 PCM plus the metadata the analyzer needs.</summary>
public sealed record FluxPackEntry(string Id, string Name, float RootMidi, int SampleRate, short[] Pcm);

/// <summary>
/// The <c>factory.bin</c> container (design section 6, "Storage format"), version 1, all integers little-endian:
/// <code>
///   char[4] "SFLX"   u16 version (1)   u16 count
///   per source:
///     u8 idLen, ascii id           ("F:BOW1")
///     u8 nameLen, ascii name       (at most 8 characters, uppercase)
///     f32 rootMidi                 (fractional MIDI pitch at which the data plays back unchanged; 60 for unpitched sources)
///     u8 flags                     (reserved, 0)
///     u32 sampleRate
///     u32 frames
///     i16[frames] mono PCM
/// </code>
/// Slice tables, loops, gains and mips are NOT stored: <see cref="FluxAnalyzer"/> rebuilds them in about 60 ms per source and is
/// deterministic, so analyzer improvements need no re-pack. Sources are matched to bank slots by id, never by position.
/// </summary>
public static class FluxPackFormat
{
    /// <summary>File magic.</summary>
    public const string Magic = "SFLX";
    /// <summary>Format version written and accepted.</summary>
    public const int Version = 1;

    /// <summary>Serialises <paramref name="entries"/>; the output is a pure function of the input (byte-reproducible).</summary>
    public static byte[] Write(IReadOnlyList<FluxPackEntry> entries)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true);
        w.Write(Encoding.ASCII.GetBytes(Magic));
        w.Write((ushort)Version);
        w.Write((ushort)entries.Count);
        foreach (var e in entries)
        {
            WriteString(w, e.Id);
            WriteString(w, e.Name);
            w.Write(e.RootMidi);
            w.Write((byte)0);
            w.Write((uint)e.SampleRate);
            w.Write((uint)e.Pcm.Length);
            foreach (short s in e.Pcm) w.Write(s);
        }
        w.Flush();
        return ms.ToArray();
    }

    private static void WriteString(BinaryWriter w, string s)
    {
        var b = Encoding.ASCII.GetBytes(s);
        if (b.Length > 255) throw new ArgumentException("string too long");
        w.Write((byte)b.Length); w.Write(b);
    }

    /// <summary>Parses a pack. Returns null and a message in <paramref name="error"/> when it is not a readable version-1 pack.</summary>
    public static List<FluxPackEntry>? Read(ReadOnlySpan<byte> b, out string? error)
    {
        error = null;
        int p;
        try
        {
            if (b.Length < 8 || Encoding.ASCII.GetString(b[..4]) != Magic) { error = "not a FLUXY pack"; return null; }
            int version = BinaryPrimitives.ReadUInt16LittleEndian(b[4..]);
            if (version != Version) { error = "unsupported FLUXY pack version " + version; return null; }
            int count = BinaryPrimitives.ReadUInt16LittleEndian(b[6..]);
            p = 8;
            var list = new List<FluxPackEntry>(count);
            for (int i = 0; i < count; i++)
            {
                string id = ReadString(b, ref p), name = ReadString(b, ref p);
                float root = BinaryPrimitives.ReadSingleLittleEndian(b[p..]); p += 4;
                p += 1;   // flags
                int sr = (int)BinaryPrimitives.ReadUInt32LittleEndian(b[p..]); p += 4;
                int frames = (int)BinaryPrimitives.ReadUInt32LittleEndian(b[p..]); p += 4;
                if (frames < 0 || frames > 8 * 192000 || p + 2L * frames > b.Length) { error = "truncated FLUXY pack"; return null; }
                var pcm = new short[frames];
                MemoryMarshal.Cast<byte, short>(b.Slice(p, frames * 2)).CopyTo(pcm);
                if (!BitConverter.IsLittleEndian) for (int k = 0; k < frames; k++) pcm[k] = BinaryPrimitives.ReverseEndianness(pcm[k]);
                p += frames * 2;
                list.Add(new FluxPackEntry(id, name, root, sr, pcm));
            }
            return list;
        }
        catch (ArgumentOutOfRangeException) { error = "truncated FLUXY pack"; return null; }
    }

    private static string ReadString(ReadOnlySpan<byte> b, ref int p)
    {
        int n = b[p++];
        string s = Encoding.ASCII.GetString(b.Slice(p, n));
        p += n;
        return s;
    }

    /// <summary>Converts int16 PCM to float samples (divide by 32768).</summary>
    public static float[] ToFloat(short[] pcm)
    {
        var f = new float[pcm.Length];
        for (int i = 0; i < f.Length; i++) f[i] = pcm[i] / 32768f;
        return f;
    }
}
