namespace Sambient.Engine;

public enum NoteSource { Ui = 0, Midi = 1 }

/// <summary>
/// Routes note events to layers: by default to the SELECTED layer (<see cref="GlobalParamId.SelectedLayer"/>); optionally
/// (<see cref="MidiChannelToLayer"/>) MIDI channel 1..4 addresses layer 1..4. The layer that received a note-on is
/// remembered per source and note, so the matching note-off always goes to the same layer even if the selection changed
/// in between (no stuck notes). Thread-safe in the sense used by the app: each source is driven from one thread.
/// </summary>
public sealed class NoteRouter
{
    private readonly Func<AudioEngine> _engine;
    private readonly ParameterStore _params;
    private readonly int[] _layerOfNote = new int[2 * 128];      // bit mask of the layers holding the note, 0 = not held

    public NoteRouter(Func<AudioEngine> engine, ParameterStore parameters)
    {
        _engine = engine; _params = parameters;
    }

    /// <summary>Optional observer of every routed note (the sequencer's recorder). Invoked on the calling thread after the engine call.</summary>
    public INoteListener? Listener { get; set; }

    /// <summary>Legacy: Launchkey channel 1..4 -> layer 1..4 (off by default). Superseded by <see cref="ChannelResolver"/>, which wins when set.</summary>
    public bool MidiChannelToLayer { get; set; }

    /// <summary>
    /// MIDI channel routing: (0-based channel, selected layer 0..3) -> bit mask of target layers (bit n = layer n; 0 = drop the note).
    /// Used for <see cref="NoteSource.Midi"/> notes. Must be allocation-free (called per note on the MIDI thread).
    /// </summary>
    public Func<int, int, int>? ChannelResolver { get; set; }

    /// <summary>MIDI OUT tap: keyboard (<see cref="NoteSource.Ui"/>) notes only, once per layer. MIDI-in notes are not echoed (that is THRU).</summary>
    public INoteListener? OutputListener { get; set; }

    /// <summary>0-based index of the selected layer.</summary>
    public int SelectedLayer => Math.Clamp((int)_params.Get(GlobalParamId.SelectedLayer) - 1, 0, ParameterStore.MaxLayers - 1);

    /// <summary>Sends a note-on to the target layer(s) and returns the lowest one (-1 = dropped). <paramref name="channel0"/>: 0-based MIDI channel or -1.</summary>
    public int NoteOn(NoteSource source, int note, int velocity, int channel0 = -1)
    {
        if ((uint)note >= 128) return -1;
        int sel = SelectedLayer;
        int mask;
        if (source == NoteSource.Midi && ChannelResolver is { } res && channel0 >= 0) mask = res(channel0, sel) & 0xF;
        else if (MidiChannelToLayer && source == NoteSource.Midi && channel0 is >= 0 and < ParameterStore.MaxLayers) mask = 1 << channel0;
        else mask = 1 << sel;
        int slot = (int)source * 128 + note;
        int prev = Volatile.Read(ref _layerOfNote[slot]);
        var e = _engine();
        for (int l = 0; l < ParameterStore.MaxLayers; l++)
            if ((prev & ~mask & (1 << l)) != 0) e.NoteOff(l, note);   // same key re-pressed on other layers
        Volatile.Write(ref _layerOfNote[slot], mask);
        int first = -1;
        for (int l = 0; l < ParameterStore.MaxLayers; l++)
        {
            if ((mask & (1 << l)) == 0) continue;
            if (first < 0) first = l;
            e.NoteOn(l, note, velocity);
            Listener?.NoteOn(l, note, velocity);
            if (source == NoteSource.Ui) OutputListener?.NoteOn(l, note, velocity);
        }
        return first;
    }

    /// <summary>Sends the note-off to the layer(s) that received the note-on; returns the lowest (or -1 if the note was not held).</summary>
    public int NoteOff(NoteSource source, int note)
    {
        if ((uint)note >= 128) return -1;
        int mask = Interlocked.Exchange(ref _layerOfNote[(int)source * 128 + note], 0);
        int first = -1;
        for (int l = 0; l < ParameterStore.MaxLayers; l++)
        {
            if ((mask & (1 << l)) == 0) continue;
            if (first < 0) first = l;
            _engine().NoteOff(l, note);
            Listener?.NoteOff(l, note);
            if (source == NoteSource.Ui) OutputListener?.NoteOff(l, note);
        }
        return first;
    }

    /// <summary>Forgets all held notes (use together with <see cref="AudioEngine.AllNotesOff"/>).</summary>
    public void Clear() => Array.Clear(_layerOfNote);
}
