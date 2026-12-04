using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sambient.App.Controls;
using Sambient.App.Tips;
using Sambient.App.ViewModels;
using Sambient.App.Views;
using Sambient.Dsp.Flux;
using Sambient.Engine;
using Sambient.Seq;
using Xunit;
using Ctl = Avalonia.Controls.Control;

namespace Sambient.App.Tests;

/// <summary>
/// FLUXY in the layer panel: the seventh STRUCTURE, the SRC / LOOP / SUB OCT / ROOT controls, the relabelled knobs and their tooltips,
/// the WAV import flow and the project round trip. Headless; throw-away data / projects folders, master volume 0, transport never started.
/// </summary>
[Collection("headless-ui")]
public class FluxyUiTests
{
    private sealed class Rig : IDisposable
    {
        private readonly string _sandbox = Path.Combine(Path.GetTempPath(), "sambient-fluxui-" + Guid.NewGuid().ToString("N"));
        private readonly Dictionary<string, string?> _old = new();
        public readonly MainViewModel Vm;
        public readonly MainWindow Window;
        public string SandboxDir => _sandbox;

        public Rig()
        {
            foreach (var (k, v) in new[] { ("SAMBIENT_DATA_DIR", Path.Combine(_sandbox, "data")), ("SAMBIENT_PROJECTS_DIR", Path.Combine(_sandbox, "Documents", "Sambient")) })
            {
                _old[k] = Environment.GetEnvironmentVariable(k);
                Environment.SetEnvironmentVariable(k, v);
            }
            Directory.CreateDirectory(_sandbox);
            Vm = new MainViewModel();
            Vm.MasterKnob.Value = 0;
            Vm.UiScale = 100; Vm.DrawerOpen = true; Vm.SelectDrawer(0);
            Window = new MainWindow { DataContext = Vm, Width = 1280, Height = 840 };
            Window.Show();
            Layout();
        }

        public void Layout()
        {
            for (int i = 0; i < 4; i++) { Dispatcher.UIThread.RunJobs(); Window.UpdateLayout(); }
        }

        public void SetFluxy(int layer = 0)
        {
            Vm.SelectLayer(layer);
            Vm.StructureChoice.Selected = Vm.StructureChoice.Options[(int)Structure.Flux];
            Layout();
        }

        public string Wav(string name, double seconds, bool silent = false)
        {
            int rate = 32000, n = (int)(seconds * rate);
            string path = Path.Combine(_sandbox, name);
            using var fs = File.Create(path);
            using var w = new BinaryWriter(fs, Encoding.ASCII);
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)rate;
                double v = silent ? 0 : 0.4 * (Math.Sin(2 * Math.PI * 196 * t) + 0.4 * Math.Sin(4 * Math.PI * 196 * t)) * (0.7 + 0.3 * Math.Sin(2 * Math.PI * 0.4 * t));
                w.Write((short)(v * 30000));
            }
            return path;
        }

        /// <summary>Runs an async VM call to completion while pumping the UI thread (the continuation is posted back to it).</summary>
        public T Run<T>(Task<T> t)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (!t.IsCompleted && sw.Elapsed < TimeSpan.FromSeconds(30)) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); }
            Dispatcher.UIThread.RunJobs();
            Assert.True(t.IsCompleted, "import did not finish");
            return t.GetAwaiter().GetResult();
        }

        public void Dispose()
        {
            Window.Close();
            Vm.Dispose();
            foreach (var (k, v) in _old) Environment.SetEnvironmentVariable(k, v);
            try { Directory.Delete(_sandbox, true); } catch { /* best effort */ }
        }
    }

    private static Ctl Panel(Rig rig) => rig.Window.GetVisualDescendants().OfType<Ctl>().Single(c => c.Name == "FluxPanel");

    [AvaloniaFact]
    public void Flux_is_the_seventh_structure_everywhere_and_is_not_clamped_to_ATM2()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        Assert.Equal(7, vm.StructureChoice.Options.Count);
        Assert.Equal("FLXY", vm.StructureChoice.Options[6].Text);
        Assert.Equal(7, HelpTexts.StructureKeys.Length);
        Assert.Equal("flux", HelpTexts.StructureKeys[(int)Structure.Flux]);
        Assert.True(HelpTexts.Contains(vm.StructureChoice.Options[6].HelpId!));
        rig.SetFluxy();
        Assert.True(vm.IsFluxLayer);
        Assert.Equal((float)Structure.Flux, vm.ParamsForTest.GetBase(0, ParamId.Structure));
        Assert.Equal(6, vm.StructureIndex);
        // layer switch round trip keeps FLUXY (no clamp to 5 anywhere)
        vm.SelectLayer(1); rig.Layout();
        Assert.False(vm.IsFluxLayer);
        vm.SelectLayer(0); rig.Layout();
        Assert.True(vm.IsFluxLayer);
        Assert.Equal(6, vm.StructureChoice.Selected!.Value);
        // the layer strip names the structure and the source
        for (int i = 0; i < 12; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(40); }
        Assert.StartsWith("FLXY", vm.Strips[0].WaveText);
        Assert.Contains("BOW1", vm.Strips[0].WaveText);
    }

    [AvaloniaFact]
    public void The_panel_shows_only_on_a_fluxy_layer_and_stays_inside_the_window()
    {
        using var rig = new Rig();
        Assert.False(Panel(rig).IsEffectivelyVisible);
        rig.SetFluxy();
        var p = Panel(rig);
        Assert.True(p.IsEffectivelyVisible);
        Assert.True(p.Bounds.Width > 200 && p.Bounds.Height > 40, p.Bounds.ToString());
        var root = rig.Window.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "Root");
        Assert.True(root.Bounds.Height <= rig.Window.Bounds.Height + 0.5, $"root {root.Bounds.Height} > window {rig.Window.Bounds.Height}");
        Assert.True(root.Bounds.Width <= rig.Window.Bounds.Width + 0.5, $"root {root.Bounds.Width} > window {rig.Window.Bounds.Width}");
        var structure = rig.Window.GetVisualDescendants().OfType<ListBox>().First(l => ReferenceEquals(l.ItemsSource, rig.Vm.StructureChoice.Options));
        Assert.True(structure.Bounds.Right <= root.Bounds.Right, "the STRUCTURE row overflows");
        var win = rig.Window.GetVisualDescendants().OfType<ChoiceStepper>().First(c => ReferenceEquals(c.ItemsSource, rig.Vm.FluxSourceChoice.Options));
        Assert.True(win.Bounds.Width > 60);
        // the panel stays within the OSC border (not clipped to nothing): its right edge is left of the FILTER panel
        var filter = rig.Window.GetVisualDescendants().OfType<ListBox>().First(l => ReferenceEquals(l.ItemsSource, rig.Vm.Filters));
        Assert.True(p.TranslatePoint(new Avalonia.Point(p.Bounds.Width, 0), rig.Window)!.Value.X <= filter.TranslatePoint(new Avalonia.Point(0, 0), rig.Window)!.Value.X + 1);
        rig.Vm.SelectLayer(ParameterStore.NoiseLayerIndex); rig.Layout();
        Assert.False(Panel(rig).IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Knobs_are_relabelled_and_carry_the_fluxy_tooltips()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        Assert.Equal("WAVE", vm.WaveCaption);
        rig.SetFluxy();
        Assert.Equal("SUB WAVE", vm.WaveCaption);
        Assert.Equal("POSITION", vm.LayerKnobs[0].Label);
        Assert.Equal("SUB DET", vm.DetuneKnob.Label);
        Assert.Equal("SMP<>SUB", vm.BalanceKnob.Label);
        Assert.Equal("SCAN RATE", vm.ModRateKnob.Label);
        Assert.Equal("SCAN WIDTH", vm.ModDepthKnob.Label);
        Assert.Equal("MOD → SCAN", vm.ModCaption);
        Assert.True(vm.BalanceKnob.IsEnabled);
        Assert.Equal(("knob.harmonic.flux", "knob.pitch.flux", "knob.detune.flux", "knob.balance.flux", "knob.modrate.scan", "knob.moddepth.scan"),
            (vm.LayerKnobs[0].HelpId, vm.PitchKnob.HelpId, vm.DetuneKnob.HelpId, vm.BalanceKnob.HelpId, vm.ModRateKnob.HelpId, vm.ModDepthKnob.HelpId));
        foreach (var id in new[] { vm.LayerKnobs[0].HelpId, vm.PitchKnob.HelpId, vm.DetuneKnob.HelpId, vm.BalanceKnob.HelpId, vm.ModRateKnob.HelpId, vm.ModDepthKnob.HelpId })
            Assert.True(HelpTexts.Contains(id!), id);
        // back to a classic structure: everything is restored
        vm.StructureChoice.Selected = vm.StructureChoice.Options[(int)Structure.Pad1]; rig.Layout();
        Assert.Equal(("WAVE", "HARMONIC", "DETUNE", "BALANCE", "MOD RATE", "MOD DEPTH", "knob.harmonic"),
            (vm.WaveCaption, vm.LayerKnobs[0].Label, vm.DetuneKnob.Label, vm.BalanceKnob.Label, vm.ModRateKnob.Label, vm.ModDepthKnob.Label, vm.LayerKnobs[0].HelpId));
    }

    [AvaloniaFact]
    public void The_source_list_has_12_factory_names_then_U1_to_U8_and_every_entry_has_a_tooltip()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        rig.SetFluxy();
        var o = vm.FluxSourceChoice.Options;
        Assert.Equal(20, o.Count);
        Assert.Equal(FluxBank.FactoryIds.Select(i => i[2..]), o.Take(12).Select(x => x.Text));
        Assert.Equal(Enumerable.Range(1, 8).Select(u => $"U{u} —"), o.Skip(12).Select(x => x.Text));
        Assert.Equal(Enumerable.Range(1, 20), o.Select(x => x.Value));
        Assert.All(o, x => Assert.True(HelpTexts.Contains(x.HelpId!), x.HelpId));
        Assert.Equal(3, vm.FluxLoopChoice.Options.Count);
        Assert.Equal(new[] { -2, -1, 0, 1, 2 }, vm.FluxSubOctChoice.Options.Select(x => x.Value));
        Assert.All(vm.FluxLoopChoice.Options.Concat(vm.FluxSubOctChoice.Options), x => Assert.True(HelpTexts.Contains(x.HelpId!), x.HelpId));
        // choosing writes the layer parameters
        vm.FluxSourceChoice.Selected = o[6];
        vm.FluxLoopChoice.Selected = vm.FluxLoopChoice.Options[2];
        vm.FluxSubOctChoice.Selected = vm.FluxSubOctChoice.Options[0];
        var p = vm.ParamsForTest;
        Assert.Equal((7f, 2f, -2f), (p.GetBase(0, ParamId.FluxSource), p.GetBase(0, ParamId.FluxLoop), p.GetBase(0, ParamId.FluxSubOct)));
        Assert.Equal(1f, p.GetBase(1, ParamId.FluxSource));                  // other layers untouched
        vm.SelectLayer(1); vm.SelectLayer(0);
        Assert.Equal((7, 2, -2), (vm.FluxSourceChoice.Selected!.Value, vm.FluxLoopChoice.Selected!.Value, vm.FluxSubOctChoice.Selected!.Value));
        // a bank source finished loading: ROOT / info follow
        Assert.False(vm.FluxUserSelected);
    }

    [AvaloniaFact]
    public void Importing_a_wav_fills_the_selected_user_slot_shows_its_name_and_edits_the_root()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        rig.SetFluxy();
        bool ok = rig.Run(vm.ImportFluxWavAsync(rig.Wav("Dream Pad.wav", 2.5)));
        Assert.True(ok, vm.Status);
        rig.Layout();
        // a factory source was selected: the first empty slot (U1) took it and became the layer's source
        Assert.Equal(13f, vm.ParamsForTest.GetBase(0, ParamId.FluxSource));
        Assert.StartsWith("U1 DREAM", vm.FluxSourceChoice.Options[12].Text);
        Assert.True(vm.FluxUserSelected && vm.FluxUserFilled);
        Assert.Contains("root", vm.FluxInfo);
        Assert.InRange(vm.FluxRootChoice.Selected!.Value, 54, 56);          // 196 Hz = G3 (55), detected
        // ROOT and CLR are visible and usable now
        Assert.True(rig.Window.GetVisualDescendants().OfType<ChoiceStepper>().First(c => ReferenceEquals(c.ItemsSource, vm.FluxRootChoice.Options)).IsEffectivelyVisible);
        // ROOT edit re-analyses on the builder thread
        vm.FluxRootChoice.Selected = vm.FluxRootChoice.Options[48];
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (vm.Session.Project.GetUserFlux(1)!.RootMidi != 48f && sw.Elapsed < TimeSpan.FromSeconds(20)) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); }
        Assert.Equal(48f, vm.Session.Project.GetUserFlux(1)!.RootMidi);
        // a second import while U1 is selected replaces U1; with a factory source selected it goes to U2
        vm.FluxSourceChoice.Selected = vm.FluxSourceChoice.Options[0];
        Assert.True(rig.Run(vm.ImportFluxWavAsync(rig.Wav("two.wav", 1.5))));
        Assert.Equal(14f, vm.ParamsForTest.GetBase(0, ParamId.FluxSource));
        Assert.Equal(new[] { 1, 2 }, vm.Session.Project.UserFluxSlots);
        // CLR empties the selected slot only
        vm.ClearFluxSourceCommand.Execute(null);
        Assert.Equal(new[] { 1 }, vm.Session.Project.UserFluxSlots);
        Assert.Equal("U2 —", vm.FluxSourceChoice.Options[13].Text);
    }

    [AvaloniaFact]
    public void A_bad_file_reports_a_hungarian_error_in_the_status_line_and_changes_nothing()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        rig.SetFluxy();
        Assert.False(rig.Run(vm.ImportFluxWavAsync(rig.Wav("short.wav", 0.1))));
        Assert.Contains("túl rövid", vm.Status);
        Assert.False(rig.Run(vm.ImportFluxWavAsync(rig.Wav("silent.wav", 2, silent: true))));
        Assert.Contains("néma", vm.Status);
        string junk = Path.Combine(rig.SandboxDir, "junk.wav"); File.WriteAllBytes(junk, new byte[64]);
        Assert.False(rig.Run(vm.ImportFluxWavAsync(junk)));
        Assert.Contains("nem olvasható", vm.Status);
        Assert.Empty(vm.Session.Project.UserFluxSlots);
        Assert.Equal(1f, vm.ParamsForTest.GetBase(0, ParamId.FluxSource));
    }

    [AvaloniaFact]
    public void Factory_fluxy_presets_show_in_their_own_group_and_apply()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        vm.RebuildPresetRows();
        int hdr = vm.PresetRows.ToList().FindIndex(r => r.IsHeader && r.Text == "FLUXY");
        Assert.True(hdr > 0);
        var first = vm.PresetRows[hdr + 1];
        Assert.NotNull(first.Preset);
        Assert.True(vm.ApplyPreset(first.Preset!));
        rig.Layout();
        Assert.True(vm.IsFluxLayer);
        Assert.Equal(first.Preset!.Values[(int)ParamId.FluxSource], vm.ParamsForTest.GetBase(0, ParamId.FluxSource));
        Assert.Equal(first.Preset.Name, vm.Strips[0].PresetText);
        // not offered on the NOISE layer
        vm.SelectLayer(ParameterStore.NoiseLayerIndex); vm.RebuildPresetRows();
        Assert.DoesNotContain(vm.PresetRows, r => r.Text == "FLUXY");
    }

    [AvaloniaFact]
    public void A_project_with_a_user_source_round_trips_through_save_and_open()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        rig.SetFluxy();
        Assert.True(rig.Run(vm.ImportFluxWavAsync(rig.Wav("keep.wav", 2.0))));
        string json = ProjectFile.Serialize(vm.Session.Project);
        var r = ProjectFile.Parse(json);
        Assert.True(r.Ok, r.Error);
        Assert.Equal(new[] { 1 }, r.Project!.UserFluxSlots);
        Assert.Equal("KEEP", r.Project.GetUserFlux(1)!.Name);
    }
}
