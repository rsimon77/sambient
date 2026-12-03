using Avalonia.Headless.XUnit;
using Sambient.App.Controls;
using Sambient.App.ViewModels;
using Sambient.Engine;
using Sambient.Seq;
using Xunit;

namespace Sambient.App.Tests;

/// <summary>The spectrum analyzer maths and the layer-preset view model (headless, on a throw-away data folder, master volume 0).</summary>
[Collection("headless-ui")]
public class SpectrumAndPresetTests
{
    private const int Fs = 48000;

    private static float[] Sine(double hz, double amp, int n = SpectrumModel.FftSize)
    {
        var x = new float[n];
        for (int i = 0; i < n; i++) x[i] = (float)(amp * Math.Sin(2 * Math.PI * hz * i / Fs));
        return x;
    }

    private static int Nearest(SpectrumModel m, double hz)
    {
        int best = 0;
        for (int p = 1; p < SpectrumModel.Points; p++) if (Math.Abs(Math.Log(m.FreqHz[p] / hz)) < Math.Abs(Math.Log(m.FreqHz[best] / hz))) best = p;
        return best;
    }

    [Fact]
    public void A_sine_peaks_at_its_frequency_with_the_right_level()
    {
        var m = new SpectrumModel();
        m.Update(Sine(1000, 0.5), Fs);
        int p = Nearest(m, 1000);
        Assert.InRange(m.Raw[p], -7.5f, -4.5f);                  // 0.5 amplitude = -6 dBFS (1/6-octave band + scalloping)
        int top = Array.IndexOf(m.Raw, m.Raw.Max());
        Assert.InRange(m.FreqHz[top], 900, 1120);
        Assert.True(m.Raw[Nearest(m, 100)] < -60f);
        Assert.True(m.Raw[Nearest(m, 10000)] < -60f);
        // a full-scale sine reads about 0 dB
        m.Reset(); m.Update(Sine(440, 1.0), Fs);
        Assert.InRange(m.Raw.Max(), -2f, 0f);
        // low frequencies stay resolved (narrower than a bin: interpolated)
        m.Reset(); m.Update(Sine(60, 0.5), Fs);
        int lo = Array.IndexOf(m.Raw, m.Raw.Max());
        Assert.InRange(m.FreqHz[lo], 50, 72);
    }

    [Fact]
    public void Silence_and_short_windows_stay_at_the_floor_and_the_axis_is_log_spaced()
    {
        var m = new SpectrumModel();
        m.Update(new float[SpectrumModel.FftSize], Fs);
        Assert.All(m.Raw, v => Assert.Equal(SpectrumModel.FloorDb, v));
        m.Update(new float[100], Fs);                               // shorter than the FFT: zero padded, no exception
        Assert.Equal(20, m.FreqHz[0], 6);
        Assert.Equal(20000, m.FreqHz[^1], 3);
        double r = m.FreqHz[1] / m.FreqHz[0];
        for (int p = 2; p < SpectrumModel.Points; p++) Assert.Equal(r, m.FreqHz[p] / m.FreqHz[p - 1], 6);
        Assert.Equal(0.0, SpectrumModel.FreqToX(20), 9);
        Assert.Equal(1.0, SpectrumModel.FreqToX(20000), 9);
    }

    [Fact]
    public void Ballistics_rise_fast_fall_slowly_and_the_peak_line_holds_then_decays()
    {
        var m = new SpectrumModel();
        var tone = Sine(1000, 0.5);
        var silence = new float[SpectrumModel.FftSize];
        int p = Nearest(m, 1000);
        m.Update(tone, Fs);
        float target = m.Raw[p];
        for (int i = 0; i < 4; i++) m.Update(tone, Fs);
        Assert.True(m.Level[p] > target - 3f, "attack: 5 frames reach the target");
        float top = m.Level[p];
        m.Update(silence, Fs);
        Assert.True(m.Level[p] < top && m.Level[p] > top - 15f, "release is gradual");
        float afterOne = m.Level[p];
        for (int i = 0; i < 10; i++) m.Update(silence, Fs);
        Assert.True(m.Level[p] < afterOne);
        Assert.True(m.Peak[p] >= top - 0.01f, "peak is held for ~1 s");
        for (int i = 0; i < 120; i++) m.Update(silence, Fs);
        Assert.True(m.Peak[p] < top - 20f, "peak decays after the hold");
        Assert.True(m.Peak[p] >= m.Level[p]);
        for (int i = 0; i < 200; i++) m.Update(silence, Fs);
        Assert.True(m.Peak[p] < SpectrumModel.FloorDb + 0.5f);
    }

    [Fact]
    public void Model_update_allocates_nothing()
    {
        var m = new SpectrumModel();
        var tap = new SpectrumTap();
        tap.Write(Sine(2000, 0.4, 8192));
        m.Update(tap, Fs);                                          // warm-up (JIT, first prepare)
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) m.Update(tap, Fs);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    // ------------------------------------------------------------------ presets in the view model

    private sealed class Rig : IDisposable
    {
        private readonly string _sandbox = Path.Combine(Path.GetTempPath(), "sambient-lp-ui-" + Guid.NewGuid().ToString("N"));
        private readonly Dictionary<string, string?> _old = new();
        public MainViewModel Vm { get; }
        public string LibPath => Path.Combine(_sandbox, "layer-presets.json");

        public Rig()
        {
            foreach (var (k, v) in new[] { ("SAMBIENT_DATA_DIR", Path.Combine(_sandbox, "data")), ("SAMBIENT_PROJECTS_DIR", Path.Combine(_sandbox, "Documents")) })
            {
                _old[k] = Environment.GetEnvironmentVariable(k);
                Environment.SetEnvironmentVariable(k, v);
            }
            Vm = new MainViewModel();
            Vm.MasterKnob.Value = 0;
            Vm.UseLayerPresetLibrary(new LayerPresetLibrary(LibPath));
        }

        public void Dispose()
        {
            Vm.Dispose();
            foreach (var (k, v) in _old) Environment.SetEnvironmentVariable(k, v);
            try { Directory.Delete(_sandbox, true); } catch { }
        }
    }

    [AvaloniaFact]
    public void Applying_a_factory_preset_loads_the_sound_marks_the_project_dirty_and_edits_show_as_modified()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        vm.SelectLayer(1);
        Assert.Equal("—", vm.PresetDisplayText);
        Assert.Contains(vm.PresetRows, r => r.IsHeader && r.Text == "FACTORY");
        var row = vm.PresetRows.First(r => r.IsPreset);
        Assert.True(row.Preset!.IsCompatible(1));
        vm.Session.Project.GetType();                               // (session exists)
        Assert.True(vm.ApplyPreset(row.Preset));
        Assert.Equal(row.Text, vm.PresetDisplayText);
        Assert.Same(row.Preset, vm.CurrentPreset);
        Assert.Equal(row.Text, vm.Strips[1].PresetText);
        Assert.Equal("—", vm.Strips[0].PresetText);
        Assert.True(vm.Session.IsDirty);
        Assert.Equal(row.Preset.Values[(int)ParamId.Cutoff], vm.LayerKnobs[1].Value, 3);          // the editor shows the new sound
        Assert.False(vm.IsPresetModified);
        vm.LayerKnobs[1].Value = vm.LayerKnobs[1].Value > 60 ? 20 : 100;
        for (int i = 0; i < 6; i++) vm.Tick();
        Assert.True(vm.IsPresetModified);
        Assert.EndsWith("•", vm.PresetDisplayText);
        Assert.EndsWith("•", vm.Strips[1].PresetText);
        // another palette forgets the remembered presets
        vm.SelectLayer(1);
        Assert.NotNull(vm.CurrentPreset);
    }

    [AvaloniaFact]
    public void A_preset_only_applies_to_a_compatible_layer_and_the_list_follows_the_layer()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        vm.SelectLayer(0);
        var synth = vm.PresetRows.First(r => r.IsPreset).Preset!;
        int synthRows = vm.PresetRows.Count;
        vm.SelectLayer(3);
        Assert.False(vm.ApplyPreset(synth));
        Assert.All(vm.PresetRows.Where(r => r.IsPreset), r => Assert.Equal(LayerPresetKind.Noise, r.Preset!.Kind));
        Assert.NotEqual(synthRows, vm.PresetRows.Count);
        vm.StepPreset(1);                                            // first noise preset
        Assert.Equal(LayerPresetKind.Noise, vm.CurrentPreset!.Kind);
        vm.SelectLayer(0);
        Assert.Null(vm.CurrentPreset);                               // per layer
    }

    [AvaloniaFact]
    public void Filter_stepping_and_user_preset_save_rename_delete()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        vm.SelectLayer(2);
        vm.PresetFilter = "zzzz-no-such";
        Assert.Empty(vm.PresetRows);
        var some = LayerPresetLibrary.Factory.First(p => p.Kind == LayerPresetKind.Synth);
        vm.PresetFilter = some.Name[..4].ToLowerInvariant();
        Assert.Contains(vm.PresetRows, r => r.IsPreset);
        Assert.All(vm.PresetRows.Where(r => r.IsPreset), r => Assert.Contains(some.Name[..4], r.Text, StringComparison.OrdinalIgnoreCase));
        vm.PresetFilter = "";

        vm.LayerKnobs[1].Value = 37;
        var saved = vm.SaveLayerAsPreset("MY PAD");
        Assert.NotNull(saved);
        Assert.Same(saved, vm.CurrentPreset);
        Assert.True(vm.CanRenamePreset);
        Assert.Equal("USER", vm.PresetRows[0].Text);
        Assert.True(File.Exists(rig.LibPath));
        Assert.Single(LayerPresetLibrary.Load(rig.LibPath).User);
        vm.StepPreset(-1);                                           // away from it (user presets follow the factory ones) ...
        Assert.NotSame(saved, vm.CurrentPreset);
        Assert.False(vm.RenameCurrentPreset("X"));                   // factory: cannot be renamed
        Assert.False(vm.DeleteCurrentPreset());
        vm.StepPreset(1);
        Assert.Equal("MY PAD", vm.CurrentPreset!.Name);
        Assert.True(vm.RenameCurrentPreset("MY PAD 2"));
        Assert.Equal("MY PAD 2", vm.PresetDisplayText);
        Assert.Equal("MY PAD 2", LayerPresetLibrary.Load(rig.LibPath).User[0].Name);
        Assert.True(vm.DeleteCurrentPreset());
        Assert.Null(vm.CurrentPreset);
        Assert.Empty(LayerPresetLibrary.Load(rig.LibPath).User);
        Assert.Null(vm.SaveLayerAsPreset("   "));
    }

    [AvaloniaFact]
    public void The_spectrum_source_is_switchable_and_persisted()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        Assert.False(vm.SpectrumMaster);
        Assert.Equal("LAYER", vm.SpectrumSourceText);
        Assert.Equal("spectrum.source.layer", vm.SpectrumSourceHelpId);
        vm.SpectrumMaster = true;
        Assert.Equal("MASTER", vm.SpectrumSourceText);
        int f = vm.SpectrumFrame;
        vm.Tick();
        Assert.True(vm.SpectrumFrame > f);
        vm.DrawerMaximized = true;                                   // the analyzer is not computed while hidden
        f = vm.SpectrumFrame;
        vm.Tick();
        Assert.Equal(f, vm.SpectrumFrame);
        vm.DrawerMaximized = false;
        var path = Sambient.Control.AppDataPaths.File("settings.json");
        vm.Dispose();
        Assert.True(Sambient.App.Settings.AppSettings.Load(path).SpectrumMaster);
    }
}
