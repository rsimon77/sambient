using System.Text.Json.Serialization;

namespace Sambient.Control;

public enum MidiClockSource { Internal, Midi }

/// <summary>Channel value conventions used by <see cref="MidiSettings"/> (all channels are 1-based, 1..16).</summary>
public static class MidiChannels
{
    /// <summary>OFF for layer channels, AUTO channel and PT.CH. For output channels and the PC channel the value 0 means AUTO instead.</summary>
    public const int Off = 0;
    public const int Auto = 0;
    /// <summary>"ANY": AUTO channel = every channel that no layer channel claims (the pre-channel-settings behaviour); PT.CH = every channel.</summary>
    public const int Any = 17;
    public const int Layers = 4;

    /// <summary>Display text of a layer / AUTO / pattern channel value: OFF, 1..16, ANY.</summary>
    public static string Label(int channel) => channel == Off ? "OFF" : channel == Any ? "ANY" : channel.ToString();
    /// <summary>Display text of an output / PC channel value: AUTO, 1..16.</summary>
    public static string AutoLabel(int channel) => channel == Auto ? "AUTO" : channel.ToString();
}

/// <summary>
/// All persisted MIDI settings (a property of <c>AppSettings</c>, so they live in settings.json). Mutable and read live by
/// <see cref="MidiHub"/> (flags and channels take effect at once; ports / clock source after <see cref="MidiHub.ApplySettings"/>).
/// </summary>
public sealed class MidiSettings
{
    // ---- ports
    /// <summary>Selected input ports (multiple). null = default: the Launchkey ports when present, else none.</summary>
    public List<string>? InputPorts { get; set; }
    /// <summary>Selected output ports (default none).</summary>
    public List<string> OutputPorts { get; set; } = new();

    // ---- channels (receive)
    /// <summary>L1..L4 channel: 0 = OFF, 1..16. A note on channel n plays every layer whose channel is n.</summary>
    public int[] LayerChannels { get; set; } = new int[MidiChannels.Layers];
    /// <summary>AUTO channel: 0 = OFF, 1..16, 17 = ANY. Notes on it play the SELECTED layer. Default ANY = every channel no layer claims.</summary>
    public int AutoChannel { get; set; } = MidiChannels.Any;
    /// <summary>PT.CH pattern channel: 0 = OFF, 1..16, 17 = ANY (default). Program changes (and pattern-level messages) are accepted on it.</summary>
    public int PatternChannel { get; set; } = MidiChannels.Any;

    // ---- channels (transmit)
    /// <summary>O.CH per layer: 0 = AUTO (the layer's channel if set, else the AUTO channel if 1..16, else layer number), or 1..16.</summary>
    public int[] OutChannels { get; set; } = new int[MidiChannels.Layers];

    // ---- program change
    public bool RxProgramChange { get; set; }
    public bool TxProgramChange { get; set; }
    /// <summary>PC channel: 0 = AUTO (follow PT.CH; transmit on PT.CH, or 1 when that is OFF/ANY), or 1..16.</summary>
    public int ProgramChannel { get; set; } = MidiChannels.Auto;

    // ---- controllers / thru / sensing
    /// <summary>TX.CC: knob moves send their mapped CC on the output ports.</summary>
    public bool TxCc { get; set; }
    /// <summary>THRU: notes / CC / pitch bend / aftertouch / PC received on the inputs are forwarded to the outputs.</summary>
    public bool Thru { get; set; }
    public bool TxActiveSensing { get; set; }
    public bool RxActiveSensing { get; set; }

    // ---- clock
    public MidiClockSource ClockSource { get; set; } = MidiClockSource.Internal;
    /// <summary>Input port that carries the external clock; null = the first open input.</summary>
    public string? ClockInputPort { get; set; }
    /// <summary>TX.CK: send 24 ppqn clock + Start/Stop on the outputs (when this is the master).</summary>
    public bool TxClock { get; set; }

    public static MidiSettings CreateDefault() => new();

    /// <summary>Old "MIDI channel 1..4 -> layer 1..4" flag: layer channels 1..4, other channels follow the selected layer (AUTO = ANY).</summary>
    public void ApplyLegacyChannelToLayer(bool on)
    {
        if (!on) { Array.Clear(LayerChannels); AutoChannel = MidiChannels.Any; return; }
        for (int i = 0; i < MidiChannels.Layers; i++) LayerChannels[i] = i + 1;
        AutoChannel = MidiChannels.Any;
    }

    /// <summary>True when channels 1..4 address layers 1..4 (what the legacy checkbox shows).</summary>
    [JsonIgnore]
    public bool ChannelToLayer
    {
        get { for (int i = 0; i < MidiChannels.Layers; i++) if (LayerChannels[i] != i + 1) return false; return true; }
    }

    /// <summary>Clamps every value into its range and repairs null / short arrays (a hand-edited or old file).</summary>
    public void Normalize()
    {
        LayerChannels = Fix(LayerChannels, 16);
        OutChannels = Fix(OutChannels, 16);
        AutoChannel = Math.Clamp(AutoChannel, 0, MidiChannels.Any);
        PatternChannel = Math.Clamp(PatternChannel, 0, MidiChannels.Any);
        ProgramChannel = Math.Clamp(ProgramChannel, 0, 16);
        OutputPorts ??= new();
        if (!Enum.IsDefined(ClockSource)) ClockSource = MidiClockSource.Internal;
        static int[] Fix(int[]? a, int max)
        {
            var r = new int[MidiChannels.Layers];
            if (a != null) for (int i = 0; i < r.Length && i < a.Length; i++) r[i] = Math.Clamp(a[i], 0, max);
            return r;
        }
    }

    // ------------------------------------------------------------------ routing helpers (pure)

    /// <summary>
    /// Layers that a note on <paramref name="channel0"/> (0-based) plays, as a bit mask (bit n = layer n): every layer whose channel
    /// matches, plus the selected layer when the AUTO channel matches (ANY = only channels no layer claims). 0 = ignore the note.
    /// </summary>
    public int LayerMask(int channel0, int selectedLayer)
    {
        int ch = channel0 + 1, mask = 0;
        var lc = LayerChannels;
        for (int l = 0; l < MidiChannels.Layers; l++)
            if (lc[l] == ch) mask |= 1 << l;
        if (AutoChannel == ch || (AutoChannel == MidiChannels.Any && !AnyLayerClaims(ch)))
            mask |= 1 << Math.Clamp(selectedLayer, 0, MidiChannels.Layers - 1);
        return mask;
    }

    private bool AnyLayerClaims(int ch)
    {
        var lc = LayerChannels;
        for (int l = 0; l < MidiChannels.Layers; l++) if (lc[l] == ch) return true;
        return false;
    }

    /// <summary>True when a pattern-level message (program change) on <paramref name="channel0"/> is accepted.</summary>
    public bool AcceptsProgramChannel(int channel0)
    {
        int pc = ProgramChannel == MidiChannels.Auto ? PatternChannel : ProgramChannel;
        return pc == MidiChannels.Any || pc == channel0 + 1;
    }

    /// <summary>Channel (0-based) used to transmit program changes.</summary>
    public int ProgramTxChannel0
    {
        get
        {
            int pc = ProgramChannel == MidiChannels.Auto ? PatternChannel : ProgramChannel;
            return pc is >= 1 and <= 16 ? pc - 1 : 0;
        }
    }

    /// <summary>Output channel (0-based) of a layer (O.CH).</summary>
    public int OutChannel0(int layer)
    {
        layer = Math.Clamp(layer, 0, MidiChannels.Layers - 1);
        if (OutChannels[layer] != MidiChannels.Auto) return OutChannels[layer] - 1;
        if (LayerChannels[layer] != MidiChannels.Off) return LayerChannels[layer] - 1;
        if (AutoChannel is >= 1 and <= 16) return AutoChannel - 1;
        return layer;
    }

    /// <summary>Program number 0..127 of a palette: bank * 16 + slot.</summary>
    public static int ProgramOf(int bank, int slot) => Math.Clamp(bank * 16 + slot, 0, 127);
    /// <summary>Palette of a program number: bank = p / 16, slot = p % 16.</summary>
    public static (int Bank, int Slot) PaletteOf(int program) => (program / 16, program % 16);
}
