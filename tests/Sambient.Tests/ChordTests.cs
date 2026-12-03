using System.Text.Json.Nodes;
using Sambient.Dsp.Wavetables;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.Tests;

/// <summary>CHORD mode: expansion tables, scale snapping, voicing / inversion, note tracking, voice modes, recording, budget, persistence.</summary>
public class ChordTests
{
    private const int Fs = 48000;
    private static readonly WavetableBank SharedBank = MakeBank();

    private static WavetableBank MakeBank()
    {
        var b = new WavetableBank();
        b.EnsureBuiltAsync(1).GetAwaiter().GetResult();
        return b;
    }

    private static int[] Ex(int style, int note, ChordVoicing v = ChordVoicing.Close, int inv = 0, int root = 0, ScaleType t = ScaleType.Major)
    {
        Span<int> d = stackalloc int[ChordMapper.MaxNotes];
        int n = ChordMapper.Expand(style, v, inv, root, t, note, d);
        return d[..n].ToArray();
    }

    private static AudioEngine Make(int style = 0, bool budget = false, VoiceMode mode = VoiceMode.Poly)
    {
        var p = new ParameterStore();
        for (int l = 0; l < 3; l++)
        {
            p.Set(l, ParamId.Wave, 1); p.Set(l, ParamId.Attack, 0); p.Set(l, ParamId.Release, 120);
            p.Set(l, ParamId.Structure, (float)Structure.Pad1);
        }
        p.Set(0, ParamId.ChordStyle, style);
        p.Set(0, ParamId.VoiceMode, (float)mode);
        p.Set(GlobalParamId.ClassicBudget, budget ? 1 : 0);
        p.Set(GlobalParamId.Bpm, 120);
        return new AudioEngine(Fs, p, SharedBank);
    }

    private static void Run(AudioEngine e, int frames = 512)
    {
        var buf = new float[frames * 2];
        e.Render(buf, frames);
    }

    private static int[] GatedNotes(AudioEngine e, int layer = 0)
        => e.GetLayer(layer).VoicesForTest.Where(v => v.Active && v.Gate).Select(v => v.Note).Distinct().OrderBy(n => n).ToArray();

    // ------------------------------------------------------------------ interval tables

    [Theory]
    [InlineData(1, new[] { 60, 64, 67 })]               // TRIAD
    [InlineData(2, new[] { 60, 64, 67, 71 })]           // 7TH
    [InlineData(3, new[] { 60, 64, 67, 71, 74 })]       // 9TH
    [InlineData(4, new[] { 60, 62, 67 })]               // SUS2
    [InlineData(5, new[] { 60, 65, 67 })]               // SUS4
    [InlineData(6, new[] { 60, 64, 67, 74 })]           // ADD9
    [InlineData(7, new[] { 60, 65, 71 })]               // QUARTAL
    [InlineData(8, new[] { 60, 67, 72 })]               // POWER
    public void DiatonicStylesInCMajor(int style, int[] expected) => Assert.Equal(expected, Ex(style, 60));

    [Fact]
    public void DiatonicChordsFollowTheScaleDegrees()
    {
        Assert.Equal(new[] { 62, 65, 69 }, Ex(1, 62));                 // ii = D minor
        Assert.Equal(new[] { 67, 71, 74, 77 }, Ex(2, 67));            // V7 (G B D F)
        Assert.Equal(new[] { 71, 74, 77 }, Ex(1, 71));                // vii = diminished
        Assert.Equal(new[] { 62, 65, 69 }, Ex(1, 62, root: 2, t: ScaleType.Dorian));   // D dorian: i minor
        Assert.Equal(new[] { 60, 64, 67 }, Ex(1, 60, root: 9, t: ScaleType.Minor));    // A minor: III = C major
        Assert.Equal(new[] { 62, 66, 69 }, Ex(1, 62, root: 2, t: ScaleType.Lydian));   // D lydian: I
        Assert.Equal(new[] { 60, 64, 69 }, Ex(1, 60, t: ScaleType.MajorPentatonic));
    }

    [Theory]
    // style, key, expected (scale root C)
    [InlineData(9, 60, new[] { 60, 64, 67 })]            // I
    [InlineData(9, 61, new[] { 57, 60, 64 })]            // vi (nearest A)
    [InlineData(9, 62, new[] { 65, 69, 72 })]            // IV
    [InlineData(9, 63, new[] { 67, 71, 74 })]            // V
    [InlineData(9, 64, new[] { 60, 64, 67, 71 })]        // Imaj7 (row 1)
    [InlineData(9, 68, new[] { 72, 76, 79, 83, 86 })]    // Imaj9 (row 2)
    [InlineData(9, 67, new[] { 67, 71, 74, 78 })]        // Vmaj7
    [InlineData(10, 60, new[] { 62, 65, 69 })]           // ii
    [InlineData(10, 64, new[] { 62, 65, 69, 72 })]       // ii7
    [InlineData(10, 67, new[] { 69, 72, 76, 79 })]       // vi7
    [InlineData(11, 60, new[] { 60, 64, 67 })]
    [InlineData(11, 62, new[] { 59, 62, 66 })]           // vii (B minor... root B, minor third D, fifth F#)
    [InlineData(12, 60, new[] { 60, 63, 67 })]           // i
    [InlineData(13, 67, new[] { 67, 70, 74, 77 })]       // v7 (minor 7)
    [InlineData(14, 60, new[] { 60, 62, 67 })]           // Isus2
    [InlineData(14, 68, new[] { 72, 74, 79, 81 })]       // Isus2 6th colour
    [InlineData(15, 60, new[] { 62, 65, 68 })]           // ii dim
    [InlineData(16, 67, new[] { 67, 70, 74, 77 })]       // v minor 7
    public void ChordPadSets(int style, int key, int[] expected) => Assert.Equal(expected, Ex(style, key));

    [Fact]
    public void ChordPadFollowsTheScaleRootAndTheKeyOctave()
    {
        Assert.Equal(new[] { 67, 71, 74 }, Ex(9, 67, root: 7));        // key G with root G: I
        Assert.Equal(new[] { 79, 83, 86 }, Ex(9, 79, root: 7));        // an octave up -> same chord an octave up
        var a = Ex(9, 60 + 5, root: 5); var b = Ex(9, 60 + 12 + 5, root: 5);
        Assert.Equal(a.Select(n => n + 12), b);
    }

    [Fact]
    public void EveryStyleAndKeyGivesAValidAscendingChord()
    {
        for (int style = 1; style < ChordMapper.StyleCount; style++)
            for (int v = 0; v < 3; v++)
                for (int inv = 0; inv < 4; inv++)
                    for (int root = 0; root < 12; root += 5)
                        foreach (var t in Enum.GetValues<ScaleType>())
                            for (int note = 0; note < 128; note += 7)
                            {
                                var c = Ex(style, note, (ChordVoicing)v, inv, root, t);
                                Assert.InRange(c.Length, 1, ChordMapper.MaxNotes);
                                Assert.All(c, n => Assert.InRange(n, 0, 127));
                                Assert.Equal(c.OrderBy(n => n).Distinct().ToArray(), c);
                            }
        Assert.Equal(17, ChordMapper.StyleNames.Length);
        Assert.Equal(new[] { 60 }, Ex(0, 60));                          // OFF
    }

    // ------------------------------------------------------------------ scale snapping and scale source

    [Fact]
    public void NotesOutsideTheScaleSnapToTheNearestDegree()
    {
        Assert.Equal(Ex(1, 60), Ex(1, 61));                             // C# between C and D: tie goes down
        Assert.Equal(Ex(1, 65), Ex(1, 66));                             // F# -> F
        Assert.Equal(Ex(1, 69), Ex(1, 70));                             // A# is a tie between A and B: down
        Assert.Equal(Ex(1, 64, t: ScaleType.MajorPentatonic), Ex(1, 65, t: ScaleType.MajorPentatonic));   // F -> E in major pentatonic
        Assert.Equal(new[] { 64, 69, 74 }, Ex(1, 65, t: ScaleType.MajorPentatonic));
        Assert.Equal(new[] { 60, 64, 67 }, Ex(1, 59 + 0 + 1));
    }

    [Fact]
    public void ScaleComesFromThePureTemperamentKeyOtherwiseFromTheGlobalScale()
    {
        var p = new ParameterStore();
        p.Set(GlobalParamId.ScaleRoot, 2); p.Set(GlobalParamId.ScaleType, (float)ScaleType.Dorian);
        ChordMapper.ResolveScale(p, 0, out int root, out var type);
        Assert.Equal((2, ScaleType.Dorian), (root, type));

        p.Set(GlobalParamId.Temperament, (float)Temperament.PureMajor); p.Set(0, ParamId.TuningKey, 7);
        ChordMapper.ResolveScale(p, 0, out root, out type);
        Assert.Equal((7, ScaleType.Major), (root, type));
        p.Set(GlobalParamId.Temperament, (float)Temperament.PureMinor); p.Set(0, ParamId.TuningKey, 9);
        ChordMapper.ResolveScale(p, 0, out root, out type);
        Assert.Equal((9, ScaleType.Minor), (root, type));
        p.Set(GlobalParamId.Temperament, (float)Temperament.PythagoreanSharp);       // not a pure major / minor: global scale again
        ChordMapper.ResolveScale(p, 0, out root, out type);
        Assert.Equal((2, ScaleType.Dorian), (root, type));

        p.Set(GlobalParamId.Temperament, (float)Temperament.PureMinor); p.Set(0, ParamId.ChordStyle, 1);
        Span<int> d = stackalloc int[8];
        int n = ChordMapper.ExpandFor(p, 0, 60, d);                                  // A minor: C is III
        Assert.Equal(new[] { 60, 64, 67 }, d[..n].ToArray());
    }

    // ------------------------------------------------------------------ voicing / inversion

    [Fact]
    public void InversionMovesTheLowestNoteUp()
    {
        Assert.Equal(new[] { 64, 67, 72 }, Ex(1, 60, inv: 1));
        Assert.Equal(new[] { 67, 72, 76 }, Ex(1, 60, inv: 2));
        Assert.Equal(new[] { 72, 76, 79 }, Ex(1, 60, inv: 3));
        Assert.Equal(new[] { 64, 67, 71, 72 }, Ex(2, 60, inv: 1));
    }

    [Fact]
    public void OpenAndSpreadVoicings()
    {
        Assert.Equal(new[] { 60, 67, 76 }, Ex(1, 60, ChordVoicing.Open));
        Assert.Equal(new[] { 48, 60, 67, 76 }, Ex(1, 60, ChordVoicing.Spread));
        Assert.Equal(new[] { 64, 72, 79 }, Ex(1, 60, ChordVoicing.Open, 1));          // inversion first, then voicing
        Assert.Equal(new[] { 48, 64, 72, 79 }, Ex(1, 60, ChordVoicing.Spread, 1));    // bass stays the chord root
        Assert.True(Ex(3, 60, ChordVoicing.Spread, 2).Length <= ChordMapper.MaxNotes);
    }

    [Fact]
    public void NotesOutsideTheMidiRangeAreDropped()
    {
        var hi = Ex(3, 124, ChordVoicing.Open);
        Assert.All(hi, n => Assert.InRange(n, 0, 127));
        Assert.NotEmpty(Ex(1, 0, ChordVoicing.Spread));
        Assert.All(Ex(1, 2, ChordVoicing.Spread), n => Assert.InRange(n, 0, 127));
    }

    // ------------------------------------------------------------------ engine: note-off, shared notes, style change

    [Fact]
    public void KeyPlaysAChordAndNoteOffReleasesAllOfIt()
    {
        var e = Make(style: 1);
        e.NoteOn(0, 60, 100);
        Run(e);
        Assert.Equal(new[] { 60, 64, 67 }, GatedNotes(e));
        e.NoteOff(0, 60);
        Run(e);
        Assert.Empty(GatedNotes(e));
    }

    [Fact]
    public void ChordOffMeansOneNote()
    {
        var e = Make(style: 0);
        e.NoteOn(0, 60, 100); Run(e);
        Assert.Equal(new[] { 60 }, GatedNotes(e));
        e.NoteOff(0, 60); Run(e);
        Assert.Empty(GatedNotes(e));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(10)]
    public void StyleChangeWhileHeldStillReleasesTheOriginalChord(int newStyle)
    {
        var e = Make(style: 1);
        e.NoteOn(0, 60, 100); Run(e);
        e.SetParam(0, ParamId.ChordStyle, newStyle);
        e.SetParam(0, ParamId.ChordInversion, 2);
        Run(e);
        Assert.Equal(new[] { 60, 64, 67 }, GatedNotes(e));              // still the old chord
        e.NoteOff(0, 60); Run(e);
        Assert.Empty(GatedNotes(e));
        e.NoteOn(0, 60, 100); Run(e);                                   // the new style applies to the next press
        Assert.NotEqual(new[] { 60, 64, 67 }, GatedNotes(e));
        e.NoteOff(0, 60); Run(e);
        Assert.Empty(GatedNotes(e));
    }

    [Fact]
    public void StyleSwitchedOnWhileAKeyIsHeldDoesNotMakeItsReleaseKillOtherNotes()
    {
        var e = Make(style: 0);
        e.NoteOn(0, 60, 100); Run(e);                                   // plain note while OFF
        e.SetParam(0, ParamId.ChordStyle, 1);
        e.NoteOn(0, 72, 100); Run(e);                                   // chord on C5
        e.NoteOff(0, 60); Run(e);
        Assert.Equal(new[] { 72, 76, 79 }, GatedNotes(e));
        e.NoteOff(0, 72); Run(e);
        Assert.Empty(GatedNotes(e));
    }

    [Fact]
    public void SharedChordNotesStayUntilTheLastKeyThatUsesThemIsReleased()
    {
        var e = Make(style: 1);
        e.NoteOn(0, 60, 100);       // C E G
        e.NoteOn(0, 64, 100);       // E G B
        Run(e);
        Assert.Equal(new[] { 60, 64, 67, 71 }, GatedNotes(e));
        e.NoteOff(0, 60); Run(e);
        Assert.Equal(new[] { 64, 67, 71 }, GatedNotes(e));              // C released, E and G kept by the second chord
        e.NoteOff(0, 64); Run(e);
        Assert.Empty(GatedNotes(e));
    }

    [Fact]
    public void RepressingAKeyAndPanicKeepTheTrackingConsistent()
    {
        var e = Make(style: 1);
        e.NoteOn(0, 60, 100); e.NoteOn(0, 60, 100); Run(e);
        e.NoteOff(0, 60); Run(e);
        Assert.Empty(GatedNotes(e));
        e.NoteOn(0, 60, 100); e.AllNotesOff(); Run(e);
        Assert.Empty(GatedNotes(e));
        e.NoteOff(0, 60); e.NoteOn(0, 62, 100); Run(e);
        Assert.Equal(new[] { 62, 65, 69 }, GatedNotes(e));
    }

    [Fact]
    public void NoiseLayerIgnoresTheChordParameters()
    {
        var e = Make(style: 1);
        e.SetParam(3, ParamId.ChordStyle, 1);
        Span<int> d = stackalloc int[8];
        Assert.Equal(1, ChordMapper.ExpandFor(e.Parameters, 3, 60, d));
    }

    // ------------------------------------------------------------------ ARP / HOLD

    [Fact]
    public void ArpArpeggiatesTheExpandedChord()
    {
        var e = Make(style: 7, mode: VoiceMode.Arp);                    // QUARTAL: 3 notes
        e.SetParam(0, ParamId.StepNote, (float)StepNote.Sixteenth1_16);
        e.NoteOn(0, 60, 100);
        Run(e, 256);
        var modes = e.GetLayer(0).Modes;
        Assert.Equal(3, modes.AliveCount);
        Assert.True(modes.Arp.Running);
        var seen = new HashSet<int>();
        for (int i = 0; i < 40; i++) { Run(e, 2048); seen.Add(e.GetLayer(0).VoicesForTest[0].Note); }
        Assert.Equal(new[] { 60, 65, 71 }, seen.OrderBy(n => n).ToArray());
        e.NoteOff(0, 60); Run(e);
        Assert.Equal(0, modes.AliveCount);
    }

    [Fact]
    public void HoldLatchesTheWholeChordAndTogglesItOff()
    {
        var e = Make(style: 1);
        e.HoldToggle(0, 60, 100); Run(e);
        Assert.Equal(new[] { 60, 64, 67 }, GatedNotes(e));
        var modes = e.GetLayer(0).Modes;
        Assert.True(modes.IsLatched(64));
        e.SetParam(0, ParamId.ChordStyle, 0);                           // style change while latched
        e.HoldToggle(0, 60, 100); Run(e);                               // the same key toggles the SAME chord off
        Assert.Empty(GatedNotes(e));
        Assert.False(modes.IsLatched(64));
    }

    [Fact]
    public void HoldKeepsTheChordAfterTheKeyIsReleasedAndClearHoldsFreesIt()
    {
        var e = Make(style: 2);
        e.NoteOn(0, 60, 100); e.HoldToggle(0, 60, 100); e.NoteOff(0, 60); Run(e);
        Assert.Equal(new[] { 60, 64, 67, 71 }, GatedNotes(e));
        e.ClearHolds(0); Run(e);
        Assert.Empty(GatedNotes(e));
        e.HoldToggle(0, 62, 100); Run(e);
        Assert.NotEmpty(GatedNotes(e));
        e.HoldToggle(0, 62, 100); Run(e);
        Assert.Empty(GatedNotes(e));
    }

    [Fact]
    public void HoldInArpModeLatchesTheChordIntoTheArpeggiator()
    {
        var e = Make(style: 1, mode: VoiceMode.Arp);
        e.HoldToggle(0, 60, 100); Run(e, 256);
        var modes = e.GetLayer(0).Modes;
        Assert.Equal(3, modes.AliveCount);
        e.HoldToggle(0, 60, 100); Run(e, 256);
        Assert.Equal(0, modes.AliveCount);
    }

    // ------------------------------------------------------------------ sequencer

    [Fact]
    public void SequencerNotesAreNotExpandedAgain()
    {
        var e = Make(style: 1);
        ((ISequencerHost)e).SeqNoteOn(0, 60, 100);
        Run(e);
        Assert.Equal(new[] { 60 }, GatedNotes(e));
        ((ISequencerHost)e).SeqNoteOff(0, 60);
        Run(e);
        Assert.Empty(GatedNotes(e));
    }

    private sealed class Tap : INoteListener
    {
        public readonly List<(bool On, int Layer, int Note)> Events = new();
        public void NoteOn(int layer, int note, int velocity) => Events.Add((true, layer, note));
        public void NoteOff(int layer, int note) => Events.Add((false, layer, note));
    }

    [Fact]
    public void RouterTellsTheRecorderTheExpandedNotesAndMatchesTheNoteOff()
    {
        var e = Make(style: 1);
        var router = new NoteRouter(() => e, e.Parameters);
        var tap = new Tap();
        router.Listener = tap;
        router.NoteOn(NoteSource.Ui, 60, 100);
        e.SetParam(0, ParamId.ChordStyle, 0);                           // style changes while the key is held
        router.NoteOff(NoteSource.Ui, 60);
        Assert.Equal(new[] { 60, 64, 67 }, tap.Events.Where(x => x.On).Select(x => x.Note).ToArray());
        Assert.Equal(new[] { 60, 64, 67 }, tap.Events.Where(x => !x.On).Select(x => x.Note).OrderBy(n => n).ToArray());
        tap.Events.Clear();
        router.NoteOn(NoteSource.Midi, 70, 90);                         // style OFF now: a single note
        router.NoteOff(NoteSource.Midi, 70);
        Assert.Equal(new[] { (true, 0, 70), (false, 0, 70) }, tap.Events.ToArray());
    }

    [Fact]
    public void StepRecordingStoresTheExpandedNotes()
    {
        using var rig = new SeqRig();
        rig.Engine.SetParam(0, ParamId.ChordStyle, 2);                  // 7TH
        var router = new NoteRouter(() => rig.Engine, rig.Engine.Parameters) { Listener = rig.Seq };
        rig.Seq.HoldStep(0, 3);
        router.NoteOn(NoteSource.Ui, 60, 100);
        router.NoteOff(NoteSource.Ui, 60);
        rig.Seq.ReleaseStep(0);
        Assert.Equal(new[] { 60, 64, 67, 71 }, rig.Seq.GetStep(0, 3).Notes.Select(n => n.Note).OrderBy(n => n).ToArray());

        // the noise layer records the played note as it is
        rig.Engine.SetParam(3, ParamId.ChordStyle, 2);
        rig.Seq.HoldStep(3, 0);
        router.ChannelResolver = (_, _) => 1 << 3;
        router.NoteOn(NoteSource.Midi, 50, 100, 0);
        router.NoteOff(NoteSource.Midi, 50);
        rig.Seq.ReleaseStep(3);
        Assert.Equal(new[] { 50 }, rig.Seq.GetStep(3, 0).Notes.Select(n => n.Note).ToArray());
    }

    // ------------------------------------------------------------------ polyphony budget

    [Fact]
    public void BudgetDropsTheHighestChordNotesAndNeverExceedsTheLimit()
    {
        var e = Make(style: 3, budget: true);                           // 9TH = 5 notes x 3 oscillators (PAD1)
        e.NoteOn(0, 36, 100); Run(e);                                   // 15
        e.NoteOn(0, 62, 100); Run(e);                                   // 30
        e.NoteOn(0, 88, 100); Run(e);                                   // room for one note only
        Assert.True(e.OscillatorsUsed <= PolyphonyBudget.Limit, "used " + e.OscillatorsUsed);
        var g = GatedNotes(e);
        Assert.Contains(88, g);
        Assert.DoesNotContain(91, g);
        Assert.Equal(11, g.Length);
        Assert.Contains(36, g); Assert.Contains(50, g);                 // the first chords are untouched
        e.NoteOff(0, 88); e.NoteOff(0, 62); e.NoteOff(0, 36); Run(e);
        Assert.Empty(GatedNotes(e));
    }

    [Fact]
    public void BudgetOffKeepsTheFullChord()
    {
        var e = Make(style: 3, budget: false);
        for (int i = 0; i < 3; i++) e.NoteOn(0, 36 + 26 * i, 100);
        Run(e);
        Assert.Equal(15, GatedNotes(e).Length);
    }

    [Fact]
    public void UnisonChordIsLimitedToFourNotes()
    {
        var e = Make(style: 3, mode: VoiceMode.Unison);
        e.NoteOn(0, 60, 100); Run(e);
        Assert.Equal(new[] { 60, 64, 67, 71 }, GatedNotes(e));          // the 9th (highest) is dropped: 4 groups of 4 voices
        Assert.Equal(16, e.GetLayer(0).VoicesForTest.Count(v => v.Active && v.Gate));
    }

    // ------------------------------------------------------------------ zero allocations

    [Fact]
    public void ExpansionAndChordNotesDoNotAllocate()
    {
        var e = Make(style: 3, budget: true);
        e.SetParam(0, ParamId.ChordVoicing, 2); e.SetParam(0, ParamId.ChordInversion, 1);
        var layer = e.GetLayer(0);
        var buf = new float[256 * 2];
        var d = new int[8];
        void Cycle()
        {
            for (int n = 40; n < 80; n += 7)
            {
                ChordMapper.ExpandFor(e.Parameters, 0, n, d);
                layer.NoteOn(n, 90);
                layer.HoldToggle(n + 1, 90);
                e.Render(buf, 256);
                layer.NoteOff(n);
                layer.HoldToggle(n + 1, 90);
            }
            layer.ClearHolds(); layer.AllNotesOff();
        }
        Cycle(); Cycle();                                               // JIT warm-up
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 20; i++) Cycle();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    // ------------------------------------------------------------------ persistence / presets

    [Fact]
    public void DefaultsAreOffAndParametersAreNotLockable()
    {
        Assert.Equal(0f, ParamTable.Get(ParamId.ChordStyle).Default);
        Assert.Equal(16f, ParamTable.Get(ParamId.ChordStyle).Max);
        Assert.Equal(3f, ParamTable.Get(ParamId.ChordInversion).Max);
        Assert.Equal(6f, ParamTable.Get(GlobalParamId.ScaleType).Max);
        Assert.False(LockRules.IsLockable(ParamId.ChordStyle));
        Assert.False(LockRules.IsLockable(ParamId.ChordVoicing));
        Assert.False(LockRules.IsLockable(ParamId.ChordInversion));
    }

    private static PatternPalette ChordPalette()
    {
        var p = new PatternPalette("CHORDS");
        p.SetLayer(0, ParamId.ChordStyle, 11); p.SetLayer(0, ParamId.ChordVoicing, 2); p.SetLayer(0, ParamId.ChordInversion, 3);
        p.SetLayer(2, ParamId.ChordStyle, 4);
        p.SetGlobal(GlobalParamId.ScaleRoot, 9); p.SetGlobal(GlobalParamId.ScaleType, (float)ScaleType.MinorPentatonic);
        return p;
    }

    [Fact]
    public void PatternJsonRoundTripKeepsTheChordParameters()
    {
        var q = PatternJson.TryParse(PatternJson.Serialize(ChordPalette()))!;
        Assert.Equal((11f, 2f, 3f), (q.GetLayer(0, ParamId.ChordStyle), q.GetLayer(0, ParamId.ChordVoicing), q.GetLayer(0, ParamId.ChordInversion)));
        Assert.Equal(4f, q.GetLayer(2, ParamId.ChordStyle));
        Assert.Equal(0f, q.GetLayer(1, ParamId.ChordStyle));
        Assert.Equal(9f, q.GetGlobal(GlobalParamId.ScaleRoot));
        Assert.Equal((float)ScaleType.MinorPentatonic, q.GetGlobal(GlobalParamId.ScaleType));
        Assert.NotEqual(PatternFingerprint.Of(new PatternPalette("CHORDS")), PatternFingerprint.Of(ChordPalette()));
    }

    [Fact]
    public void ProjectFileRoundTripAndOldFilesLoadWithChordOff()
    {
        var proj = Project.CreateNew("Chords");
        Assert.True(proj.SetPalette(0, 0, ChordPalette()));
        string json = ProjectFile.Serialize(proj);

        var r = ProjectFile.Parse(json);
        Assert.True(r.Ok, r.Error);
        var q = r.Project!.GetPalette(0, 0);
        Assert.Equal(11f, q.GetLayer(0, ParamId.ChordStyle));
        Assert.Equal(3f, q.GetLayer(0, ParamId.ChordInversion));
        Assert.Equal(9f, q.GetGlobal(GlobalParamId.ScaleRoot));

        // an "old" file: no chord keys anywhere
        var root = JsonNode.Parse(json)!;
        foreach (var palette in root["palettes"]!.AsArray())
        {
            foreach (var layer in palette!["layers"]!.AsArray()!)
                foreach (var key in new[] { "ChordStyle", "ChordVoicing", "ChordInversion" }) layer!.AsObject().Remove(key);
            foreach (var key in new[] { "ScaleRoot", "ScaleType" }) palette["globals"]!.AsObject().Remove(key);
        }
        var old = ProjectFile.Parse(root.ToJsonString());
        Assert.True(old.Ok, old.Error);
        Assert.Empty(old.Warnings);
        var o = old.Project!.GetPalette(0, 0);
        for (int l = 0; l < 4; l++)
        {
            Assert.Equal(0f, o.GetLayer(l, ParamId.ChordStyle));
            Assert.Equal(0f, o.GetLayer(l, ParamId.ChordVoicing));
            Assert.Equal(0f, o.GetLayer(l, ParamId.ChordInversion));
        }
        Assert.Equal(0f, o.GetGlobal(GlobalParamId.ScaleRoot));
        Assert.Equal(0f, o.GetGlobal(GlobalParamId.ScaleType));
    }

    [Fact]
    public void LayerPresetsCarryTheChordSettings()
    {
        var p = new ParameterStore();
        p.Set(0, ParamId.ChordStyle, 6); p.Set(0, ParamId.ChordVoicing, 1); p.Set(0, ParamId.ChordInversion, 2);
        var preset = LayerPreset.Capture("CHORDY", p, 0);
        Assert.Contains(ParamId.ChordStyle, LayerPreset.SoundParams);
        var target = new ParameterStore();
        Assert.True(preset.ApplyTo(1, (l, id, v) => target.Set(l, id, v)));
        Assert.Equal((6f, 1f, 2f), (target.Get(1, ParamId.ChordStyle), target.Get(1, ParamId.ChordVoicing), target.Get(1, ParamId.ChordInversion)));
        Assert.True(preset.Matches(target, 1));
    }
}
