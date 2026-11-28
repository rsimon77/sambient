using System.Buffers.Binary;
using System.Text;

namespace Sambient.Seq.Import;

/// <summary>One factory pattern read from a firmware image.</summary>
public sealed class AmbientFactoryPattern
{
    /// <summary>Position in the firmware's pattern list (0-based; 8 per bank, so 0 = B1-01).</summary>
    public int Index { get; init; }
    public required AmbientPattern Pattern { get; init; }
    /// <summary>Number of 52-byte step records the compact SQSD actually stored (4 x the longest track length).</summary>
    public int StoredSteps { get; init; }
    public string Name => Pattern.Name;
}

/// <summary>
/// Reader for the factory patterns inside a Sonicware LIVEN Ambient Ø firmware .syx. The firmware is a stream of SysEx messages
/// (<c>F0 00 48 04 00 00 0D 7F</c>, kind 0 = start with the u32 LE total length, kind 1 = data slices of 210 bytes, kind 2 = end),
/// MSB-first 7-bit packed like the pattern exports. The unpacked image contains one "LMTR" container per factory pattern with the same
/// chunks as an export, but with a COMPACT SQSD: only the first 4 x max(track length) step records are stored, the rest of the
/// 4 x 64 array is implied empty. See docs/sonicware-ambient-pattern-format.md. The input is untrusted: nothing is executed, sizes are bounded.
/// </summary>
public static class AmbientFirmware
{
    public const int MaxFirmwareBytes = 8 * 1024 * 1024, MaxPatterns = 256;
    private static readonly byte[] Prefix = [0xF0, 0x00, 0x48, 0x04, 0x00, 0x00, 0x0D];
    private const byte KindStart = 0, KindData = 1;
    private static readonly byte[] EmptyStep = new AmbientStep().Raw;

    /// <summary>Unpacks the firmware's SysEx stream into the raw image.</summary>
    public static byte[] UnpackImage(ReadOnlySpan<byte> file)
    {
        if (file.Length > MaxFirmwareBytes) throw new AmbientFormatException("firmware file too large");
        var msgs = AmbientSyxFraming.SplitMessages(file);
        if (msgs.Count < 3) throw new AmbientFormatException("not an Ambient firmware file (too few SysEx messages)");
        var data = new List<byte>(file.Length / 8 * 7);
        foreach (var m in msgs)
        {
            if (m.Length < 10 || !m.AsSpan(0, Prefix.Length).SequenceEqual(Prefix)) throw new AmbientFormatException("unexpected SysEx header (not a Sonicware Ambient firmware)");
            if (m[8] == KindData) data.AddRange(AmbientSyxFraming.Unpack(m.AsSpan(9, m.Length - 10)));
            else if (m[8] == KindStart && AmbientSyxFraming.Unpack(m.AsSpan(9, m.Length - 10)) is { Length: >= 4 } st
                     && BinaryPrimitives.ReadUInt32LittleEndian(st) > MaxFirmwareBytes) throw new AmbientFormatException("firmware image too large");
        }
        if (data.Count < 1024) throw new AmbientFormatException("firmware image too small");
        return data.ToArray();
    }

    /// <summary>Reads every factory pattern (64 in firmware 1.5.45), optionally only the one named <paramref name="onlyName"/>.</summary>
    public static List<AmbientFactoryPattern> ReadFactoryPatterns(byte[] firmwareSyx, string? onlyName = null)
        => ReadPatternsFromImage(UnpackImage(firmwareSyx), onlyName);

    /// <summary>Same, from the already unpacked image.</summary>
    public static List<AmbientFactoryPattern> ReadPatternsFromImage(byte[] image, string? onlyName = null)
    {
        var list = new List<AmbientFactoryPattern>();
        var starts = FindContainers(image);
        int index = 0;
        for (int k = 0; k < starts.Count && index < MaxPatterns; k++)
        {
            int end = k + 1 < starts.Count ? starts[k + 1] : image.Length;
            var p = DecodeCompact(image.AsSpan(starts[k], end - starts[k]), out int stored);
            if (p == null) continue;
            if (onlyName == null || p.Name.Equals(onlyName, StringComparison.OrdinalIgnoreCase))
                list.Add(new AmbientFactoryPattern { Index = index, Pattern = p, StoredSteps = stored });
            index++;
        }
        return list;
    }

    /// <summary>Offsets of "LMTR" + (len) + 0 + 5 + "SEQN" signatures.</summary>
    private static List<int> FindContainers(byte[] d)
    {
        var res = new List<int>();
        for (int i = 0; i + 24 <= d.Length; i++)
        {
            if (d[i] != 'L' || d[i + 1] != 'M' || d[i + 2] != 'T' || d[i + 3] != 'R') continue;
            uint total = BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(i + 4));
            if (total is < 13000 or > 14000) continue;
            if (BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(i + 8)) != 0 || BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(i + 12)) != 5) continue;
            if (d[i + 16] != 'S' || d[i + 17] != 'E' || d[i + 18] != 'Q' || d[i + 19] != 'N') continue;
            res.Add(i);
        }
        return res;
    }

    /// <summary>Decodes one factory container whose SQSD may be compact; null when it is not a pattern.</summary>
    private static AmbientPattern? DecodeCompact(ReadOnlySpan<byte> c, out int storedSteps)
    {
        storedSteps = 0;
        // header 16 bytes, then chunks SEQN, SQPS, SQPM, SQPR, SQSD (the chunk lengths of SQSD still say "full")
        int o = 16; int sqsd = -1;
        var chunks = new Dictionary<string, (int Off, int Len)>();
        while (o + 8 <= c.Length)
        {
            string tag = Encoding.ASCII.GetString(c.Slice(o, 4));
            long len = BinaryPrimitives.ReadUInt32LittleEndian(c.Slice(o + 4));
            if (len < 8) return null;
            if (tag == "SQSD") { sqsd = o; break; }
            if (o + len > c.Length) return null;
            chunks[tag] = (o, (int)len);
            o += (int)len;
        }
        if (sqsd < 0 || !chunks.TryGetValue("SQPR", out var pr) || pr.Len < 8 + 4 * AmbientTrackBlock.Size) return null;
        int maxLen = 1;
        for (int t = 0; t < 4; t++) maxLen = Math.Max(maxLen, Math.Clamp(c[pr.Off + 8 + 8 + t * AmbientTrackBlock.Size + 2], (byte)1, (byte)64));
        int avail = Math.Max(0, (c.Length - sqsd - 16) / AmbientStep.Size);
        storedSteps = Math.Min(Math.Min(4 * maxLen, 4 * AmbientPattern.Steps), avail);

        // rebuild an export-shaped container: [..SQSD header][u32 4][u32 64][stored steps][empty padding up to 4 x 64]
        var full = new byte[sqsd + 16 + 4 * AmbientPattern.Steps * AmbientStep.Size];
        c[..sqsd].CopyTo(full);
        c.Slice(sqsd, 8).CopyTo(full.AsSpan(sqsd));
        BinaryPrimitives.WriteUInt32LittleEndian(full.AsSpan(sqsd + 4), (uint)(full.Length - sqsd));
        BinaryPrimitives.WriteUInt32LittleEndian(full.AsSpan(4), (uint)full.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(full.AsSpan(sqsd + 8), 4);
        BinaryPrimitives.WriteUInt32LittleEndian(full.AsSpan(sqsd + 12), 64);
        c.Slice(sqsd + 16, storedSteps * AmbientStep.Size).CopyTo(full.AsSpan(sqsd + 16));
        for (int s = storedSteps; s < 4 * AmbientPattern.Steps; s++) EmptyStep.CopyTo(full.AsSpan(sqsd + 16 + s * AmbientStep.Size));
        try { return AmbientSyx.Decode(full); }
        catch (AmbientFormatException) { return null; }
    }
}
