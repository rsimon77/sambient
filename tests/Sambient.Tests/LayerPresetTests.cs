using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.Tests;

/// <summary>Layer presets (sound only), the factory library derived from the palettes, the user library file, modified detection.</summary>
public class LayerPresetTests
{
    private static string TempFile() => Path.Combine(Path.GetTempPath(), "sambient-lp-" + Guid.NewGuid().ToString("N"), "layer-presets.json");

    private static void Scribble(AudioEngine e, int layer)
    {
        e.SetParam(layer, ParamId.Wave, 5);
        e.SetParam(layer, ParamId.Harmonic, 99);
        e.SetParam(layer, ParamId.Cutoff, 44);
        e.SetParam(layer, ParamId.Resonance, 77);
        e.SetParam(layer, ParamId.Level, 50);
        e.SetParam(layer, ParamId.Pan, -20);
        e.SetParam(layer, ParamId.ReverbSend, 33);
        e.SetParam(layer, ParamId.Lfo1Shape, 7);
        e.SetParam(layer, ParamId.Lfo2Depth, 61);
        e.SetParam(layer, ParamId.VoiceMode, (float)VoiceMode.Mono);
        e.SetParam(layer, ParamId.Glide, 66);
        e.SetParam(layer, ParamId.Octave, 1);
        e.SetParam(layer, ParamId.TuningKey, 4);
        e.SetParam(layer, ParamId.ModDepth, 88);
    }

    [Fact]
    public void Capture_then_apply_changes_only_sound_parameters_and_leaves_the_sequence_alone()
    {
        using var rig = new SeqRig();
        var e = rig.Engine;
        Scribble(e, 0);
        var preset = LayerPreset.Capture("MY SOUND", e.Parameters, 0);
        Assert.Equal(LayerPresetKind.Synth, preset.Kind);

        // layer 2: other sound values, plus track settings and mute that a preset must not touch; and a sequence
        e.SetParam(1, ParamId.Cutoff, 10); e.SetParam(1, ParamId.Wave, 2);
        e.SetParam(1, ParamId.SeqLength, 7); e.SetParam(1, ParamId.RndStep, 3); e.SetParam(1, ParamId.StepNote, 5); e.SetParam(1, ParamId.Mute, 1);
        rig.Seq.SetStepNote(1, 0, 60); rig.Seq.SetStepNote(1, 3, 64);
        ulong before = PatternFingerprint.Of(rig.Seq.Capture());
        var other = new float[ParamTable.LayerParamCount];
        foreach (var id in Enum.GetValues<ParamId>()) other[(int)id] = e.Parameters.GetBase(1, id);

        Assert.True(preset.ApplyTo(1, (l, id, v) => e.SetParam(l, id, v)));

        foreach (var id in Enum.GetValues<ParamId>())
        {
            float got = e.Parameters.GetBase(1, id);
            if (Array.IndexOf(LayerPreset.SoundParams, id) >= 0) Assert.True(MathF.Abs(got - preset.Values[(int)id]) < 0.001f, id + " should follow the preset");
            else Assert.Equal(other[(int)id], got);                     // SeqLength, RndStep, StepNote, Mute
        }
        Assert.Equal(7, (int)e.Parameters.GetBase(1, ParamId.SeqLength));
        Assert.Equal(1, (int)e.Parameters.GetBase(1, ParamId.Mute));
        // the 4 sequence-defining parameters were saved with the fingerprint's palette (length / RND STEP / step note) - compare steps
        var after = rig.Seq.Capture();
        Assert.Equal(60, after.Tracks[1].Steps[0].Notes[0].Note);
        Assert.Equal(64, after.Tracks[1].Steps[3].Notes[0].Note);
        Assert.True(preset.Matches(e.Parameters, 1));
        Assert.NotEqual(0UL, before);
    }

    [Fact]
    public void Compatibility_synth_to_synth_and_noise_to_noise_only()
    {
        var p = new ParameterStore();
        var synth = LayerPreset.Capture("S", p, 1);
        var noise = LayerPreset.Capture("N", p, 3);
        Assert.Equal(LayerPresetKind.Noise, noise.Kind);
        foreach (int l in new[] { 0, 1, 2 }) { Assert.True(synth.IsCompatible(l)); Assert.False(noise.IsCompatible(l)); }
        Assert.False(synth.IsCompatible(3)); Assert.True(noise.IsCompatible(3));
        Assert.False(synth.IsCompatible(4)); Assert.False(synth.IsCompatible(-1));
        int writes = 0;
        Assert.False(synth.ApplyTo(3, (_, _, _) => writes++));
        Assert.False(noise.ApplyTo(0, (_, _, _) => writes++));
        Assert.Equal(0, writes);
        Assert.False(synth.Matches(p, 3));
    }

    [Fact]
    public void Applying_a_noise_preset_turns_unison_into_poly_and_skips_structure()
    {
        using var rig = new SeqRig();
        var vals = new float[ParamTable.LayerParamCount];
        foreach (var id in Enum.GetValues<ParamId>()) vals[(int)id] = ParamTable.Get(id).Default;
        vals[(int)ParamId.VoiceMode] = (float)VoiceMode.Unison;
        vals[(int)ParamId.Cutoff] = 20;
        var pre = new LayerPreset("NZ", LayerPresetKind.Noise, vals);
        Assert.True(pre.ApplyTo(3, (l, id, v) => rig.Engine.SetParam(l, id, v)));
        Assert.Equal((float)VoiceMode.Poly, rig.Engine.Parameters.GetBase(3, ParamId.VoiceMode));
        Assert.True(pre.Matches(rig.Engine.Parameters, 3));
    }

    [Fact]
    public void Drone_structure_keeps_the_presets_own_octave()
    {
        using var rig = new SeqRig();
        var vals = new float[ParamTable.LayerParamCount];
        foreach (var id in Enum.GetValues<ParamId>()) vals[(int)id] = ParamTable.Get(id).Default;
        vals[(int)ParamId.Structure] = (float)Structure.Drone1;
        vals[(int)ParamId.Octave] = 1;
        var pre = new LayerPreset("DR", LayerPresetKind.Synth, vals);
        pre.ApplyTo(0, (l, id, v) => rig.Engine.SetParam(l, id, v));
        Assert.Equal(1, (int)rig.Engine.Parameters.GetBase(0, ParamId.Octave));      // engine's DRONE -> -2 default came first
        Assert.True(pre.Matches(rig.Engine.Parameters, 0));
    }

    [Fact]
    public void Modified_detection_follows_any_sound_edit_but_not_track_settings()
    {
        var p = new ParameterStore();
        p.Set(0, ParamId.Cutoff, 40);
        var pre = LayerPreset.Capture("A", p, 0);
        Assert.True(pre.Matches(p, 0));
        p.Set(0, ParamId.SeqLength, 9); p.Set(0, ParamId.Mute, 1); p.Set(0, ParamId.StepNote, 3); p.Set(0, ParamId.RndStep, 2);
        Assert.True(pre.Matches(p, 0));                 // track settings are not part of the sound
        p.Set(0, ParamId.Cutoff, 41);
        Assert.False(pre.Matches(p, 0));
        p.Set(0, ParamId.Cutoff, 40);
        Assert.True(pre.Matches(p, 0));
        p.Set(0, ParamId.Lfo2Trig, 4);
        Assert.False(pre.Matches(p, 0));
    }

    [Fact]
    public void Factory_library_is_derived_from_the_64_palettes_without_duplicates_or_init_layers()
    {
        var f = LayerPresetLibrary.Factory;
        Assert.True(f.Count > 100 && f.Count <= 64 * 4, "count " + f.Count);
        Assert.All(f, p => { Assert.True(p.IsFactory); Assert.False(p.IsInit()); Assert.Contains(" · L", p.Name); });
        Assert.Equal(f.Count, f.Select(p => p.Name).Distinct().Count());
        for (int i = 0; i < f.Count; i++)
            for (int j = i + 1; j < f.Count; j++)
                Assert.False(f[i].SameSound(f[j]), $"{f[i].Name} == {f[j].Name}");
        Assert.Contains(f, p => p.Name == "DEEPDRFT · L1");
        Assert.Contains(f, p => p.Kind == LayerPresetKind.Noise);
        Assert.Contains(f, p => p.Kind == LayerPresetKind.Synth);
        // every entry reproduces its palette layer
        var pal = FactoryPresets.Get(0, 0)!;
        var first = f.First(p => p.Name == pal.Name.Trim() + " · L1");
        Assert.Equal(pal.GetLayer(0, ParamId.Cutoff), first.Values[(int)ParamId.Cutoff]);
        // the per-layer view only offers compatible entries
        var lib = new LayerPresetLibrary();
        Assert.All(lib.ForLayer(3), p => Assert.Equal(LayerPresetKind.Noise, p.Kind));
        Assert.All(lib.ForLayer(0), p => Assert.Equal(LayerPresetKind.Synth, p.Kind));
    }

    [Fact]
    public void User_library_persists_atomically_and_round_trips()
    {
        string path = TempFile();
        try
        {
            var p = new ParameterStore();
            p.Set(2, ParamId.Cutoff, 33); p.Set(2, ParamId.Structure, (float)Structure.Atmos2); p.Set(2, ParamId.Pan, -11);
            p.Set(3, ParamId.NoisePlayMode, 1);
            var lib = new LayerPresetLibrary(path);
            lib.AddUser("  WARM PAD  ", p, 2);
            lib.AddUser("SHOT", p, 3);
            Assert.True(File.Exists(path));
            Assert.False(File.Exists(path + ".tmp"));
            var again = LayerPresetLibrary.Load(path);
            Assert.Equal(2, again.User.Count);
            var warm = again.User.First(x => x.Name == "WARM PAD");
            Assert.Equal(LayerPresetKind.Synth, warm.Kind);
            Assert.False(warm.IsFactory);
            Assert.True(warm.Matches(p, 2));
            Assert.Equal(LayerPresetKind.Noise, again.User.First(x => x.Name == "SHOT").Kind);
            // same name + kind replaces; rename and delete
            p.Set(2, ParamId.Cutoff, 90);
            lib.AddUser("warm pad", p, 2);
            Assert.Equal(2, lib.User.Count);
            var renamed = lib.Rename(lib.User.First(x => x.Kind == LayerPresetKind.Synth), "COLD PAD");
            Assert.NotNull(renamed);
            Assert.True(lib.Delete(lib.User.First(x => x.Name == "SHOT")));
            var third = LayerPresetLibrary.Load(path);
            Assert.Single(third.User);
            Assert.Equal("COLD PAD", third.User[0].Name);
            Assert.Equal(90, third.User[0].Values[(int)ParamId.Cutoff]);
            Assert.Contains(third.ForLayer(0), x => x.Name == "COLD PAD");
        }
        finally { try { Directory.Delete(Path.GetDirectoryName(path)!, true); } catch { } }
    }

    [Fact]
    public void User_library_load_is_tolerant()
    {
        string path = TempFile();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            Assert.Empty(LayerPresetLibrary.Load(path).User);                 // missing
            File.WriteAllText(path, "{ not json");
            Assert.Empty(LayerPresetLibrary.Load(path).User);                 // corrupt
            File.WriteAllText(path, """
                { "Version": 1, "Presets": [
                  { "Name": "OK", "Kind": "Synth", "Values": { "Cutoff": 55, "Bogus": 3, "Pan": 999 } },
                  { "Name": "", "Kind": "Synth", "Values": { "Cutoff": 1 } },
                  { "Name": "NOKIND", "Kind": "Weird", "Values": {} },
                  { "Name": "NOVALUES", "Kind": "Noise" },
                  null,
                  { "Name": "NZ", "Kind": "noise", "Values": { "Cutoff": 12 } } ] }
                """);
            var lib = LayerPresetLibrary.Load(path);
            Assert.Equal(2, lib.User.Count);
            var ok = lib.User[0];
            Assert.Equal(55, ok.Values[(int)ParamId.Cutoff]);
            Assert.Equal(63, ok.Values[(int)ParamId.Pan]);                    // clamped
            Assert.Equal(ParamTable.Get(ParamId.Resonance).Default, ok.Values[(int)ParamId.Resonance]);   // missing -> default
            Assert.Equal(LayerPresetKind.Noise, lib.User[1].Kind);
            // an unwritable location never throws
            new LayerPresetLibrary("/dev/null/nope/x.json").Save();
        }
        finally { try { Directory.Delete(Path.GetDirectoryName(path)!, true); } catch { } }
    }

    [Fact]
    public void Preset_apply_is_click_free_the_layers_smooth_the_new_values()
    {
        // applying a preset mid-note goes through the parameter store like a knob move: no discontinuity larger than a normal knob jump
        using var rig = new SeqRig(waitForWaves: true);
        var e = rig.Engine;
        e.SetParam(0, ParamId.Cutoff, 120); e.SetParam(0, ParamId.Level, 90);
        e.NoteOn(0, 48, 100);
        rig.Render(4800);
        var p = new ParameterStore();
        p.Set(0, ParamId.Cutoff, 30); p.Set(0, ParamId.Level, 60); p.Set(0, ParamId.Resonance, 90);
        var pre = LayerPreset.Capture("DARK", p, 0);
        pre.ApplyTo(0, (l, id, v) => e.SetParam(l, id, v));
        var buf = new float[256 * 2];
        float prev = 0, maxStep = 0;
        for (int b = 0; b < 40; b++)
        {
            e.Render(buf, 256);
            for (int i = 0; i < 256; i++) { maxStep = MathF.Max(maxStep, MathF.Abs(buf[2 * i] - prev)); prev = buf[2 * i]; }
        }
        Assert.True(maxStep < 0.25f, "max sample step " + maxStep);
    }
}
