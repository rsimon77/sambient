using System.Buffers.Binary;

namespace Sambient.Seq.Import;

/// <summary>
/// The SysEx transport of a Sonicware LIVEN Ambient pattern-palette export ("PT.EX"): framing, 7-to-8 bit unpacking and CRC32.
/// See docs/sonicware-ambient-pattern-format.md. Pure byte handling, no allocation tricks; input is treated as untrusted data.
/// </summary>
public static class AmbientSyxFraming
{
    /// <summary>Every message starts with these 8 bytes, followed by the message kind and the payload, then F7.</summary>
    public static readonly byte[] Header = [0xF0, 0x00, 0x48, 0x04, 0x00, 0x00, 0x0D, 0x60];
    public const byte KindStart = 1, KindData = 2, KindEnd = 3;
    /// <summary>Data bytes carried by one full data message (30 groups of 7).</summary>
    public const int DataBytesPerMessage = 210;
    /// <summary>Hard cap for the unpacked pattern (a real one is 13632 bytes).</summary>
    public const int MaxDataBytes = 1 << 20;

    /// <summary>Unpacks MSB-first 7-bit groups: each group is 1 "high bits" byte (bit 6 = data byte 0, ... bit 0 = data byte 6) + up to 7 data bytes.</summary>
    public static byte[] Unpack(ReadOnlySpan<byte> packed)
    {
        var o = new List<byte>(packed.Length);
        for (int k = 0; k < packed.Length; k += 8)
        {
            int ms = packed[k];
            int n = Math.Min(7, packed.Length - k - 1);
            for (int i = 0; i < n; i++) o.Add((byte)((packed[k + 1 + i] & 0x7F) | (((ms >> (6 - i)) & 1) << 7)));
        }
        return o.ToArray();
    }

    /// <summary>Inverse of <see cref="Unpack"/>.</summary>
    public static byte[] Pack(ReadOnlySpan<byte> data)
    {
        var o = new List<byte>(data.Length + data.Length / 7 + 2);
        for (int k = 0; k < data.Length; k += 7)
        {
            int n = Math.Min(7, data.Length - k), ms = 0;
            for (int i = 0; i < n; i++) ms |= ((data[k + i] >> 7) & 1) << (6 - i);
            o.Add((byte)ms);
            for (int i = 0; i < n; i++) o.Add((byte)(data[k + i] & 0x7F));
        }
        return o.ToArray();
    }

    /// <summary>Standard CRC-32 (IEEE 802.3, the zlib / PKZIP one).</summary>
    public static uint Crc32(ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        }
        return ~crc;
    }

    /// <summary>Splits a byte stream into F0..F7 messages (bytes outside messages are ignored).</summary>
    public static List<byte[]> SplitMessages(ReadOnlySpan<byte> file)
    {
        var list = new List<byte[]>();
        int i = 0;
        while (i < file.Length)
        {
            if (file[i] != 0xF0) { i++; continue; }
            int j = i + 1;
            while (j < file.Length && file[j] != 0xF7) j++;
            if (j >= file.Length) break;   // unterminated tail
            list.Add(file.Slice(i, j - i + 1).ToArray());
            i = j + 1;
        }
        return list;
    }

    /// <summary>Builds the complete message stream (start, data..., end) for an unpacked pattern.</summary>
    public static byte[] BuildMessages(ReadOnlySpan<byte> data, uint format = 5)
    {
        var o = new List<byte>();
        void Msg(byte kind, byte[] payload) { o.AddRange(Header); o.Add(kind); o.AddRange(payload); o.Add(0xF7); }
        var start = new byte[8];
        BinaryPrimitives.WriteUInt32LittleEndian(start.AsSpan(0, 4), format);
        BinaryPrimitives.WriteUInt32LittleEndian(start.AsSpan(4, 4), (uint)data.Length);
        Msg(KindStart, Pack(start));
        for (int k = 0; k < data.Length; k += DataBytesPerMessage)
            Msg(KindData, Pack(data.Slice(k, Math.Min(DataBytesPerMessage, data.Length - k))));
        var crc = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(crc, Crc32(data));
        Msg(KindEnd, Pack(crc));
        return o.ToArray();
    }
}
