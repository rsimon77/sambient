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
    // what the Listener (sequencer recorder) was told per (source, note, layer): the chord-expanded notes, so the note-off matches
    private readonly byte[] _recNotes = new byte[2 * 128 * ParameterStore.MaxLayers * ChordMapper.MaxNotes];
    private readonly byte[] _recCount = new byte[2 * 128 * ParameterStore.MaxLayers];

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
            ListenerNoteOn(l, slot, note, velocity);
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
            ListenerNoteOff(l, (int)source * 128 + note, note);
            if (source == NoteSource.Ui) OutputListener?.NoteOff(l, note);
        }
        return first;
    }

    /// <summary>
    /// The recorder hears what the layer plays: with CHORD mode on, every expanded note (the piano roll then shows the whole chord), otherwise the
    /// played note. The same expansion is remembered for the note-off.
    /// </summary>
    private void ListenerNoteOn(int layer, int slot, int note, int velocity)
    {
        var li = Listener;
        if (li == null) return;
        int ei = slot * ParameterStore.MaxLayers + layer;
        Span<int> notes = stackalloc int[ChordMapper.MaxNotes];
        int n = ChordMapper.ExpandFor(_params, layer, note, notes);
        for (int i = 0; i < n; i++) _recNotes[ei * ChordMapper.MaxNotes + i] = (byte)notes[i];
        _recCount[ei] = (byte)n;
        for (int i = 0; i < n; i++) li.NoteOn(layer, notes[i], velocity);
    }

    private void ListenerNoteOff(int layer, int slot, int note)
    {
        var li = Listener;
        if (li == null) return;
        int ei = slot * ParameterStore.MaxLayers + layer;
        int n = _recCount[ei];
        _recCount[ei] = 0;
        if (n == 0) { li.NoteOff(layer, note); return; }
        for (int i = 0; i < n; i++) li.NoteOff(layer, _recNotes[ei * ChordMapper.MaxNotes + i]);
    }

    /// <summary>Forgets all held notes (use together with <see cref="AudioEngine.AllNotesOff"/>).</summary>
    public void Clear() { Array.Clear(_layerOfNote); Array.Clear(_recCount); }
}
