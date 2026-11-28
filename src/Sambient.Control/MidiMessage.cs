namespace Sambient.Control;

/// <summary>A raw short MIDI message (no SysEx). <see cref="Status"/> includes the channel for channel messages.</summary>
public readonly record struct MidiMessage(byte Status, byte Data1, byte Data2)
{
    public const byte NoteOffStatus = 0x80, NoteOnStatus = 0x90, PolyPressure = 0xA0, ControlChangeStatus = 0xB0,
        ProgramChangeStatus = 0xC0, ChannelPressureStatus = 0xD0, PitchBendStatus = 0xE0;
    public const byte SongPosition = 0xF2, Clock = 0xF8, Start = 0xFA, Continue = 0xFB, Stop = 0xFC, ActiveSensing = 0xFE;

    public bool IsChannelMessage => Status is >= 0x80 and < 0xF0;
    public bool IsRealtime => Status >= 0xF8;
    /// <summary>0-based channel (0..15) of a channel message.</summary>
    public int Channel => Status & 0x0F;
    /// <summary>High nibble of a channel message (0x80..0xE0), else the status byte itself.</summary>
    public int Kind => IsChannelMessage ? Status & 0xF0 : Status;

    public static MidiMessage NoteOn(int ch0, int note, int vel) => new((byte)(0x90 | (ch0 & 15)), (byte)(note & 127), (byte)(vel & 127));
    public static MidiMessage NoteOff(int ch0, int note) => new((byte)(0x80 | (ch0 & 15)), (byte)(note & 127), 0);
    public static MidiMessage Cc(int ch0, int cc, int value) => new((byte)(0xB0 | (ch0 & 15)), (byte)(cc & 127), (byte)(value & 127));
    public static MidiMessage Program(int ch0, int program) => new((byte)(0xC0 | (ch0 & 15)), (byte)(program & 127), 0);
    public static MidiMessage PitchBend(int ch0, int value14) => new((byte)(0xE0 | (ch0 & 15)), (byte)(value14 & 127), (byte)((value14 >> 7) & 127));
    public static MidiMessage ChannelPressure(int ch0, int value) => new((byte)(0xD0 | (ch0 & 15)), (byte)(value & 127), 0);
    public static MidiMessage Realtime(byte status) => new(status, 0, 0);
    /// <summary>Song position pointer, in MIDI beats (16ths), 14-bit.</summary>
    public static MidiMessage SongPositionPointer(int beats) => new(SongPosition, (byte)(beats & 127), (byte)((beats >> 7) & 127));

    /// <summary>Pitch bend value 0..16383 (centre 8192) of an 0xE0 message; also the SPP of an 0xF2 message.</summary>
    public int Value14 => Data1 | (Data2 << 7);
}
