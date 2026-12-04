using System.Text;
using System.Text.Json;
using Sambient.Dsp.Flux;
using Sambient.Dsp.Wavetables;
using Sambient.Engine;
using Sambient.Seq;
using Xunit.Abstractions;

namespace Sambient.Tests;

/// <summary>
/// FLUXY stage 3 (persistence side): user WAV sources (<see cref="FluxUserLibrary"/>), the <c>fluxSources</c> project section, the stable
/// source ids in layers, and the factory FLUXY layer presets. All audio is generated into temp folders; nothing is committed or audible.
/// </summary>
public sealed class FluxUserTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "sambient-fluxuser-" + Guid.NewGuid().ToString("N"));
    private readonly ITestOutputHelper _out;

    public FluxUserTests(ITestOutputHelper output) { _out = output; Directory.CreateDirectory(_dir); }
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { /* best effort */ } }

    // ------------------------------------------------------------------ test audio

    /// <summary>A decaying harmonic tone with a little vibrato (clearly pitched), as a mono / stereo PCM16 WAV.</summary>
    private string Wav(string name, double seconds, int rate = 44100, double hz = 220.0, int channels = 1, double gain = 0.5, bool silent = false)
    {
        int n = (int)(seconds * rate);
        var pcm = new short[n * channels];
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)rate;
            double f = hz * (1 + 0.002 * Math.Sin(2 * Math.PI * 4.5 * t));
            double ph = 2 * Math.PI * hz * t + 0.002 * hz / 4.5 * (1 - Math.Cos(2 * Math.PI * 4.5 * t));
            double v = silent ? 0 : gain * (Math.Sin(ph) + 0.5 * Math.Sin(2 * ph) + 0.25 * Math.Sin(3 * ph)) / 1.75 * (0.6 + 0.4 * Math.Sin(2 * Math.PI * 0.3 * t));
            _ = f;
            for (int c = 0; c < channels; c++) pcm[i * channels + c] = (short)Math.Round(v * 32000 * (c == 1 ? 0.5 : 1));
        }
        string path = Path.Combine(_dir, name);
        using var fs = File.Create(path);
        using var w = new BinaryWriter(fs, Encoding.ASCII);
        int bytes = pcm.Length * 2;
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16); w.Write((short)1); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
        foreach (short s in pcm) w.Write(s);
        return path;
    }

    private static (Project P, FluxBank Bank, FluxUserLibrary Lib) Rig()
    {
        var p = Project.CreateNew("Flux");
        var bank = new FluxBank();
        var lib = new FluxUserLibrary(bank);
        lib.Bind(p).GetAwaiter().GetResult();
        return (p, bank, lib);
    }

    // ------------------------------------------------------------------ import pipeline

    [Fact]
    public async Task Import_mixes_to_mono_resamples_to_32k_analyses_and_stores_into_the_project()
    {
        var (p, bank, lib) = Rig();
        int changed = 0; bank.SlotChanged += _ => Interlocked.Increment(ref changed);
        string path = Wav("My Pad.wav", 2.5, rate: 44100, hz: 220, channels: 2);
        var r = await lib.ImportWavAsync(3, path);
        Assert.True(r.Ok, r.Error);
        Assert.Equal(1, changed);
        var src = bank.Get(FluxBank.FactoryCount + 3);
        Assert.NotNull(src);
        Assert.Equal("U:3", src!.Id);
        Assert.Equal(32000, src.SampleRate);
        Assert.True(src.Pitched);
        Assert.True(Math.Abs(src.RootMidi - 57.0) < 0.4, "root " + src.RootMidi);        // 220 Hz = A3
        var u = p.GetUserFlux(3);
        Assert.NotNull(u);
        Assert.Equal("MY PAD", u!.Name);
        Assert.Equal(32000, u.SampleRate);
        Assert.InRange(u.Frames, 79000, 81000);                                            // 2.5 s at 32 kHz
        Assert.True(p.IsDirty);
        Assert.Null(p.GetUserFlux(1));
    }

    [Fact]
    public async Task Import_uses_at_most_the_first_8_seconds()
    {
        var (p, _, lib) = Rig();
        var r = await lib.ImportWavAsync(1, Wav("long.wav", 12, rate: 32000));
        Assert.True(r.Ok, r.Error);
        Assert.Equal(8 * 32000, p.GetUserFlux(1)!.Frames);
    }

    [Fact]
    public async Task Bad_files_give_clear_hungarian_errors_and_change_nothing()
    {
        var (p, bank, lib) = Rig();
        string junk = Path.Combine(_dir, "junk.wav"); File.WriteAllBytes(junk, new byte[200]);
        var cases = new (string Path, string Expect)[]
        {
            (Wav("short.wav", 0.1), "túl rövid"),
            (Wav("silent.wav", 2.0, silent: true), "néma"),
            (junk, "nem olvasható"),
            (Path.Combine(_dir, "missing.wav"), "nem olvasható"),
        };
        foreach (var (path, expect) in cases)
        {
            var r = await lib.ImportWavAsync(2, path);
            Assert.False(r.Ok);
            Assert.Contains(expect, r.Error);
            Assert.Null(p.GetUserFlux(2));
            Assert.Null(bank.Get(FluxBank.FactoryCount + 2));
            _out.WriteLine(r.Error);
        }
        Assert.False(p.IsDirty);
        Assert.Contains("Érvénytelen", (await lib.ImportWavAsync(9, Wav("x.wav", 1))).Error);
    }

    [Fact]
    public async Task Root_can_be_edited_and_a_slot_cleared()
    {
        var (p, bank, lib) = Rig();
        Assert.True((await lib.ImportWavAsync(1, Wav("tone.wav", 2.0))).Ok);
        Assert.Null(await lib.SetRootAsync(1, 48));
        Assert.Equal(48f, p.GetUserFlux(1)!.RootMidi);
        Assert.Equal(48f, bank.Get(13)!.RootMidi);
        lib.Clear(1);
        Assert.Null(p.GetUserFlux(1)); Assert.Null(bank.Get(13));
        Assert.NotNull(await lib.SetRootAsync(1, 50));        // empty slot: an error text, no exception
    }

    [Fact]
    public async Task An_explicit_root_wins_over_the_detected_one()
    {
        var (p, bank, lib) = Rig();
        var r = await lib.ImportWavAsync(4, Wav("tone.wav", 2.0), root: 60f);
        Assert.True(r.Ok, r.Error);
        Assert.Equal(60f, p.GetUserFlux(4)!.RootMidi);
        Assert.Equal(60f, bank.Get(16)!.RootMidi);
    }

    // ------------------------------------------------------------------ project file

    [Fact]
    public async Task Project_round_trip_keeps_user_sources_and_rebuilds_the_same_analysis()
    {
        var (p, bank, lib) = Rig();
        Assert.True((await lib.ImportWavAsync(2, Wav("alpha.wav", 2.0, hz: 196))).Ok);
        Assert.True((await lib.ImportWavAsync(8, Wav("omega.wav", 1.5, hz: 330, channels: 2))).Ok);
        string json = ProjectFile.Serialize(p);
        using (var doc = JsonDocument.Parse(json))
        {
            var arr = doc.RootElement.GetProperty("fluxSources");
            Assert.Equal(2, arr.GetArrayLength());
            Assert.Equal(2, arr[0].GetProperty("slot").GetInt32());
            Assert.Equal("ALPHA", arr[0].GetProperty("name").GetString());
            Assert.Equal(32000, arr[0].GetProperty("sampleRate").GetInt32());
        }
        var r = ProjectFile.Parse(json);
        Assert.True(r.Ok, r.Error);
        Assert.Empty(r.Warnings);
        var q = r.Project!;
        Assert.Equal(new[] { 2, 8 }, q.UserFluxSlots);
        foreach (int slot in new[] { 2, 8 })
        {
            var a = p.GetUserFlux(slot)!; var b = q.GetUserFlux(slot)!;
            Assert.Equal(a.Name, b.Name); Assert.Equal(a.RootMidi, b.RootMidi, 3); Assert.Equal(a.SampleRate, b.SampleRate);
            Assert.True(a.Pcm.AsSpan().SequenceEqual(b.Pcm));
        }
        // a second bank bound to the reloaded project rebuilds the same sources (the analysis is deterministic)
        var bank2 = new FluxBank();
        await new FluxUserLibrary(bank2).Bind(q);
        foreach (int slot in new[] { 2, 8 })
        {
            var s1 = bank.Get(12 + slot)!; var s2 = bank2.Get(12 + slot)!;
            Assert.Equal(s1.Id, s2.Id); Assert.Equal(s1.RootMidi, s2.RootMidi, 3); Assert.Equal(s1.FrameCount, s2.FrameCount);
            Assert.True(s1.SliceStarts.SequenceEqual(s2.SliceStarts));
        }
        Assert.Null(bank2.Get(13));
        // writing again gives identical text
        Assert.Equal(json, ProjectFile.Serialize(q));
    }

    [Fact]
    public void Projects_without_user_sources_stay_free_of_the_new_section()
    {
        string json = ProjectFile.Serialize(Project.CreateNew("Plain"));
        Assert.DoesNotContain("fluxSources", json);
        Assert.DoesNotContain("\"fluxSource\"", json);        // no FLUXY layer, no id string
        var r = ProjectFile.Parse(json);
        Assert.True(r.Ok);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Project!.UserFluxSlots);
    }

    [Fact]
    public void Damaged_flux_entries_are_skipped_with_a_warning()
    {
        string json = ProjectFile.Serialize(Project.CreateNew("X"));
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => (object)p.Value.Clone());
        root["fluxSources"] = new object[]
        {
            new Dictionary<string, object> { ["slot"] = 1, ["name"] = "BAD", ["sampleRate"] = 32000, ["root"] = 60, ["data"] = "!!!notbase64" },
            new Dictionary<string, object> { ["slot"] = 99, ["name"] = "SLOT", ["sampleRate"] = 32000, ["data"] = "AAAA" },
            new Dictionary<string, object> { ["slot"] = 2, ["name"] = "TINY", ["sampleRate"] = 32000, ["root"] = 60, ["data"] = Convert.ToBase64String(new byte[20]) },
        };
        var r = ProjectFile.Parse(JsonSerializer.Serialize(root));
        Assert.True(r.Ok);
        Assert.Equal(3, r.Warnings.Count(w => w.Contains("FLUXY")));
        Assert.Empty(r.Project!.UserFluxSlots);
    }

    // ------------------------------------------------------------------ source ids

    [Fact]
    public void Slot_ids_round_trip_and_unknown_ids_are_zero()
    {
        for (int i = 1; i <= FluxBank.SlotCount; i++) Assert.Equal(i, FluxBank.SlotOfId(FluxBank.SlotId(i)));
        Assert.Equal("F:BOW1", FluxBank.SlotId(1)); Assert.Equal("U:1", FluxBank.SlotId(13)); Assert.Equal("U:8", FluxBank.SlotId(20));
        Assert.Null(FluxBank.SlotId(0)); Assert.Null(FluxBank.SlotId(21));
        foreach (string bad in new[] { "", "F:BOW9", "U:0", "U:9", "U:x", "X:1", "U:-1" }) Assert.Equal(0, FluxBank.SlotOfId(bad));
        Assert.Equal(0, FluxBank.SlotOfId(null));
    }

    private static PatternPalette FluxPalette(int source, Structure st = Structure.Flux)
    {
        var pal = new PatternPalette("FLX");
        pal.SetLayer(0, ParamId.Structure, (float)st);
        pal.SetLayer(0, ParamId.FluxSource, source);
        return pal;
    }

    [Fact]
    public void A_fluxy_layer_names_its_source_and_the_id_wins_when_reading()
    {
        string json = PatternJson.Serialize(FluxPalette(7));
        Assert.Contains("\"fluxSource\": \"F:BELL\"", json);
        var back = PatternJson.TryParse(json)!;
        Assert.Equal(7f, back.GetLayer(0, ParamId.FluxSource));
        // the id is authoritative: edit it and the slot number follows
        var warnings = new List<string>();
        var viaId = PatternJson.TryParse(json.Replace("F:BELL", "F:TINE"), warnings)!;
        Assert.Equal(11f, viaId.GetLayer(0, ParamId.FluxSource));
        Assert.Empty(warnings);
        // a user slot id
        var user = PatternJson.TryParse(PatternJson.Serialize(FluxPalette(15)))!;
        Assert.Equal(15f, user.GetLayer(0, ParamId.FluxSource));
        Assert.Contains("\"fluxSource\": \"U:3\"", PatternJson.Serialize(FluxPalette(15)));
    }

    [Fact]
    public void Non_fluxy_layers_and_old_files_carry_no_id_and_load_unchanged()
    {
        Assert.DoesNotContain("\"fluxSource\"", PatternJson.Serialize(FluxPalette(5, Structure.Pad1)));
        // an old file: numeric FluxSource only (stage 1/2 format), no id
        string old = PatternJson.Serialize(FluxPalette(5)).Replace("\"fluxSource\": \"F:BREATH\"", "\"x\": 0");
        var pal = PatternJson.TryParse(old)!;
        Assert.Equal(5f, pal.GetLayer(0, ParamId.FluxSource));
        Assert.Equal((float)Structure.Flux, pal.GetLayer(0, ParamId.Structure));
    }

    [Fact]
    public void An_unknown_source_id_warns_and_falls_back_to_the_default_source()
    {
        string json = PatternJson.Serialize(FluxPalette(7)).Replace("F:BELL", "F:BOW99");
        var warnings = new List<string>();
        var pal = PatternJson.TryParse(json, warnings)!;
        Assert.Equal(1f, pal.GetLayer(0, ParamId.FluxSource));
        Assert.Single(warnings);
        Assert.Contains("F:BOW99", warnings[0]);
        // through the project file the warning reaches the load result
        var proj = Project.CreateNew("W");
        proj.SetPalette(1, 1, FluxPalette(7));
        string pj = ProjectFile.Serialize(proj).Replace("F:BELL", "F:BOW99");
        Assert.Contains(ProjectFile.Parse(pj).Warnings, w => w.Contains("F:BOW99"));
    }

    [Fact]
    public void A_layer_pointing_at_a_missing_user_source_warns_once_per_slot()
    {
        var proj = Project.CreateNew("M");
        proj.SetPalette(1, 1, FluxPalette(15));
        proj.SetPalette(1, 2, FluxPalette(15));
        proj.SetPalette(1, 3, FluxPalette(13));
        var r = ProjectFile.Parse(ProjectFile.Serialize(proj));
        Assert.True(r.Ok);
        Assert.Equal(1, r.Warnings.Count(w => w.Contains("U3")));
        Assert.Equal(1, r.Warnings.Count(w => w.Contains("U1")));
    }

    // ------------------------------------------------------------------ factory presets

    [Fact]
    public void Factory_fluxy_presets_are_well_formed()
    {
        var f = FluxyPresets.All;
        Assert.InRange(f.Count, 6, 8);
        Assert.Equal(f.Count, f.Select(p => p.Name).Distinct().Count());
        foreach (var p in f)
        {
            Assert.True(p.IsFactory); Assert.Equal(LayerPresetKind.Synth, p.Kind);
            Assert.StartsWith("FLUXY · ", p.Name);
            Assert.True(p.Name.Length <= LayerPresetLibrary.NameMax, p.Name);
            Assert.Equal((float)Structure.Flux, p.Values[(int)ParamId.Structure]);
            int src = (int)p.Values[(int)ParamId.FluxSource];
            Assert.InRange(src, 1, FluxBank.FactoryCount);
            Assert.False(p.IsInit());
        }
        Assert.True(f.Select(p => p.Values[(int)ParamId.FluxSource]).Distinct().Count() >= 6);
        // offered on synth layers, not on the NOISE layer, and after the palette presets
        Assert.Contains(f[0], new LayerPresetLibrary().ForLayer(0));
        Assert.DoesNotContain(f[0], new LayerPresetLibrary().ForLayer(ParameterStore.NoiseLayerIndex));
        // applying one sets the structure and source
        var store = new ParameterStore();
        Assert.True(f[1].ApplyTo(0, (l, id, v) => store.Set(l, id, v)));
        Assert.Equal((float)Structure.Flux, store.GetBase(0, ParamId.Structure));
        Assert.True(f[1].Matches(store, 0));
    }

    private static readonly WavetableBank Waves = MakeWaves();
    private static WavetableBank MakeWaves() { var b = new WavetableBank(); b.EnsureBuiltAsync(1).GetAwaiter().GetResult(); return b; }

    private static (double Rms, double Peak) Loudness(IFluxSourceProvider flux, LayerPreset preset, int note)
    {
        var p = new ParameterStore();
        preset.ApplyTo(0, (l, id, v) => p.Set(l, id, v));
        var e = new AudioEngine(48000, p, Waves, flux: flux);
        e.NoteOn(0, note, 100);
        var buf = new float[512 * 2];
        double sum = 0; long n = 0; float peak = 0;
        for (int done = 0; done < 48000 * 8; done += 512)
        {
            Array.Clear(buf); e.Render(buf, 512);
            if (done < 48000 * 3) continue;
            for (int i = 0; i < 1024; i++) { sum += (double)buf[i] * buf[i]; peak = Math.Max(peak, Math.Abs(buf[i])); n++; }
        }
        return (20 * Math.Log10(Math.Max(Math.Sqrt(sum / n), 1e-9)), 20 * Math.Log10(Math.Max(peak, 1e-9)));
    }

    [Fact]
    public async Task Factory_fluxy_presets_sound_and_sit_at_a_consistent_level()
    {
        var bank = new FluxBank(); await bank.LoadFactoryAsync();
        var bad = new List<string>();
        foreach (var preset in FluxyPresets.All)
        {
            var (rms, peak) = Loudness(bank, preset, 48);
            _out.WriteLine($"{preset.Name,-26} RMS {rms:F1} dBFS  peak {peak:F1} dBFS");
            if (rms is < -30 or > -20) bad.Add($"{preset.Name}: RMS {rms:F1}");
            if (peak > -2) bad.Add($"{preset.Name}: peak {peak:F1}");
        }
        Assert.True(bad.Count == 0, string.Join("; ", bad));
    }
}
