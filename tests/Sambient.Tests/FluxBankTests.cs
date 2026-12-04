using Sambient.Dsp;
using Sambient.Dsp.Flux;
using Sambient.Dsp.Wavetables;
using Sambient.Engine;
using Sambient.FluxTool;
using Xunit.Abstractions;

namespace Sambient.Tests;

/// <summary>
/// FLUXY stage 2: the source bank (<see cref="FluxBank"/>), the <c>factory.bin</c> pack and the 12 synthesised factory sources.
/// Regenerate the pack with <c>dotnet run -c Release --project tools/FluxPack</c>.
/// </summary>
public class FluxBankTests
{
    private const int MaxPackBytes = 4 * 1024 * 1024;
    private readonly ITestOutputHelper _out;
    public FluxBankTests(ITestOutputHelper output) { _out = output; }

    private static string PackPath()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "Sambient.slnx"))) d = d.Parent;
        return Path.Combine(d?.FullName ?? throw new InvalidOperationException("Sambient.slnx not found"), "src", "Sambient.Dsp", "Flux", "factory.bin");
    }

    private static readonly Lazy<(List<FluxPackEntry> Entries, float[][] Audio)> Generated = new(() => FluxFactory.Build());

    private static List<FluxPackEntry> Committed()
    {
        var e = FluxPackFormat.Read(File.ReadAllBytes(PackPath()), out string? err);
        Assert.True(e != null, err);
        return e!;
    }

    // ------------------------------------------------------------------ the pack file

    [Fact]
    public void Committed_pack_matches_the_generator()
    {
        byte[] committed = File.ReadAllBytes(PackPath());
        byte[] generated = FluxPackFormat.Write(Generated.Value.Entries);
        Assert.True(committed.AsSpan().SequenceEqual(generated),
            "src/Sambient.Dsp/Flux/factory.bin is stale: run `dotnet run -c Release --project tools/FluxPack`");
    }

    [Fact]
    public void Generator_is_deterministic()
    {
        var again = FluxFactory.Build().Entries;
        Assert.True(FluxPackFormat.Write(again).AsSpan().SequenceEqual(FluxPackFormat.Write(Generated.Value.Entries)));
    }

    [Fact]
    public void Pack_stays_inside_the_size_budget()
    {
        long size = new FileInfo(PackPath()).Length;
        _out.WriteLine($"factory.bin = {size} bytes ({size / 1024.0 / 1024.0:F2} MB)");
        Assert.True(size <= MaxPackBytes, $"factory.bin is {size} bytes, the budget is {MaxPackBytes}");
    }

    [Fact]
    public void Pack_is_embedded_in_the_Dsp_assembly()
    {
        using var s = typeof(FluxBank).Assembly.GetManifestResourceStream(FluxBank.ResourceName);
        Assert.NotNull(s);
        using var ms = new MemoryStream(); s!.CopyTo(ms);
        Assert.True(ms.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(PackPath())), "the embedded resource differs from the committed pack: rebuild");
    }

    [Fact]
    public void Pack_format_round_trips_and_rejects_bad_input()
    {
        var e = new List<FluxPackEntry> { new("F:A", "A", 61.5f, 32000, [1, -2, 32767, -32768, 0]), new("U:1", "B", 60f, 22050, []) };
        var bytes = FluxPackFormat.Write(e);
        var back = FluxPackFormat.Read(bytes, out var err);
        Assert.Null(err);
        Assert.Equal(2, back!.Count);
        Assert.Equal(("F:A", "A", 61.5f, 32000), (back[0].Id, back[0].Name, back[0].RootMidi, back[0].SampleRate));
        Assert.Equal(e[0].Pcm, back[0].Pcm);
        Assert.Empty(back[1].Pcm);

        Assert.Null(FluxPackFormat.Read("XXXX\u0001\0\0\0"u8, out err)); Assert.NotNull(err);
        var wrongVersion = (byte[])bytes.Clone(); wrongVersion[4] = 9;
        Assert.Null(FluxPackFormat.Read(wrongVersion, out err)); Assert.Contains("version", err);
        Assert.Null(FluxPackFormat.Read(bytes.AsSpan(0, bytes.Length - 3), out err)); Assert.NotNull(err);
        Assert.Null(FluxPackFormat.Read(bytes.AsSpan(0, 5), out err)); Assert.NotNull(err);
    }

    // ------------------------------------------------------------------ the 12 sources

    [Fact]
    public void Factory_ids_are_frozen_and_match_the_generator()
    {
        Assert.Equal(["F:BOW1", "F:BOW2", "F:PLUCK", "F:HARP", "F:BREATH", "F:REED", "F:BELL", "F:GLASS", "F:CHOIR", "F:VOWEL", "F:TINE", "F:DUST"], FluxBank.FactoryIds);
        Assert.Equal(FluxBank.FactoryIds, FluxFactory.Specs.Select(s => s.Id).ToArray());
        Assert.Equal(FluxBank.FactoryIds, Committed().Select(e => e.Id).ToArray());
        for (int i = 1; i <= 12; i++) { Assert.Equal(FluxBank.FactoryIds[i - 1], FluxBank.IdOf(i)); Assert.Equal(i, FluxBank.IndexOf(FluxBank.IdOf(i))); }
        Assert.Null(FluxBank.IdOf(0)); Assert.Null(FluxBank.IdOf(13)); Assert.Equal(0, FluxBank.IndexOf("F:NOPE")); Assert.Equal(0, FluxBank.IndexOf(null));
    }

    [Fact]
    public void Sources_have_sane_names_lengths_levels_and_no_dc()
    {
        foreach (var e in Committed())
        {
            Assert.True(e.Name.Length is >= 1 and <= 8 && e.Name == e.Name.ToUpperInvariant() && e.Id == "F:" + e.Name, e.Id);
            var x = FluxPackFormat.ToFloat(e.Pcm);
            double sec = x.Length / (double)e.SampleRate;
            Assert.True(sec is >= 2.0 and <= 5.0, $"{e.Name}: {sec:F2} s");
            Assert.Equal(32000, e.SampleRate);
            double peak = x.Max(Math.Abs), mean = x.Average(v => (double)v);
            Assert.InRange(20 * Math.Log10(peak), -3.2, -2.8);          // peak around -3 dBFS, never clipped
            Assert.True(Math.Abs(mean) < 1e-3, $"{e.Name}: DC {mean}");
            Assert.True(e.Pcm.All(v => v is > short.MinValue and < short.MaxValue), e.Name + " clips");
            Assert.True(Math.Abs(x[0]) < 0.01 && Math.Abs(x[^1]) < 0.01, e.Name + ": no fades at the ends");
        }
    }

    [Fact]
    public void Every_source_passes_the_analyzer_and_pitched_ones_are_detected_with_the_right_root()
    {
        var specs = FluxFactory.Specs;
        foreach (var e in Committed())
        {
            var spec = specs.Single(s => s.Id == e.Id);
            var x = FluxPackFormat.ToFloat(e.Pcm);
            // stored root (what the bank uses)
            Assert.True(FluxAnalyzer.TryBuild(x, e.SampleRate, e.Id, e.Name, e.RootMidi, out var withRoot, out var err1), $"{e.Name}: {err1}");
            Assert.Equal(e.RootMidi, withRoot!.RootMidi);
            // detection without a stored root
            Assert.True(FluxAnalyzer.TryBuild(x, e.SampleRate, e.Id, e.Name, null, out var detected, out var err2), $"{e.Name}: {err2}");
            _out.WriteLine($"{e.Name,-7} stored root {e.RootMidi,5:F1}  detected {detected!.RootMidi,6:F2}  pitched {detected.Pitched}");
            Assert.Equal(spec.Pitched, detected.Pitched);
            if (spec.Pitched && spec.RootDetects)
                Assert.True(Math.Abs(detected.RootMidi - e.RootMidi) * 100 < 15.0, $"{e.Name}: detected {detected.RootMidi}, stored {e.RootMidi}");
            Assert.Equal(spec.Root, e.RootMidi);
        }
    }

    // ------------------------------------------------------------------ the bank

    [Fact]
    public void Bank_returns_null_until_a_slot_is_published_and_for_any_bad_index()
    {
        var bank = new FluxBank();
        for (int i = -1; i <= 22; i++) Assert.Null(bank.Get(i));
        Assert.Equal(0, bank.FactoryReady);
    }

    [Fact]
    public async Task Bank_loads_the_embedded_factory_pack_off_the_calling_thread()
    {
        var bank = new FluxBank();
        var changed = new List<int>();
        bank.SlotChanged += i => { lock (changed) changed.Add(i); };
        var sw = System.Diagnostics.Stopwatch.StartNew();
        await bank.LoadFactoryAsync();
        _out.WriteLine($"factory bank: decode + analyse 12 sources in {sw.ElapsedMilliseconds} ms (background builder thread)");
        Assert.Equal(12, bank.FactoryReady);
        for (int i = 1; i <= 12; i++)
        {
            var s = bank.Get(i);
            Assert.NotNull(s);
            Assert.Equal(FluxBank.IdOf(i), s!.Id);
            Assert.Equal(FluxSource.SliceCount + 1, s.SliceStarts.Length);
            Assert.Null(bank.ErrorOf(i));
        }
        for (int i = 13; i <= 20; i++) Assert.Null(bank.Get(i));
        lock (changed) Assert.Equal(Enumerable.Range(1, 12), changed.OrderBy(v => v));
    }

    [Fact]
    public async Task Bank_reports_a_broken_pack_and_keeps_returning_null()
    {
        var bank = new FluxBank();
        await bank.LoadFactoryAsync(new MemoryStream("not a pack"u8.ToArray()));
        Assert.Equal(0, bank.FactoryReady);
        Assert.Null(bank.Get(1));
        Assert.NotNull(bank.ErrorOf(1));
    }

    [Fact]
    public async Task Bank_skips_a_source_missing_from_the_pack_without_disturbing_the_others()
    {
        var entries = Committed().Where(e => e.Id != "F:HARP").Reverse().ToList();   // reordered on purpose: slots follow ids, not positions
        var bank = new FluxBank();
        await bank.LoadFactoryAsync(new MemoryStream(FluxPackFormat.Write(entries)));
        Assert.Equal(11, bank.FactoryReady);
        Assert.Null(bank.Get(4)); Assert.NotNull(bank.ErrorOf(4));
        Assert.Equal("F:PLUCK", bank.Get(3)!.Id); Assert.Equal("F:BREATH", bank.Get(5)!.Id);
    }

    [Fact]
    public void User_slots_are_empty_and_the_seam_publishes_atomically()
    {
        var bank = new FluxBank();
        var tone = BuiltInFluxProvider.Instance.Tone;
        int seen = 0; bank.SlotChanged += i => seen = i;
        bank.SetUser(3, tone);
        Assert.Same(tone, bank.Get(15)); Assert.Equal(15, seen);
        bank.SetUser(3, null);
        Assert.Null(bank.Get(15));
        Assert.Throws<ArgumentOutOfRangeException>(() => bank.SetUser(0, tone));
        Assert.Throws<ArgumentOutOfRangeException>(() => bank.SetUser(9, tone));
    }

    [Fact]
    public async Task Get_is_allocation_free_and_safe_while_slots_are_swapped()
    {
        var bank = new FluxBank(); await bank.LoadFactoryAsync();
        var tone = BuiltInFluxProvider.Instance.Tone;
        for (int i = 0; i < 100; i++) bank.Get(1 + i % 20);   // warm
        long before = GC.GetAllocatedBytesForCurrentThread();
        long sum = 0;
        for (int i = 0; i < 200000; i++) if (bank.Get(1 + i % 20) != null) sum++;
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.True(sum > 0);

        using var stop = new CancellationTokenSource();
        var swapper = Task.Run(() => { while (!stop.IsCancellationRequested) { bank.SetUser(1, tone); bank.SetUser(1, null); } });
        for (int i = 0; i < 200000; i++) { var s = bank.Get(13); Assert.True(s == null || ReferenceEquals(s, tone)); }
        stop.Cancel(); await swapper;
    }

    // ------------------------------------------------------------------ engine

    private static readonly WavetableBank Waves = MakeWaves();
    private static WavetableBank MakeWaves() { var b = new WavetableBank(); b.EnsureBuiltAsync(1).GetAwaiter().GetResult(); return b; }

    private static float[] Render(IFluxSourceProvider flux, int source, int note, int frames, float balance = 0f)
    {
        var p = new ParameterStore();
        p.Set(0, ParamId.Structure, (float)Structure.Flux);
        p.Set(0, ParamId.Wave, 1); p.Set(0, ParamId.Attack, 0); p.Set(0, ParamId.Release, 40); p.Set(0, ParamId.FilterType, 0);
        p.Set(0, ParamId.Balance, balance); p.Set(0, ParamId.Level, 100); p.Set(0, ParamId.FluxSource, source);
        var e = new AudioEngine(48000, p, Waves, flux: flux);
        e.NoteOn(0, note, 100);
        var o = new float[frames]; var buf = new float[512 * 2];
        for (int done = 0; done < frames; done += 512) { Array.Clear(buf); e.Render(buf, 512); for (int i = 0; i < 512 && done + i < frames; i++) o[done + i] = buf[2 * i]; }
        return o;
    }

    [Fact]
    public async Task Engine_plays_every_factory_source_from_the_bank_and_falls_back_to_the_sub_for_an_empty_slot()
    {
        var bank = new FluxBank();
        // not loaded yet: the layer plays its sub oscillator alone (whatever BALANCE says), never garbage
        var early = Render(bank, 1, 60, 9600);
        Assert.True(early.All(float.IsFinite) && Math.Sqrt(early.Average(v => (double)v * v)) > 0.01);
        await bank.LoadFactoryAsync();
        for (int slot = 1; slot <= 12; slot++)
        {
            var y = Render(bank, slot, 60, 24000);
            Assert.True(y.All(float.IsFinite), "slot " + slot);
            double rms = Math.Sqrt(y.Skip(4800).Average(v => (double)v * v));
            Assert.True(rms > 0.005, $"slot {slot} ({FluxBank.IdOf(slot)}) is silent: rms {rms}");
        }
        var empty = Render(bank, 15, 60, 9600);             // an empty user slot behaves like "no source": sub only
        Assert.True(empty.SequenceEqual(early), "an empty slot must sound exactly like an unloaded one");
    }

    /// <summary>
    /// Pitch of the fundamental by spectral peak (Hann window, zero padded, parabolic interpolation) within +-60 cents of <paramref name="note"/>;
    /// robust for breathy and bright sounds where autocorrelation is not. <paramref name="levelDb"/> = the peak against the strongest bin.
    /// </summary>
    private static double FundamentalCents(float[] x, double t0, double t1, int note, int fs, out double levelDb)
    {
        int a = (int)(t0 * fs), n = (int)(t1 * fs) - a; const int N = 65536;
        var re = new double[N]; var im = new double[N];
        for (int i = 0; i < n; i++) re[i] = x[a + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / n));
        Distinct.Fft(re, im);
        var mag = new double[N / 2];
        for (int k = 1; k < N / 2; k++) mag[k] = Math.Sqrt(re[k] * re[k] + im[k] * im[k]);
        double hz0 = Kit.Hz(note), best = 0; int bk = 0;
        int lo = (int)(hz0 * Math.Pow(2, -60 / 1200.0) * N / fs), hi = (int)(hz0 * Math.Pow(2, 60 / 1200.0) * N / fs) + 1;
        for (int k = Math.Max(2, lo); k <= hi; k++) if (mag[k] > best) { best = mag[k]; bk = k; }
        double ym = Math.Log(mag[bk - 1] + 1e-30), y0 = Math.Log(mag[bk] + 1e-30), yp = Math.Log(mag[bk + 1] + 1e-30);
        double d = 0.5 * (ym - yp) / (ym - 2 * y0 + yp);
        levelDb = 20 * Math.Log10(mag.Max() / Math.Max(best, 1e-30));
        return 1200 * Math.Log2((bk + d) * fs / N / hz0);
    }

    [Fact]
    public async Task Pitched_factory_sources_play_at_the_right_pitch_through_the_engine()
    {
        var bank = new FluxBank(); await bank.LoadFactoryAsync();
        foreach (int slot in new[] { 1, 3, 5, 6, 11 })
        {
            var s = bank.Get(slot)!;
            int note = (int)Math.Round(s.RootMidi) + 7;          // a fifth above the root
            var y = Render(bank, slot, note, 48000);
            double cents = FundamentalCents(y, 0.3, 0.9, note, 48000, out double levelDb);
            Assert.True(levelDb > -30.0, $"{s.Name}: no clear fundamental ({levelDb:F1} dB below the strongest component)");
            Assert.True(Math.Abs(cents) < 8.0, $"{s.Name}: {cents:F1} cents");
        }
    }
}
