using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Sambient.Seq.Import;

/// <summary>The input is not a readable Ambient pattern export.</summary>
public sealed class AmbientFormatException(string message) : Exception(message);

/// <summary>One file / zip entry of an import: a decoded pattern or the reason it could not be read.</summary>
public sealed class AmbientFileResult
{
    public string Source { get; init; } = "";
    public AmbientParsed? Parsed { get; init; }
    public string? Error { get; init; }
    /// <summary>Set instead of <see cref="Parsed"/> for a native <c>.sambientpack</c> file (many palettes).</summary>
    public PresetPack? Pack { get; init; }
}

/// <summary>
/// Reader / writer for LIVEN Ambient pattern-palette exports (.syx). <see cref="Parse"/> validates the SysEx framing, the
/// declared length, the chunk layout and the CRC32, then decodes into an <see cref="AmbientPattern"/>; <see cref="AmbientConverter"/>
/// turns that into a Sambient palette. The format was reverse-engineered from sample exports (see docs/ambient-pattern-format.md).
/// All input is untrusted: nothing is executed and every size is bounded.
/// </summary>
public static class AmbientSyx
{
    public const int PatternBytes = 13632;
    public const int MaxFileBytes = 8 * 1024 * 1024;
    public const int MaxZipEntries = 512, MaxZipEntryBytes = 1 << 20, MaxZipTotalBytes = 32 << 20;

    private const int SqpmPayload = 8 + 4 * AmbientLayerBlock.Size, SqprPayload = 8 + 4 * AmbientTrackBlock.Size,
        SqsdPayload = 8 + AmbientPattern.Tracks * AmbientPattern.Steps * AmbientStep.Size;

    // ------------------------------------------------------------------ parse

    /// <summary>Decodes one export. Throws <see cref="AmbientFormatException"/> when the data cannot be a pattern at all.</summary>
    public static AmbientParsed Parse(ReadOnlySpan<byte> file)
    {
        var msgs = AmbientSyxFraming.SplitMessages(file);
        if (msgs.Count < 3) throw new AmbientFormatException("not an Ambient pattern export (too few SysEx messages)");
        var warnings = new List<string>();
        byte[]? start = null, end = null;
        var data = new List<byte>(PatternBytes);
        foreach (var m in msgs)
        {
            if (m.Length < 10 || !m.AsSpan(0, 8).SequenceEqual(AmbientSyxFraming.Header)) throw new AmbientFormatException("unexpected SysEx header (not a Ambient Ø export)");
            var payload = m.AsSpan(9, m.Length - 10);
            switch (m[8])
            {
                case AmbientSyxFraming.KindStart: start ??= AmbientSyxFraming.Unpack(payload); break;
                case AmbientSyxFraming.KindData:
                    data.AddRange(AmbientSyxFraming.Unpack(payload));
                    if (data.Count > AmbientSyxFraming.MaxDataBytes) throw new AmbientFormatException("pattern data too large");
                    break;
                case AmbientSyxFraming.KindEnd: end ??= AmbientSyxFraming.Unpack(payload); break;
                default: warnings.Add($"unknown SysEx message kind {m[8]} skipped"); break;
            }
        }
        if (start == null || start.Length < 8) throw new AmbientFormatException("missing start message");
        uint declared = BinaryPrimitives.ReadUInt32LittleEndian(start.AsSpan(4));
        var bytes = data.ToArray();
        if (declared != bytes.Length) warnings.Add($"declared length {declared} differs from the received {bytes.Length} bytes");

        AmbientChecksum cs;
        if (end == null || end.Length < 4) { cs = AmbientChecksum.Missing; warnings.Add("checksum message missing"); }
        else if (BinaryPrimitives.ReadUInt32LittleEndian(end) == AmbientSyxFraming.Crc32(bytes)) cs = AmbientChecksum.Valid;
        else { cs = AmbientChecksum.Mismatch; warnings.Add("checksum (CRC32) mismatch: the data may be damaged"); }

        var pattern = Decode(bytes, warnings);
        var r = new AmbientParsed { Pattern = pattern, Checksum = cs };
        r.Warnings.AddRange(warnings);
        return r;
    }

    private static uint U32(byte[] d, int o) => BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(o));

    /// <summary>Decodes the unpacked container (LMTR + SEQN/SQPS/SQPM/SQPR/SQSD chunks).</summary>
    public static AmbientPattern Decode(byte[] d, List<string>? warnings = null)
    {
        warnings ??= [];
        if (d.Length < 16 || d[0] != 'L' || d[1] != 'M' || d[2] != 'T' || d[3] != 'R') throw new AmbientFormatException("missing LMTR container");
        uint total = U32(d, 4);
        if (total > d.Length || total < 16) { warnings.Add("container length does not match the data"); total = (uint)d.Length; }
        var chunks = new Dictionary<string, (int Off, int Len)>();
        int o = 16;
        while (o + 8 <= total)
        {
            long len = U32(d, o + 4);
            if (len < 8 || o + len > total) { warnings.Add("chunk with invalid length ignored"); break; }
            chunks[Encoding.ASCII.GetString(d, o, 4)] = (o + 8, (int)len - 8);
            o += (int)len;
        }
        (int Off, int Len) Need(string tag, int min)
        {
            if (!chunks.TryGetValue(tag, out var c)) throw new AmbientFormatException($"missing {tag} chunk");
            if (c.Len < min) throw new AmbientFormatException($"{tag} chunk too short ({c.Len} < {min})");
            return c;
        }
        var p = new AmbientPattern();

        var seqn = Need("SEQN", 8);
        int nl = (int)Math.Min(U32(d, seqn.Off + 4), (uint)Math.Max(0, seqn.Len - 8));
        var sb = new StringBuilder();
        foreach (byte b in d.AsSpan(seqn.Off + 8, nl)) { if (b == 0) break; sb.Append(b is >= 0x20 and < 0x7F ? (char)b : '?'); }
        p.Name = sb.Length == 0 ? "INIT" : sb.ToString();

        var ps = Need("SQPS", AmbientSettingsBlock.Size);
        p.Settings = new AmbientSettingsBlock(d.AsSpan(ps.Off, AmbientSettingsBlock.Size).ToArray());

        var pm = Need("SQPM", SqpmPayload);
        for (int l = 0; l < 4; l++) p.Layers[l] = new AmbientLayerBlock(d.AsSpan(pm.Off + 8 + l * AmbientLayerBlock.Size, AmbientLayerBlock.Size).ToArray());

        var pr = Need("SQPR", SqprPayload);
        for (int l = 0; l < 4; l++) p.TrackBlocks[l] = new AmbientTrackBlock(d.AsSpan(pr.Off + 8 + l * AmbientTrackBlock.Size, AmbientTrackBlock.Size).ToArray());

        var sd = Need("SQSD", SqsdPayload);
        // the step records are STEP-MAJOR: record (step * 4 + track), i.e. the 4 tracks of one step are adjacent
        for (int t = 0; t < 4; t++)
            for (int s = 0; s < 64; s++)
                p.StepData[t][s] = new AmbientStep(d.AsSpan(sd.Off + 8 + (s * AmbientPattern.Tracks + t) * AmbientStep.Size, AmbientStep.Size).ToArray());

        if (U32(d, pm.Off + 4) != 4 || U32(d, pr.Off + 4) != 4 || U32(d, sd.Off) != 4 || U32(d, sd.Off + 4) != 64)
            warnings.Add("unexpected track / step counts in the chunk headers");
        return p;
    }

    // ------------------------------------------------------------------ files and zips

    /// <summary>Reads a .syx or .zip (decided by the extension, falling back to the "PK" signature).</summary>
    public static List<AmbientFileResult> ReadFile(string path)
    {
        var fi = new FileInfo(path);
        if (!fi.Exists) return [new AmbientFileResult { Source = Path.GetFileName(path), Error = "file not found" }];
        if (fi.Length > MaxFileBytes) return [new AmbientFileResult { Source = fi.Name, Error = "file too large" }];
        var bytes = File.ReadAllBytes(path);
        bool zip = path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || (bytes.Length > 4 && bytes[0] == 'P' && bytes[1] == 'K' && bytes[2] == 3 && bytes[3] == 4);
        return zip ? ReadZip(bytes, fi.Name) : [ReadOne(bytes, fi.Name)];
    }

    private static AmbientFileResult ReadOne(byte[] bytes, string source)
    {
        try
        {
            var parsed = Parse(bytes);
            parsed.Source = source;
            return new AmbientFileResult { Source = source, Parsed = parsed };
        }
        catch (AmbientFormatException e) { return new AmbientFileResult { Source = source, Error = e.Message }; }
    }

    /// <summary>Reads every .syx entry of a zip into memory (paths are ignored, __MACOSX and dot files skipped, sizes capped).</summary>
    public static List<AmbientFileResult> ReadZip(byte[] zipBytes, string zipName = "archive.zip")
    {
        var list = new List<AmbientFileResult>();
        try
        {
            using var zip = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
            long total = 0; int count = 0;
            foreach (var e in zip.Entries)
            {
                string full = e.FullName.Replace('\\', '/');
                string leaf = full[(full.LastIndexOf('/') + 1)..];
                if (leaf.Length == 0 || leaf.StartsWith('.') || full.Split('/').Contains("__MACOSX")) continue;
                if (!leaf.EndsWith(".syx", StringComparison.OrdinalIgnoreCase)) continue;
                if (++count > MaxZipEntries) { list.Add(new AmbientFileResult { Source = zipName, Error = "too many entries in the zip" }); break; }
                if (e.Length > MaxZipEntryBytes) { list.Add(new AmbientFileResult { Source = leaf, Error = "zip entry too large" }); continue; }
                if ((total += e.Length) > MaxZipTotalBytes) { list.Add(new AmbientFileResult { Source = zipName, Error = "zip contents too large" }); break; }
                using var s = e.Open();
                var buf = new MemoryStream();
                var chunk = new byte[16384]; int n;
                while ((n = s.Read(chunk, 0, chunk.Length)) > 0)
                {
                    buf.Write(chunk, 0, n);
                    if (buf.Length > MaxZipEntryBytes) break;   // the declared size lied
                }
                list.Add(buf.Length > MaxZipEntryBytes ? new AmbientFileResult { Source = leaf, Error = "zip entry too large" } : ReadOne(buf.ToArray(), leaf));
            }
        }
        catch (InvalidDataException e) { list.Add(new AmbientFileResult { Source = zipName, Error = "not a readable zip: " + e.Message }); }
        if (list.Count == 0) list.Add(new AmbientFileResult { Source = zipName, Error = "no .syx files found in the zip" });
        return list;
    }

    // ------------------------------------------------------------------ encode (experimental)

    /// <summary>Builds the unpacked 13632/13636-byte container of a pattern.</summary>
    public static byte[] EncodeContainer(AmbientPattern p)
    {
        string nm = p.Name.Length == 0 ? "INIT" : p.Name;
        var name = Encoding.ASCII.GetBytes(nm[..Math.Min(8, nm.Length)]);
        int padded = (name.Length + 3) & ~3;
        var ms = new MemoryStream();
        void U32w(uint v) { Span<byte> b = stackalloc byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(b, v); ms.Write(b); }
        void Tag(string t, int payload) { ms.Write(Encoding.ASCII.GetBytes(t)); U32w((uint)(payload + 8)); }
        int seqnPayload = 8 + padded;
        int totalLen = 16 + 8 + seqnPayload + 8 + AmbientSettingsBlock.Size + 8 + SqpmPayload + 8 + SqprPayload + 8 + SqsdPayload;
        Tag("LMTR", totalLen - 8); U32w(0); U32w(5);
        Tag("SEQN", seqnPayload); U32w(100); U32w((uint)name.Length); ms.Write(name); ms.Write(new byte[padded - name.Length]);
        Tag("SQPS", AmbientSettingsBlock.Size); ms.Write(p.Settings.Raw);
        Tag("SQPM", SqpmPayload); U32w(0); U32w(4); foreach (var l in p.Layers) ms.Write(l.Raw);
        Tag("SQPR", SqprPayload); U32w(0); U32w(4); foreach (var t in p.TrackBlocks) ms.Write(t.Raw);
        Tag("SQSD", SqsdPayload); U32w(4); U32w(64);
        for (int s = 0; s < 64; s++) for (int t = 0; t < 4; t++) ms.Write(p.StepData[t][s].Raw);   // step-major
        return ms.ToArray();
    }

    /// <summary>Complete .syx file bytes of a pattern (experimental: not verified on hardware).</summary>
    public static byte[] Encode(AmbientPattern p) => AmbientSyxFraming.BuildMessages(EncodeContainer(p));
}
