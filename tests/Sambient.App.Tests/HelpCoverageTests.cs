using System.Text;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Sambient.App.Controls;
using Sambient.App.Tips;
using Sambient.App.ViewModels;
using Sambient.App.Views;
using Sambient.Engine;
using Xunit;
using Ctl = Avalonia.Controls.Control;

[assembly: AvaloniaTestApplication(typeof(Sambient.App.Tests.TestAppBuilder))]

namespace Sambient.App.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<Sambient.App.App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true });
}

/// <summary>
/// Every interactive control has a tooltip topic that exists in the Hungarian store, the context-dependent topics follow the state,
/// and no topic is empty. The headless tests run on a throw-away data / projects folder (never the user's real ones) with the
/// master volume at 0 and never start the transport.
/// </summary>
[Collection("headless-ui")]
public class HelpCoverageTests
{
    // ------------------------------------------------------------------ (a) static: referenced ids exist

    private static string RepoRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "Sambient.slnx"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("Sambient.slnx not found above " + AppContext.BaseDirectory);
    }

    [Fact]
    public void Every_store_topic_has_a_title_and_a_body()
    {
        Assert.True(HelpTexts.Hungarian.Count > 300, "expected the full topic set, got " + HelpTexts.Hungarian.Count);
        var bad = HelpTexts.Hungarian.Where(kv => string.IsNullOrWhiteSpace(kv.Value.Title) || string.IsNullOrWhiteSpace(kv.Value.Body))
            .Select(kv => kv.Key).ToList();
        Assert.True(bad.Count == 0, "empty title / body: " + string.Join(", ", bad));
        for (int i = 1; i <= 32; i++) Assert.True(HelpTexts.Contains("wave." + i), "wave." + i);
        for (int i = 1; i <= 8; i++) Assert.True(HelpTexts.Contains("noise." + i), "noise." + i);
        Assert.Equal(24, HelpTexts.Hungarian.Keys.Count(k => k.StartsWith("lfoshape.")));
        Assert.Equal(17, HelpTexts.Hungarian.Keys.Count(k => k.StartsWith("assign.")));
    }

    [Fact]
    public void Every_topic_referenced_in_axaml_and_code_exists()
    {
        string src = Path.Combine(RepoRoot(), "src", "Sambient.App");
        var prefixes = HelpTexts.Hungarian.Keys.Select(k => k.Split('.')[0]).Distinct().ToHashSet();
        var missing = new List<string>();
        int found = 0;

        var axamlRef = new Regex(@"Help\.(?:Header)?Topic=""([^""{][^""]*)""");
        foreach (var f in Directory.EnumerateFiles(src, "*.axaml", SearchOption.AllDirectories).Where(f => !f.Contains("/obj/") && !f.Contains("/bin/")))
            foreach (Match m in axamlRef.Matches(File.ReadAllText(f)))
            {
                found++;
                if (!HelpTexts.Contains(m.Groups[1].Value)) missing.Add($"{Path.GetFileName(f)}: {m.Groups[1].Value}");
            }

        // string literals in code that look like topic ids (known prefix, dotted, no interpolation / trailing dot)
        var codeRef = new Regex(@"(?<![\w$.])""([a-z]+(?:\.[a-z0-9]+)+)""");
        foreach (var f in Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
                     .Where(f => !f.Contains("/obj/") && !f.Contains("/bin/") && !Path.GetFileName(f).StartsWith("HelpTexts")))
            foreach (Match m in codeRef.Matches(File.ReadAllText(f)))
            {
                string id = m.Groups[1].Value;
                if (!prefixes.Contains(id.Split('.')[0])) continue;
                found++;
                if (!HelpTexts.Contains(id)) missing.Add($"{Path.GetFileName(f)}: {id}");
            }
        Assert.True(found > 100, "scan found only " + found + " topic references");
        Assert.True(missing.Count == 0, "unknown topic ids:\n" + string.Join("\n", missing.Distinct()));
    }

    // ------------------------------------------------------------------ regression: nothing may jump

    private static void Settle(Rig rig)
    {
        for (int i = 0; i < 4; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); rig.Layout(); }
    }

    [AvaloniaFact]
    public void The_window_content_fits_without_page_scrolling_at_100_percent()
    {
        using var rig = new Rig();
        Settle(rig);
        var root = rig.Window.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "Root");
        Assert.True(root.Bounds.Height <= rig.Window.Bounds.Height + 0.5, $"root {root.Bounds.Height} > window {rig.Window.Bounds.Height}");
        Assert.True(root.Bounds.Width <= rig.Window.Bounds.Width + 0.5, $"root {root.Bounds.Width} > window {rig.Window.Bounds.Width}");
        // no scroll viewer outside the drawer: the page has none, and no drawer tab scrolls at this size unless its content is taller
        var drawer = rig.Window.GetVisualDescendants().OfType<Border>().First(b => b.Name == "Drawer");
        foreach (var sv in rig.Window.GetVisualDescendants().OfType<ScrollViewer>()
                     .Where(x => x.IsEffectivelyVisible && !x.GetVisualAncestors().Any(a => a is ListBox or ComboBox or TextBox)))
            Assert.Contains(sv, drawer.GetVisualDescendants().OfType<ScrollViewer>());
    }

    [AvaloniaFact]
    public void SelectingAPaletteOrLayer_DoesNotMoveTheLayoutOrScrollTheDrawer()
    {
        using var rig = new Rig();
        rig.Window.Height = 560;                           // small window: the drawer panels have to scroll internally
        var drawer = rig.Window.GetVisualDescendants().OfType<Border>().First(b => b.Name == "Drawer");
        foreach (int tab in new[] { 0, 2, 3, 7 })           // STEPS, PATTERNS, SONG, KEYBOARD (the roll never scrolls)
        {
            rig.Vm.SelectDrawer(tab);
            Settle(rig);
            var sv = drawer.GetVisualDescendants().OfType<ScrollViewer>().First(x => x.IsEffectivelyVisible);
            foreach (var act in new Action[] { () => rig.Vm.Slots[2].ClickCommand.Execute(null), () => rig.Vm.SelectLayer(2), () => rig.Vm.SelectLayer(0) })
            {
                sv.Offset = new Avalonia.Vector(0, 40);
                Settle(rig);
                double before = sv.Offset.Y;
                double drawerTop = drawer.Bounds.Y, drawerH = drawer.Bounds.Height;
                act();
                Settle(rig);
                // (a requested offset beyond the end is re-clamped when the content grows: that is not a jump)
                Assert.True(sv.Offset.Y == Math.Min(40, Math.Max(0, sv.Extent.Height - sv.Viewport.Height)), $"tab {tab}: offset {before} -> {sv.Offset.Y} (extent {sv.Extent.Height}, viewport {sv.Viewport.Height})");
                Assert.Equal(drawerTop, drawer.Bounds.Y);
                Assert.Equal(drawerH, drawer.Bounds.Height);
            }
        }
    }

    [AvaloniaFact]
    public void The_drawer_selection_and_the_ui_scale_are_persisted()
    {
        using var rig = new Rig();
        rig.Vm.UiScale = 135;
        rig.Vm.SelectDrawer(4);
        Assert.Equal(4, rig.Vm.SelectedDrawer);
        Assert.False(rig.Vm.PianoRollView);
        rig.Vm.SelectDrawer(1);
        Assert.True(rig.Vm.PianoRollView);
        rig.Vm.ShowStepsViewCommand.Execute(null);
        Assert.Equal(0, rig.Vm.SelectedDrawer);
        rig.Vm.SelectDrawer(7);
        Assert.True(rig.Vm.KeyboardVisible);
        rig.Vm.ZoomInCommand.Execute(null);
        Assert.Equal(150, rig.Vm.UiScale);
        rig.Vm.ZoomInCommand.Execute(null);
        Assert.Equal(150, rig.Vm.UiScale);
        rig.Vm.ZoomResetCommand.Execute(null);
        Assert.Equal(100, rig.Vm.UiScale);
        rig.Vm.ZoomOutCommand.Execute(null);
        Assert.Equal(90, rig.Vm.UiScale);
        var f = Sambient.Control.AppDataPaths.File("settings.json");
        rig.Vm.Dispose();                                   // saves the settings
        var saved = Sambient.App.Settings.AppSettings.Load(f);
        Assert.Equal("keyboard", saved.DrawerTab);
        Assert.Equal(90, saved.UiScale);
    }

    [AvaloniaFact]
    public void A_touched_parameter_shows_on_the_lcd_and_then_falls_back()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        for (int i = 0; i < 70; i++) vm.Tick();            // (the rig's VOL = 0 touched the display)
        Assert.False(vm.LcdTouched);
        Assert.Contains("BPM", vm.LcdLine2);
        vm.LayerKnobs[1].Value = vm.LayerKnobs[1].Value > 60 ? 40 : 90;   // CUTOFF
        Assert.True(vm.LcdTouched);
        Assert.StartsWith("CUTOFF", vm.LcdLine2);
        for (int i = 0; i < 70; i++) vm.Tick();
        Assert.False(vm.LcdTouched);
        var other = vm.StructureChoice.Options[vm.StructureChoice.Selected!.Value == 2 ? 3 : 2];
        vm.StructureChoice.Selected = other;
        Assert.True(vm.LcdTouched);
        Assert.Contains(other.Text, vm.LcdLine2);
    }

    // ------------------------------------------------------------------ headless rig

    private sealed class Rig : IDisposable
    {
        private readonly string _sandbox;
        private readonly Dictionary<string, string?> _oldEnv = new();
        public MainViewModel Vm { get; }
        public MainWindow Window { get; }

        public Rig()
        {
            _sandbox = Path.Combine(Path.GetTempPath(), "sambient-help-" + Guid.NewGuid().ToString("N"));
            foreach (var (k, v) in new[] { ("SAMBIENT_DATA_DIR", Path.Combine(_sandbox, "data")), ("SAMBIENT_PROJECTS_DIR", Path.Combine(_sandbox, "Documents", "Sambient")) })
            {
                _oldEnv[k] = Environment.GetEnvironmentVariable(k);
                Environment.SetEnvironmentVariable(k, v);        // BEFORE the view model: settings / projects of the user stay untouched
            }
            Vm = new MainViewModel();
            Vm.MasterKnob.Value = 0;
            Vm.UiScale = 100; Vm.DrawerOpen = true; Vm.SelectDrawer(0);      // the settings file is shared between the rigs of a run
            Window = new MainWindow { DataContext = Vm, Width = 1280, Height = 800 };
            Window.Show();
            Layout();
        }

        public void Layout()
        {
            for (int i = 0; i < 3; i++) Window.UpdateLayout();
        }

        /// <summary>Every panel exists in the tree (hidden ones are collapsed); the coverage walk selects each drawer tab in turn.</summary>
        public void ExpandAll()
        {
            Vm.SelectDrawer(0);
            Layout();
        }

        public void Dispose()
        {
            Window.Close();
            Vm.Dispose();
            foreach (var (k, v) in _oldEnv) Environment.SetEnvironmentVariable(k, v);
            try { Directory.Delete(_sandbox, true); } catch { /* best effort */ }
        }
    }

    // ------------------------------------------------------------------ (b) every visible interactive control has a tooltip

    private static bool IsInteractive(Ctl c)
    {
        switch (c)
        {
            case RepeatButton: return false;                              // spinner / scrollbar internals
            case Button or ToggleButton or ComboBox or NumericUpDown or Knob or PianoRollControl or PianoKeyboard: break;
            case TextBox: break;
            case ListBoxItem lbi when lbi.GetVisualAncestors().OfType<ListBox>().FirstOrDefault()?.Classes.Contains("seg") == true: break;
            default: return false;
        }
        // parts inside the template of another composite control (NumericUpDown's text box, ...) are covered by the composite
        foreach (var a in c.GetVisualAncestors())
            if (a is NumericUpDown or ComboBox or Button or ToggleButton or Knob) return false;
        return true;
    }

    private static string PathOf(Ctl c)
    {
        var sb = new StringBuilder();
        for (Visual? v = c; v != null; v = v.GetVisualParent())
        {
            string name = v is StyledElement { Name: { Length: > 0 } n } ? "#" + n : "";
            sb.Insert(0, v.GetType().Name + name + (sb.Length > 0 ? " > " : ""));
            if (v is Window) break;
        }
        return sb.ToString();
    }

    private static List<string> Offenders(Rig rig, string state, int minimum = 20)
    {
        var bad = new List<string>();
        int checkedCount = 0;
        foreach (var c in rig.Window.GetVisualDescendants().OfType<Ctl>())
        {
            if (!c.IsEffectivelyVisible || !IsInteractive(c)) continue;
            checkedCount++;
            string? id = Help.TopicOf(c);
            if (ToolTip.GetTip(c) is not HelpTip tip || string.IsNullOrWhiteSpace(id) || tip.Topic == null)
                bad.Add($"[{state}] {c.GetType().Name} '{(c as ContentControl)?.Content ?? (c as Knob)?.Label}' topic='{id}' path: {PathOf(c)}");
        }
        Assert.True(checkedCount > minimum, $"[{state}] only {checkedCount} interactive controls found");
        return bad;
    }

    [AvaloniaFact]
    public void Every_visible_interactive_control_has_a_tooltip()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        rig.ExpandAll();
        vm.ChainEdit = true;
        vm.Slots[0].ClickCommand.Execute(null);                            // a chain entry -> its buttons exist
        vm.Slots[1].ClickCommand.Execute(null);
        vm.ChainEdit = false;
        vm.RelaxationOn = true;                                            // FADE combo
        var bad = new List<string>();
        for (int layer = 0; layer < 4; layer++)
        {
            vm.SelectLayer(layer);
            vm.SelectDrawer(0);
            rig.Layout();
            bad.AddRange(Offenders(rig, $"layer {layer + 1} STEPS"));
            // the voice-mode adjustments (GLIDE / UNISON DETUNE / ARP TYPE + NOTE)
            foreach (int mode in new[] { (int)VoiceMode.Mono, (int)VoiceMode.Unison, (int)VoiceMode.Arp })
            {
                if (layer == ParameterStore.NoiseLayerIndex && mode == (int)VoiceMode.Unison) continue;
                vm.VoiceModeChoice.Selected = vm.VoiceModeChoice.Options[mode];
                rig.Layout();
                bad.AddRange(Offenders(rig, $"layer {layer + 1} voice {mode}"));
            }
            vm.VoiceModeChoice.Selected = vm.VoiceModeChoice.Options[0];
        }
        // FLUXY: SRC / LOAD / CLR / LOOP / SUB OCT, then with a filled user slot also ROOT
        vm.SelectLayer(0);
        vm.StructureChoice.Selected = vm.StructureChoice.Options[(int)Structure.Flux];
        vm.SelectDrawer(0);
        rig.Layout();
        bad.AddRange(Offenders(rig, "FLUXY factory source"));
        vm.FluxSourceChoice.Selected = vm.FluxSourceChoice.Options[12];
        rig.Layout();
        bad.AddRange(Offenders(rig, "FLUXY empty user slot"));
        string wav = Path.Combine(Path.GetTempPath(), "sambient-help-flux-" + Guid.NewGuid().ToString("N") + ".wav");
        try
        {
            WriteTestWav(wav);
            var import = vm.ImportFluxWavAsync(wav);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (!import.IsCompleted && sw.Elapsed < TimeSpan.FromSeconds(30)) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); }
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.True(import.IsCompleted && import.Result, vm.Status);
            rig.Layout();
            Assert.True(vm.FluxUserFilled);
            bad.AddRange(Offenders(rig, "FLUXY filled user slot"));
        }
        finally { try { File.Delete(wav); } catch { /* best effort */ } }
        vm.StructureChoice.Selected = vm.StructureChoice.Options[(int)Structure.Pad1];
        rig.Layout();

        // every drawer tab (STEPS, PIANO ROLL, PATTERNS, SONG, TUNING, MIDI, SAMPLING, KEYBOARD)
        vm.SelectLayer(0);
        for (int tab = 0; tab < MainViewModel.DrawerKeys.Length; tab++)
        {
            vm.SelectDrawer(tab);
            rig.Layout();
            bad.AddRange(Offenders(rig, "drawer " + MainViewModel.DrawerKeys[tab]));   // the MIDI / SAMPLING panels come from another branch
            Assert.True(rig.Window.GetVisualDescendants().OfType<Ctl>().Any(c => c.IsEffectivelyVisible && c.GetType().Name == (tab switch
            {
                0 => "SequencerPanel", 1 => "RollPanel", 2 => "PatternBrowser", 3 => "ChainPanel", 4 => "TuningPanel", 5 => "MidiPanel", 6 => "SamplingPanel", _ => "PianoKeyboard",
            })), "drawer panel visible: " + MainViewModel.DrawerKeys[tab]);
        }
        vm.SelectDrawer(4);
        foreach (int temp in new[] { 0, 5 })                               // key enabled / disabled-with-tooltip
        {
            vm.TemperamentChoice.Selected = vm.TemperamentChoice.Options[temp];
            rig.Layout();
            bad.AddRange(Offenders(rig, "temperament " + temp));
        }
        // the scale extremes: the same walk at 80 % and 150 % (smoke check; the window grows to the scaled minimum size)
        foreach (int scale in new[] { 80, 150 })
        {
            vm.UiScale = scale;
            foreach (int tab in new[] { 0, 1, 3 })
            {
                vm.SelectDrawer(tab);
                rig.Layout();
                bad.AddRange(Offenders(rig, $"scale {scale} drawer {tab}"));
            }
        }
        vm.UiScale = 100;
        Assert.True(bad.Count == 0, bad.Count + " controls without a tooltip:\n" + string.Join("\n", bad.Distinct()));
    }

    private static void WriteTestWav(string path)
    {
        int rate = 32000, n = rate * 2;
        using var w = new BinaryWriter(File.Create(path), Encoding.ASCII);
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
        for (int i = 0; i < n; i++) w.Write((short)(12000 * Math.Sin(2 * Math.PI * 220 * i / rate) * (0.7 + 0.3 * Math.Sin(2 * Math.PI * 0.5 * i / rate))));
    }

    // ------------------------------------------------------------------ (c) context-dependent tooltips

    private static string? TopicOfKnob(Rig rig, ParamKnobViewModel k)
    {
        var knob = rig.Window.GetVisualDescendants().OfType<Knob>().FirstOrDefault(x => ReferenceEquals(x.DataContext, k) || x.MidiTarget == k.MidiTarget);
        Assert.NotNull(knob);
        return Help.TopicOf(knob!);
    }

    [AvaloniaFact]
    public void Context_dependent_tooltips_follow_the_state()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        rig.ExpandAll();

        // PITCH / DETUNE / BALANCE / MOD: PAD1 vs ATMOS1 vs ATMOS2 vs the NOISE layer
        vm.SelectLayer(1);
        vm.StructureChoice.Selected = vm.StructureChoice.Options[(int)Structure.Pad1];
        rig.Layout();
        string? pitchPad = TopicOfKnob(rig, vm.PitchKnob), detPad = TopicOfKnob(rig, vm.DetuneKnob), balPad = TopicOfKnob(rig, vm.BalanceKnob);
        string? modPad = TopicOfKnob(rig, vm.ModRateKnob);
        vm.StructureChoice.Selected = vm.StructureChoice.Options[(int)Structure.Atmos2];
        rig.Layout();
        string? pitchAt2 = TopicOfKnob(rig, vm.PitchKnob), balAt2 = TopicOfKnob(rig, vm.BalanceKnob), modAt2 = TopicOfKnob(rig, vm.ModRateKnob);
        // the ATMOS2 RATIO readout shows the ratio the engine uses (x1.00 at the centre, not a linear 0.50..15.99 spread)
        foreach (var (pitch, text) in new[] { (0.0, "x1.00"), (240.0, "x15.99"), (-240.0, "x0.50") })
        {
            vm.PitchKnob.Value = pitch;
            Assert.Equal(text, vm.PitchKnob.DisplayText);
        }
        vm.PitchKnob.Value = 0;
        vm.StructureChoice.Selected = vm.StructureChoice.Options[(int)Structure.Atmos1];
        rig.Layout();
        string? balAt1 = TopicOfKnob(rig, vm.BalanceKnob), modAt1 = TopicOfKnob(rig, vm.ModDepthKnob);
        vm.SelectLayer(ParameterStore.NoiseLayerIndex);
        rig.Layout();
        string? pitchNoise = TopicOfKnob(rig, vm.PitchKnob), balNoise = TopicOfKnob(rig, vm.BalanceKnob);

        Assert.NotEqual(pitchPad, pitchAt2);
        Assert.NotEqual(pitchPad, pitchNoise);
        Assert.NotEqual(balPad, balAt2);
        Assert.NotEqual(balAt2, balAt1);
        Assert.NotEqual(balAt1, balNoise);
        Assert.NotEqual(modPad, modAt2);
        Assert.NotEqual(modAt2, modAt1);
        Assert.Equal("knob.pitch.pad1", pitchPad);
        Assert.Equal("knob.detune.pad1", detPad);
        Assert.Equal("knob.pitch.atmos2", pitchAt2);
        Assert.Contains("RATIO", HelpTexts.Get(pitchAt2)!.Title);
        Assert.Contains("FM AMT", HelpTexts.Get(balAt2)!.Title);
        // HARMONIC on the NOISE layer is the noise <-> sample balance
        string? harmNoise = TopicOfKnob(rig, vm.LayerKnobs[0]);
        vm.SelectLayer(0);
        rig.Layout();
        string? harmSynth = TopicOfKnob(rig, vm.LayerKnobs[0]);
        Assert.NotEqual(harmNoise, harmSynth);

        // FX SPEED / AMOUNT per FX type
        vm.SelectedFx = vm.FxTypes[(int)Sambient.Dsp.Effects.MasterFxType.TapeDelay];
        rig.Layout();
        string? spdTape = TopicOfKnob(rig, vm.FxSpeedKnob), amtTape = TopicOfKnob(rig, vm.FxAmountKnob);
        vm.SelectedFx = vm.FxTypes[(int)Sambient.Dsp.Effects.MasterFxType.Chorus];
        rig.Layout();
        string? spdChorus = TopicOfKnob(rig, vm.FxSpeedKnob), amtChorus = TopicOfKnob(rig, vm.FxAmountKnob);
        Assert.NotEqual(spdTape, spdChorus);
        Assert.NotEqual(amtTape, amtChorus);
        Assert.NotEqual(HelpTexts.Get(spdTape)!.Body, HelpTexts.Get(spdChorus)!.Body);

        // KEY per temperament (tonic / Solfeggio Hz / chakra / planetary / none)
        vm.SelectDrawer(4);                                 // hidden drawer panels have no visual tree yet
        rig.Layout();
        var keyTopics = new List<string>();
        foreach (int t in new[] { 0, 1, 5, 6, 7 })
        {
            vm.TemperamentChoice.Selected = vm.TemperamentChoice.Options[t];
            rig.Layout();
            var combo = rig.Window.GetVisualDescendants().OfType<ComboBox>().First(c => ReferenceEquals(c.ItemsSource, vm.TuningKeyChoice.Options));
            keyTopics.Add(Help.TopicOf(combo)!);
        }
        Assert.Equal(5, keyTopics.Distinct().Count());
        vm.TemperamentChoice.Selected = vm.TemperamentChoice.Options[5];
        Assert.Equal("knob.mastertune.special", vm.MasterTuneKnob.HelpId);
        Assert.Equal("octave.special", vm.OctaveDownHelpId);
        vm.TemperamentChoice.Selected = vm.TemperamentChoice.Options[0];
        Assert.Equal("knob.mastertune", vm.MasterTuneKnob.HelpId);

        // WAVE combo: the description of the selected WAVE / noise texture
        vm.SelectLayer(0);
        rig.Layout();
        var wave = rig.Window.GetVisualDescendants().OfType<ComboBox>().First(c => ReferenceEquals(c.ItemsSource, vm.Waves));
        vm.SelectedWave = vm.Waves[7];
        string? w8 = Help.TopicOf(wave);
        vm.SelectedWave = vm.Waves[0];
        Assert.Equal("wave.8", w8);
        Assert.Equal("wave.1", Help.TopicOf(wave));
        vm.SelectLayer(ParameterStore.NoiseLayerIndex);
        rig.Layout();
        wave = rig.Window.GetVisualDescendants().OfType<ComboBox>().First(c => ReferenceEquals(c.ItemsSource, vm.Waves));
        Assert.StartsWith("noise.", Help.TopicOf(wave));

        // FX routing PRE / POST and LFO assign / shape follow the selection
        vm.FxPre = true;
        Assert.Equal("fx.routing.pre", vm.FxRoutingHelpId);
        vm.FxPre = false;
        Assert.Equal("fx.routing.post", vm.FxRoutingHelpId);
        vm.SelectLayer(0);
        rig.Layout();
        vm.Lfo1.Assign.Selected = vm.Lfo1.Assign.Options.First(o => o.Value == (int)LfoAssign.Cutoff);
        var assign = rig.Window.GetVisualDescendants().OfType<ComboBox>().First(c => ReferenceEquals(c.ItemsSource, vm.Lfo1.Assign.Options));
        Assert.Equal("assign." + (int)LfoAssign.Cutoff, Help.TopicOf(assign));
    }

    // ------------------------------------------------------------------ dropdown / segmented entries

    [AvaloniaFact]
    public void Every_option_entry_has_an_existing_topic()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        var missing = new List<string>();
        void Check(string what, string? id) { if (string.IsNullOrEmpty(id) || !HelpTexts.Contains(id)) missing.Add($"{what}: '{id}'"); }
        void Choice(string what, ParamChoiceViewModel c) { foreach (var o in c.Options) Check($"{what}[{o.Text}]", o.HelpId); }

        Choice("structure", vm.StructureChoice); Choice("modshape", vm.ModShapeChoice); Choice("voice", vm.VoiceModeChoice);
        Choice("arp", vm.ArpTypeChoice); Choice("note", vm.StepNoteChoice); Choice("rndstep", vm.RndStepChoice);
        Choice("temperament", vm.TemperamentChoice);
        foreach (var lfo in new[] { vm.Lfo1, vm.Lfo2 }) { Choice(lfo.Title + " shape", lfo.Shape); Choice(lfo.Title + " assign", lfo.Assign); Choice(lfo.Title + " trig", lfo.Trig); }
        for (int t = 0; t < 8; t++) { vm.TemperamentChoice.Selected = vm.TemperamentChoice.Options[t]; Choice("key/" + t, vm.TuningKeyChoice); }
        foreach (var l in new[] { 0, ParameterStore.NoiseLayerIndex })
        {
            vm.SelectLayer(l);
            foreach (var w in vm.Waves) Check("wave " + w.Index, w.HelpId);
            Choice("lfo1 assign layer " + l, vm.Lfo1.Assign);
        }
        foreach (var f in vm.Filters) Check("filter " + f.Text, f.HelpId);
        foreach (var p in vm.PlayModes) Check("playmode " + p.Text, p.HelpId);
        foreach (var r in vm.ReverbTypes) Check("reverb " + r.Text, r.HelpId);
        foreach (var f in vm.FxTypes) Check("fx " + f.Text, f.HelpId);
        foreach (var b in vm.BufferOptions) Check("buffer " + b, $"buffer.{b}");
        foreach (var p in vm.Pages) Check("page " + p.Text, p.HelpId);
        foreach (var b in vm.BankTabs) Check("bank " + b.Text, b.HelpId);
        for (int i = 0; i < 12; i++) Check("arp " + i, "arp." + i);
        foreach (var k in vm.LayerKnobs) Check("knob " + k.Label, k.HelpId);
        foreach (var s in vm.Strips) foreach (var k in s.Knobs) Check("strip knob " + k.Label, k.HelpId);
        Assert.True(missing.Count == 0, "entries without a topic:\n" + string.Join("\n", missing));
    }

    [AvaloniaFact]
    public void Shortcut_popover_lists_the_shortcuts()
    {
        Assert.True(HelpTexts.ShortcutLines.Count >= 8);
        Assert.Contains(HelpTexts.ShortcutLines, l => l.Keys.Contains("Szóköz"));
        Assert.Contains("MIDI learn", HelpTexts.ShortcutsHint);
    }
}
