using Sambient.Dsp.Wavetables;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.Tests;

/// <summary>Classic polyphony budget, arpeggiator DICE, user WAVE names and the pattern length in bars.</summary>
public class PolyphonyBudgetTests
{
    private const int Fs = 48000;
    private static readonly WavetableBank SharedBank = MakeBank();

    private static WavetableBank MakeBank()
    {
        var b = new WavetableBank();
        b.EnsureBuiltAsync(1).GetAwaiter().GetResult();
        return b;
    }

    private static AudioEngine Make(bool budget, Structure structure = Structure.Pad1)
    {
        var p = new ParameterStore();
        for (int l = 0; l < 3; l++)
        {
            p.Set(l, ParamId.Wave, 1); p.Set(l, ParamId.Attack, 0); p.Set(l, ParamId.Release, 120);
            p.Set(l, ParamId.Structure, (float)structure);
        }
        p.Set(3, ParamId.Release, 120);
        p.Set(GlobalParamId.ClassicBudget, budget ? 1 : 0);
        var e = new AudioEngine(Fs, p, SharedBank);
        e.Noise.EnsureBuiltAsync(1).GetAwaiter().GetResult();
        return e;
    }

    private static void Run(AudioEngine e, int frames = 256)
    {
        var buf = new float[frames * 2];
        e.Render(buf, frames);
    }

    private static int Gated(AudioEngine e, int layer)
        => layer == 3 ? e.NoiseLayer.VoicesForTest.Count(v => v.Active && v.Gate) : e.GetLayer(layer).VoicesForTest.Count(v => v.Active && v.Gate);

    [Theory]
    [InlineData(Structure.Drone1, 2)]
    [InlineData(Structure.Drone2, 2)]
    [InlineData(Structure.Pad1, 3)]
    [InlineData(Structure.Pad2, 3)]
    [InlineData(Structure.Atmos1, 3)]
    [InlineData(Structure.Atmos2, 2)]
    public void CostPerVoiceFollowsTheStructure(Structure s, int cost)
    {
        var e = Make(budget: false, s);
        e.NoteOn(0, 60, 100); e.NoteOn(0, 64, 100);
        Run(e);
        Assert.Equal(2 * cost, e.OscillatorsUsed);
        Assert.Equal(34, e.OscillatorLimit);
    }

    [Fact]
    public void UnisonCostsFourVoicesAndNoiseOneOscillator()
    {
        var e = Make(budget: false, Structure.Pad1);
        e.SetParam(0, ParamId.VoiceMode, (float)VoiceMode.Unison);
        e.NoteOn(0, 60, 100);
        e.NoteOn(3, 60, 100);
        Run(e);
        Assert.Equal(4 * 3 + 1, e.OscillatorsUsed);
    }

    [Fact]
    public void LowestPriorityLayerLosesNotesFirst()
    {
        var e = Make(budget: true);
        for (int n = 0; n < 8; n++) e.NoteOn(3, 40 + n, 100);          // L4: 8 oscillators
        for (int n = 0; n < 8; n++) e.NoteOn(0, 60 + n, 100);          // L1: 24
        Run(e);
        Assert.Equal(32, e.OscillatorsUsed);
        e.NoteOn(1, 72, 100);                                          // +3 = 35 -> one NOISE voice has to go
        Run(e);
        Assert.True(e.OscillatorsUsed <= 34);
        Assert.Equal(7, Gated(e, 3));
        Assert.Equal(8, Gated(e, 0));
        Assert.Equal(1, Gated(e, 1));
    }

    [Fact]
    public void ReleasingVoicesAreStolenBeforeHeldOnes()
    {
        var e = Make(budget: true);
        for (int n = 0; n < 8; n++) e.NoteOn(3, 40 + n, 100);
        e.NoteOff(3, 44);                                               // one NOISE voice is releasing
        for (int n = 0; n < 8; n++) e.NoteOn(0, 60 + n, 100);
        Run(e);
        Assert.Equal(7, Gated(e, 3));
        e.NoteOn(1, 72, 100);
        Run(e);
        Assert.Equal(7, Gated(e, 3));                                   // the releasing voice went, no held NOISE note was taken
        Assert.True(e.OscillatorsUsed <= 34);
    }

    [Fact]
    public void OnlyLayerStealsItsOldestNoteAndKeepsTheNewest()
    {
        var e = Make(budget: true);
        for (int n = 0; n < 11; n++) e.NoteOn(0, 50 + n, 100);         // 33
        Run(e);
        e.NoteOn(0, 90, 100);                                          // 36 -> the oldest (note 50) is dropped
        Run(e);
        var vs = e.GetLayer(0).VoicesForTest;
        Assert.True(e.OscillatorsUsed <= 34);
        Assert.DoesNotContain(vs, v => v.Active && v.Gate && v.Note == 50);
        Assert.Contains(vs, v => v.Active && v.Gate && v.Note == 90);
        Assert.Equal(11, Gated(e, 0));
    }

    [Fact]
    public void UnisonLayerLosesWholeGroups()
    {
        var e = Make(budget: true, Structure.Pad1);
        e.SetParam(0, ParamId.VoiceMode, (float)VoiceMode.Unison);
        for (int n = 0; n < 3; n++) e.NoteOn(0, 60 + n, 100);          // 3 x 12 = 36 > 34: the first group is silenced as a whole
        Run(e);
        Assert.Equal(8, Gated(e, 0));
        Assert.Equal(24, e.OscillatorsUsed);
    }

    [Fact]
    public void BudgetOffKeepsUnlimitedPolyphony()
    {
        var e = Make(budget: false);
        for (int n = 0; n < 8; n++) e.NoteOn(3, 40 + n, 100);
        for (int n = 0; n < 8; n++) e.NoteOn(0, 60 + n, 100);
        for (int n = 0; n < 8; n++) e.NoteOn(1, 60 + n, 100);
        Run(e);
        Assert.Equal(8, Gated(e, 3)); Assert.Equal(8, Gated(e, 0)); Assert.Equal(8, Gated(e, 1));
        Assert.Equal(8 + 48, e.OscillatorsUsed);
    }

    [Fact]
    public void EnforcementDoesNotAllocate()
    {
        var e = Make(budget: true);
        for (int n = 0; n < 8; n++) e.NoteOn(3, 40 + n, 100);
        for (int n = 0; n < 12; n++) e.NoteOn(0, 50 + n, 100);
        Run(e);
        e.Budget.Enforce();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 200; i++) { e.Budget.Enforce(); e.Budget.Count(); }
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void IsDeterministic()
    {
        int[] Play()
        {
            var e = Make(budget: true);
            for (int n = 0; n < 8; n++) e.NoteOn(3, 40 + n, 100);
            for (int n = 0; n < 14; n++) e.NoteOn(n % 3, 50 + n, 100);
            Run(e);
            return [Gated(e, 0), Gated(e, 1), Gated(e, 2), Gated(e, 3), e.OscillatorsUsed];
        }
        Assert.Equal(Play(), Play());
    }
}

public class ArpDiceTests
{
    private static List<int> Run(float probability, uint seed, int steps)
    {
        var a = new Arpeggiator { Type = ArpType.Up, StepQuarters = 0.25f, Bpm = 120, SampleRate = 48000, Probability = probability };
        a.Seed(seed);
        a.SetNotes(new[] { 60 }, new[] { 100 });
        a.Start();
        var notes = new List<int>();
        double step = a.StepSamples;
        long total = (long)(step * steps);
        for (long t = 0; t < total; t += 16)
        {
            while (a.TryNextEvent(out var ev)) if (ev.IsNoteOn) notes.Add((int)(t / step));
            a.Advance(16);
        }
        return notes;
    }

    [Fact]
    public void FullProbabilityPlaysEveryStep()
    {
        var n = Run(1f, 7, 400);
        Assert.InRange(n.Count, 399, 400);
    }

    [Fact]
    public void QuarterProbabilityPlaysAboutAQuarter()
    {
        var n = Run(0.25f, 12345, 4000);
        double ratio = n.Count / 4000.0;
        Assert.InRange(ratio, 0.22, 0.28);
    }

    [Fact]
    public void SeededSequenceIsDeterministicAndSeedDependent()
    {
        var a = Run(0.5f, 99, 300);
        var b = Run(0.5f, 99, 300);
        var c = Run(0.5f, 100, 300);
        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
    }

    [Fact]
    public void ControllerReadsTheLayerParameter()
    {
        var p = new ParameterStore();
        p.Set(0, ParamId.ArpProbability, 25);
        var e = new AudioEngine(48000, p, new WavetableBank());
        e.GetLayer(0).Modes.Sync();
        Assert.Equal(0.25f, e.GetLayer(0).Modes.Arp.Probability, 3);
        Assert.Equal(100f, ParamTable.Get(ParamId.ArpProbability).Default);
        Assert.Equal(25f, ParamTable.Clamp(ParamId.ArpProbability, 3));
    }
}

public class WaveNameAndPatternBarsTests
{
    [Fact]
    public void NamesAreValidatedNormalizedAndPersisted()
    {
        Assert.Equal("MY-W.01", Project.NormalizeWaveName(" my-w.01 "));
        Assert.Null(Project.NormalizeWaveName("ABC"));            // too short
        Assert.Null(Project.NormalizeWaveName("ABCDEFGHI"));      // too long
        Assert.Null(Project.NormalizeWaveName("AB CD"));          // space not allowed
        var proj = Project.CreateNew("T");
        Assert.True(proj.SetWaveName(3, "drift"));
        Assert.False(proj.SetWaveName(3, "DRIFT"));
        Assert.False(proj.SetWaveName(4, "no"));
        Assert.True(proj.SetWaveName(32, "LAST.ONE"));
        Assert.Equal("DRIFT", proj.GetWaveName(3));
        var back = ProjectFile.Parse(ProjectFile.Serialize(proj)).Project!;
        Assert.Equal("DRIFT", back.GetWaveName(3));
        Assert.Equal("LAST.ONE", back.GetWaveName(32));
        Assert.Null(back.GetWaveName(4));
        Assert.True(back.SetWaveName(3, ""));                      // reset
        Assert.Null(back.GetWaveName(3));
        Assert.Null(ProjectFile.Parse(ProjectFile.Serialize(back)).Project!.GetWaveName(3));
    }

    [Fact]
    public void RenamingMarksTheProjectDirty()
    {
        var proj = Project.CreateNew("T");
        proj.MarkClean();
        proj.SetWaveName(1, "SINEWAVE");
        Assert.True(proj.IsDirty);
    }

    [Fact]
    public void PatternBarsSurviveTheProjectFile()
    {
        var proj = Project.CreateNew("T");
        var pal = proj.GetPalette(4, 2);
        pal.PatternBars = 37;
        proj.SetPalette(4, 2, pal);
        var back = ProjectFile.Parse(ProjectFile.Serialize(proj)).Project!;
        Assert.Equal(37, back.GetPalette(4, 2).PatternBars);
        Assert.Equal(0, back.GetPalette(4, 3).PatternBars);
    }

    [Fact]
    public void PatternBarsAreCapturedInThePalette()
    {
        using var r = new SeqRig();
        r.Seq.PatternBars = 6;
        Assert.Equal(6, r.Seq.Capture().PatternBars);
        r.Seq.PatternBars = 9999;
        Assert.Equal(512, r.Seq.Capture().PatternBars);
    }

    [Fact]
    public void ChainSwitchesAtThePatternBarLength()
    {
        using var r = new SeqRig(waitForWaves: true);
        PatternPalette Pal(string name, int note, int bars)
        {
            var p = new PatternPalette(name) { PatternBars = bars };
            p.SetGlobal(GlobalParamId.Bpm, 120);
            p.SetGlobal(GlobalParamId.ReverbType, 0);
            for (int l = 0; l < 4; l++) { p.SetLayer(l, ParamId.SeqLength, 4); p.SetLayer(l, ParamId.StepNote, (float)StepNote.Quarter1_4); p.SetLayer(l, ParamId.Release, 20); }
            p.Tracks[0].Steps[0].Notes.Add(StepNoteData.Make(note, 100, 4));
            return p;
        }
        r.Seq.Bank.Save(4, 0, Pal("AAAA", 60, 2));      // a 2 s track cycle, but 2 bars = 4 s
        r.Seq.Bank.Save(4, 1, Pal("BBBB", 62, 0));
        r.Seq.SetChain([(4, 0), (4, 1)]);
        Assert.True(r.Seq.PlayChain());
        r.RenderSeconds(5);
        var sw = r.Of(SeqTapKind.PaletteSwitch);
        Assert.Equal(2, sw.Count);
        Assert.True(Math.Abs(sw[1].Sample - 4.0 * SeqRig.Fs) < 2, $"switch at {sw[1].Sample / (double)SeqRig.Fs:0.000} s");
    }
}
