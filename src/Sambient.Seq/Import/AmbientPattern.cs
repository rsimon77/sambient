using System.Buffers.Binary;

namespace Sambient.Seq.Import;

/// <summary>An LFO block as stored by the device (5 bytes).</summary>
public readonly record struct AmbientLfo(int Assign, int Shape, int Trig, int Depth, int Rate);

/// <summary>
/// One layer's sound block (SQPM, 40 bytes) with named accessors over the raw bytes. Unknown bytes are kept in <see cref="Raw"/>.
/// Offsets and confidences: docs/sonicware-ambient-pattern-format.md.
/// </summary>
public sealed class AmbientLayerBlock
{
    public const int Size = 40;
    public byte[] Raw { get; }

    public AmbientLayerBlock(byte[]? raw = null)
    {
        Raw = raw == null ? new byte[Size] : (byte[])raw.Clone();
        if (Raw.Length != Size) throw new ArgumentException("layer block must be 40 bytes");
    }

    /// <summary>PITCH in 1/20 semitone, -240..240 (s16 @0).</summary>
    public int Pitch { get => BinaryPrimitives.ReadInt16LittleEndian(Raw); set => BinaryPrimitives.WriteInt16LittleEndian(Raw, (short)value); }
    /// <summary>STRUCTURE 0..5 (DRONE1, DRONE2, PAD1, PAD2, ATMOS1, ATMOS2); the NOISE layer always stores 6 (@2).</summary>
    public int Structure { get => Raw[2]; set => Raw[2] = (byte)value; }
    /// <summary>WAVE, 0-based (@3): 0..31 on synth layers, 0..7 (noise slot 1..8) on the NOISE layer.</summary>
    public int Wave { get => Raw[3]; set => Raw[3] = (byte)value; }
    public int Harmonic { get => Raw[4]; set => Raw[4] = (byte)value; }
    /// <summary>Signed byte @5 (-63..63): the most likely MOD DEPTH (low confidence).</summary>
    public int Byte5 { get => (sbyte)Raw[5]; set => Raw[5] = (byte)(sbyte)value; }
    /// <summary>@6, 63 = centre: most likely DETUNE (low confidence).</summary>
    public int Byte6 { get => Raw[6]; set => Raw[6] = (byte)value; }
    /// <summary>@7, 0..127: most likely MOD RATE (low confidence).</summary>
    public int Byte7 { get => Raw[7]; set => Raw[7] = (byte)value; }
    /// <summary>@8, 63 = centre: most likely BALANCE (low confidence).</summary>
    public int Byte8 { get => Raw[8]; set => Raw[8] = (byte)value; }
    /// <summary>MOD shape 0..23 (@9, medium).</summary>
    public int ModShape { get => Raw[9]; set => Raw[9] = (byte)value; }
    /// <summary>Tuning key index (@12, medium for the factory tuning patterns; not imported).</summary>
    public int TuningKey { get => Raw[12]; set => Raw[12] = (byte)value; }

    public AmbientLfo Lfo1 { get => ReadLfo(16); set => WriteLfo(16, value); }
    public AmbientLfo Lfo2 { get => ReadLfo(21); set => WriteLfo(21, value); }
    private AmbientLfo ReadLfo(int o) => new(Raw[o], Raw[o + 1], Raw[o + 2], Raw[o + 3], Raw[o + 4]);
    private void WriteLfo(int o, AmbientLfo l) { Raw[o] = (byte)l.Assign; Raw[o + 1] = (byte)l.Shape; Raw[o + 2] = (byte)l.Trig; Raw[o + 3] = (byte)l.Depth; Raw[o + 4] = (byte)l.Rate; }

    /// <summary>0 = OFF, 1 = LPF, 2 = HPF, 3 = BPF (@26).</summary>
    public int FilterType { get => Raw[26]; set => Raw[26] = (byte)value; }
    public int Cutoff { get => Raw[27]; set => Raw[27] = (byte)value; }
    public int Resonance { get => Raw[28]; set => Raw[28] = (byte)value; }
    /// <summary>0..4 POLY, MONO, LEGATO, UNISON, ARP (@29).</summary>
    public int VoiceMode { get => Raw[29]; set => Raw[29] = (byte)value; }
    /// <summary>Glide (MONO / LEGATO) or unison detune (UNISON), 0..127 (@30).</summary>
    public int GlideOrDetune { get => Raw[30]; set => Raw[30] = (byte)value; }
    public int Octave { get => (sbyte)Raw[31]; set => Raw[31] = (byte)(sbyte)value; }
    public int Attack { get => Raw[32]; set => Raw[32] = (byte)value; }
    public int ReverbSend { get => Raw[33]; set => Raw[33] = (byte)value; }
    public int Release { get => Raw[34]; set => Raw[34] = (byte)value; }
    public int ShimmerSend { get => Raw[35]; set => Raw[35] = (byte)value; }
}

/// <summary>One track's settings block (SQPR, 12 bytes).</summary>
public sealed class AmbientTrackBlock
{
    public const int Size = 12;
    public byte[] Raw { get; }
    public AmbientTrackBlock(byte[]? raw = null)
    {
        Raw = raw == null ? new byte[Size] : (byte[])raw.Clone();
        if (Raw.Length != Size) throw new ArgumentException("track block must be 12 bytes");
        if (raw == null) { Raw[0] = 6; Raw[1] = 1; Raw[2] = 16; Raw[3] = 90; Raw[10] = 1; Raw[11] = 100; }
    }
    /// <summary>Sequence length 1..64 (@2).</summary>
    public int Length { get => Raw[2]; set => Raw[2] = (byte)value; }
    /// <summary>NOTE (step length) index 0..14, longest first (@4).</summary>
    public int NoteIndex { get => Raw[4]; set => Raw[4] = (byte)value; }
    /// <summary>Layer level 0..127 (@7).</summary>
    public int Level { get => Raw[7]; set => Raw[7] = (byte)value; }
    /// <summary>Layer pan -63..63 (@8, signed).</summary>
    public int Pan { get => (sbyte)Raw[8]; set => Raw[8] = (byte)(sbyte)value; }
    /// <summary>RND STEP unit index 0..5 (@9).</summary>
    public int RndStep { get => Raw[9]; set => Raw[9] = (byte)value; }
    /// <summary>@11, normally 100: most likely the layer VELOCITY (low confidence).</summary>
    public int Velocity { get => Raw[11]; set => Raw[11] = (byte)value; }
}

/// <summary>A note slot of a step (4 bytes): note 0..127 (0xFF = empty), velocity, and the 16-bit marker field (0x10 plain, 0x13 tie START, 0x14 HOLD, 0x15 END).</summary>
public readonly record struct AmbientStepNote(int Note, int Velocity, int Field);

/// <summary>A step (52 bytes): 6 note slots + 28 parameter-lock slots (0xFF = none).</summary>
public sealed class AmbientStep
{
    public const int Size = 52, NoteSlots = 6, LockSlots = 28;
    public byte[] Raw { get; }
    public AmbientStep(byte[]? raw = null)
    {
        if (raw == null) { Raw = new byte[Size]; Array.Fill(Raw, (byte)0xFF); for (int i = 0; i < NoteSlots; i++) { Raw[i * 4 + 1] = 0; Raw[i * 4 + 2] = 16; Raw[i * 4 + 3] = 0; } }
        else { if (raw.Length != Size) throw new ArgumentException("step must be 52 bytes"); Raw = (byte[])raw.Clone(); }
    }
    public AmbientStepNote GetNote(int slot) => new(Raw[slot * 4], Raw[slot * 4 + 1], BinaryPrimitives.ReadUInt16LittleEndian(Raw.AsSpan(slot * 4 + 2)));
    public void SetNote(int slot, int note, int velocity, int field = 16)
    {
        Raw[slot * 4] = (byte)note; Raw[slot * 4 + 1] = (byte)velocity;
        BinaryPrimitives.WriteUInt16LittleEndian(Raw.AsSpan(slot * 4 + 2), (ushort)field);
    }
    public int GetLock(int slot) => Raw[NoteSlots * 4 + slot] == 0xFF ? -1 : Raw[NoteSlots * 4 + slot];
    public void SetLock(int slot, int value) => Raw[NoteSlots * 4 + slot] = (byte)value;
    public bool HasNotes { get { for (int i = 0; i < NoteSlots; i++) if (Raw[i * 4] != 0xFF) return true; return false; } }
}

/// <summary>The pattern-level block (SQPS payload, 20 bytes).</summary>
public sealed class AmbientSettingsBlock
{
    public const int Size = 20;
    public byte[] Raw { get; }
    public AmbientSettingsBlock(byte[]? raw = null)
    {
        Raw = raw == null ? new byte[Size] : (byte[])raw.Clone();
        if (Raw.Length != Size) throw new ArgumentException("settings block must be 20 bytes");
        if (raw == null) { Raw[4] = 1; BinaryPrimitives.WriteUInt16LittleEndian(Raw.AsSpan(8), 900); Raw[10] = 0x7F; Raw[11] = 0; Raw[12] = 0x3F; Raw[14] = 5; Raw[16] = 90; }
    }
    /// <summary>Tempo in 1/10 BPM (u16 @8).</summary>
    public int BpmTenths { get => BinaryPrimitives.ReadUInt16LittleEndian(Raw.AsSpan(8)); set => BinaryPrimitives.WriteUInt16LittleEndian(Raw.AsSpan(8), (ushort)value); }
    /// <summary>Pattern level 0..127 (@10, medium).</summary>
    public int PatternLevel { get => Raw[10]; set => Raw[10] = (byte)value; }
    /// <summary>Master FX type 0..6 (@11).</summary>
    public int FxType { get => Raw[11]; set => Raw[11] = (byte)value; }
    public int FxSpeed { get => Raw[12]; set => Raw[12] = (byte)value; }
    public int FxAmount { get => Raw[13]; set => Raw[13] = (byte)value; }
    /// <summary>Reverb type 1..9 (@14).</summary>
    public int ReverbType { get => Raw[14]; set => Raw[14] = (byte)value; }
    /// <summary>Reverb mix 0..127 (@16, low confidence).</summary>
    public int ReverbMix { get => Raw[16]; set => Raw[16] = (byte)value; }
    /// <summary>0 = POST, 1 = PRE (@17, low confidence).</summary>
    public int FxRouting { get => Raw[17]; set => Raw[17] = (byte)value; }
    /// <summary>TUNE ALL in cents (s16 @18, low-medium confidence).</summary>
    public int TuneAllCents { get => BinaryPrimitives.ReadInt16LittleEndian(Raw.AsSpan(18)); set => BinaryPrimitives.WriteInt16LittleEndian(Raw.AsSpan(18), (short)value); }
}

/// <summary>Decoded device pattern: the intermediate form between the SysEx bytes and a Sambient palette.</summary>
public sealed class AmbientPattern
{
    public const int Tracks = 4, Steps = 64;
    public string Name { get; set; } = "INIT";
    public AmbientSettingsBlock Settings { get; set; } = new();
    public AmbientLayerBlock[] Layers { get; } = [new(), new(), new(), new()];
    public AmbientTrackBlock[] TrackBlocks { get; } = [new(), new(), new(), new()];
    /// <summary>[track][step]. In the SysEx data the 256 step records are step-major (record = step * 4 + track).</summary>
    public AmbientStep[][] StepData { get; } = Enumerable.Range(0, Tracks).Select(_ => Enumerable.Range(0, Steps).Select(_ => new AmbientStep()).ToArray()).ToArray();

    public AmbientPattern()
    {
        // sensible device-like defaults for a blank pattern
        for (int l = 0; l < 4; l++) { Layers[l].Raw[11] = 10; Layers[l].FilterType = 1; Layers[l].Cutoff = 127; Layers[l].Release = 70; Layers[l].Byte6 = 63; Layers[l].Byte8 = 63; }
        Layers[3].Structure = 6;
        for (int l = 0; l < 4; l++) { TrackBlocks[l].Level = 64; }
    }
}

public enum AmbientChecksum { Valid, Mismatch, Missing }

/// <summary>Result of decoding one pattern from a file.</summary>
public sealed class AmbientParsed
{
    public required AmbientPattern Pattern { get; init; }
    public required AmbientChecksum Checksum { get; init; }
    /// <summary>Problems found while decoding the container (framing, checksum, length ...).</summary>
    public List<string> Warnings { get; } = [];
    /// <summary>Where it came from (file or zip entry name).</summary>
    public string Source { get; set; } = "";
}
