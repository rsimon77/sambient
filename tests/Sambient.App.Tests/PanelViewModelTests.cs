using Sambient.App.Settings;
using Sambient.App.Tips;
using Sambient.App.ViewModels;
using Sambient.Audio;
using Sambient.Control;
using Sambient.Dsp.Noise;
using Sambient.Engine;
using Xunit;

namespace Sambient.App.Tests;

/// <summary>Logic of the MIDI and SAMPLING drawer tabs, without real MIDI / audio devices.</summary>
public class PanelViewModelTests
{
    // ------------------------------------------------------------------ MIDI panel

    private sealed class FakeSource : IMidiPanelSource
    {
        public List<MidiPortInfo> PortList { get; } = new();
        public List<string> Selected { get; set; } = new();
        public List<string> OpenIn { get; } = new();
        public List<string> OpenOut { get; } = new();
        public double? Bpm { get; set; }
        public int Applied, Rescanned;
        public IReadOnlyList<MidiPortInfo> Ports => PortList;
        public IReadOnlyList<string> SelectedInputNames => Selected;
        public IReadOnlyList<string> OpenInputs => OpenIn;
        public IReadOnlyList<string> OpenOutputs => OpenOut;
        public double? ExternalBpm => Bpm;
        public bool WaitingForClock => Bpm == null;
        public void Rescan() => Rescanned++;
        public void ApplySettings() => Applied++;
        public FakeSource In(string n) { PortList.Add(new MidiPortInfo(n, MidiPortDirection.In, MidiPortKind.Midi)); return this; }
        public FakeSource Out(string n) { PortList.Add(new MidiPortInfo(n, MidiPortDirection.Out, MidiPortKind.Midi)); return this; }
    }

    private static (MidiPanelViewModel Vm, MidiSettings S, FakeSource Src, Func<int> Saves) MidiRig()
    {
        var s = new MidiSettings();
        var src = new FakeSource().In("Launchkey MIDI").In("Keys").Out("Synth");
        src.Selected = new() { "Launchkey MIDI" };
        int saves = 0;
        return (new MidiPanelViewModel(s, src, () => saves++), s, src, () => saves);
    }

    [Fact]
    public void Channel_option_lists_have_the_right_labels()
    {
        var layer = MidiPanelViewModel.BuildLayerOptions();
        Assert.Equal(17, layer.Count);
        Assert.Equal("OFF", layer[0].Text);
        Assert.Equal("16", layer[16].Text);
        var any = MidiPanelViewModel.BuildAnyOptions("mp.ch.auto");
        Assert.Equal(18, any.Count);
        Assert.Equal("ANY", any[17].Text);
        Assert.Equal(MidiChannels.Any, any[17].Value);
        var auto = MidiPanelViewModel.BuildAutoOptions("mp.ch.out");
        Assert.Equal(17, auto.Count);
        Assert.Equal("AUTO", auto[0].Text);
        Assert.Equal("1", auto[1].Text);
    }

    [Fact]
    public void Panel_shows_the_settings_and_writes_changes_back()
    {
        var (vm, s, src, saves) = MidiRig();
        Assert.Equal(MidiChannels.Any, vm.AutoChannel.Value);            // defaults
        Assert.Equal(0, vm.LayerChannels[0].Value);

        vm.LayerChannels[2].Selected = vm.LayerChannels[2].Options.First(o => o.Value == 5);
        vm.OutChannels[1].Selected = vm.OutChannels[1].Options.First(o => o.Value == 9);
        vm.AutoChannel.Selected = vm.AutoChannel.Options.First(o => o.Value == 0);
        vm.PatternChannel.Selected = vm.PatternChannel.Options.First(o => o.Value == 3);
        vm.ProgramChannel.Selected = vm.ProgramChannel.Options.First(o => o.Value == 4);
        Assert.Equal(5, s.LayerChannels[2]);
        Assert.Equal(9, s.OutChannels[1]);
        Assert.Equal(0, s.AutoChannel);
        Assert.Equal(3, s.PatternChannel);
        Assert.Equal(4, s.ProgramChannel);
        Assert.Equal(5, saves());
        Assert.Equal(0, src.Applied);                                      // channels are read live: no hub re-apply needed

        vm.RxProgramChange = true; vm.TxProgramChange = true; vm.TxCc = true; vm.Thru = true; vm.TxActiveSensing = true; vm.RxActiveSensing = true;
        Assert.True(s.RxProgramChange && s.TxProgramChange && s.TxCc && s.Thru && s.TxActiveSensing && s.RxActiveSensing);
        Assert.Equal(11, saves());
    }

    [Fact]
    public void Loading_from_settings_does_not_write_back()
    {
        var (vm, s, _, saves) = MidiRig();
        s.LayerChannels[0] = 7; s.TxCc = true; s.ClockSource = MidiClockSource.Midi; s.TxClock = true;
        vm.LoadFromSettings();
        Assert.Equal(7, vm.LayerChannels[0].Value);
        Assert.True(vm.TxCc);
        Assert.True(vm.IsExternalClock);
        Assert.Equal(0, saves());
    }

    [Fact]
    public void Ports_list_checks_and_first_edit_materialises_the_default_selection()
    {
        var (vm, s, src, saves) = MidiRig();
        Assert.Equal(["Launchkey MIDI", "Keys"], vm.Inputs.Select(i => i.Name).ToArray());
        Assert.True(vm.Inputs[0].IsSelected);
        Assert.False(vm.Inputs[1].IsSelected);
        Assert.Null(s.InputPorts);                                         // default (Launchkey) until the user edits

        vm.Inputs[1].IsSelected = true;
        Assert.Equal(["Launchkey MIDI", "Keys"], s.InputPorts);
        Assert.Equal(1, src.Applied);
        vm.Inputs[0].IsSelected = false;
        Assert.Equal(["Keys"], s.InputPorts);

        vm.Outputs[0].IsSelected = true;
        Assert.Equal(["Synth"], s.OutputPorts);
        vm.Outputs[0].IsSelected = false;
        Assert.Empty(s.OutputPorts);
        Assert.Equal(4, src.Applied);
        Assert.Equal(4, saves());
    }

    [Fact]
    public void Refresh_follows_plugging_and_keeps_a_selected_missing_port_listed()
    {
        var (vm, s, src, _) = MidiRig();
        s.OutputPorts.Add("Gone");
        src.OpenIn.Add("Launchkey MIDI");
        vm.Refresh();
        var gone = vm.Outputs.First(o => o.Name == "Gone");
        Assert.True(gone.IsSelected);
        Assert.False(gone.IsPresent);
        Assert.Equal("not connected", gone.StateText);
        Assert.Equal("open", vm.Inputs[0].StateText);

        src.Out("Gone");                                                   // plugged back in
        src.OpenOut.Add("Gone");
        vm.Refresh();
        Assert.Single(vm.Outputs, o => o.Name == "Gone");
        Assert.Equal("open", vm.Outputs.First(o => o.Name == "Gone").StateText);

        src.In("New");
        vm.RescanCommand.Execute(null);
        Assert.Equal(1, src.Rescanned);
        Assert.Contains(vm.Inputs, i => i.Name == "New");
        Assert.Contains(vm.ClockInputs, c => c.Name == "New");
    }

    [Fact]
    public void Clock_settings_apply_through_the_hub_and_show_the_external_tempo()
    {
        var (vm, s, src, _) = MidiRig();
        vm.Tick();
        Assert.Equal("", vm.ExternalBpmText);                              // INT: nothing to show

        vm.SelectedClockSource = vm.ClockSources.First(o => o.Value == (int)MidiClockSource.Midi);
        Assert.Equal(MidiClockSource.Midi, s.ClockSource);
        Assert.Equal(1, src.Applied);
        Assert.Contains("waiting", vm.ExternalBpmText);
        src.Bpm = 92.46;
        vm.Tick();
        Assert.Equal("EXT 92.5 BPM", vm.ExternalBpmText);

        vm.SelectedClockInput = vm.ClockInputs.First(c => c.Name == "Keys");
        Assert.Equal("Keys", s.ClockInputPort);
        vm.TxClock = true;
        Assert.True(s.TxClock);
        Assert.Equal(3, src.Applied);

        vm.SelectedClockInput = vm.ClockInputs.First(c => c.Name == null);
        Assert.Null(s.ClockInputPort);
        vm.SelectedClockSource = vm.ClockSources.First(o => o.Value == (int)MidiClockSource.Internal);
        Assert.False(vm.IsExternalClock);
    }

    [Fact]
    public void Midi_settings_round_trip_through_the_settings_file()
    {
        string path = Path.Combine(Path.GetTempPath(), "sambient-panel-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var a = AppSettings.Load(path);
            var vm = new MidiPanelViewModel(a.EnsureMidi(), new FakeSource().In("X"), () => a.Save());
            vm.LayerChannels[0].Selected = vm.LayerChannels[0].Options.First(o => o.Value == 2);
            vm.Thru = true;
            vm.SelectedClockSource = vm.ClockSources.First(o => o.Value == (int)MidiClockSource.Midi);
            var b = AppSettings.Load(path);
            Assert.Equal(2, b.Midi!.LayerChannels[0]);
            Assert.True(b.Midi.Thru);
            Assert.Equal(MidiClockSource.Midi, b.Midi.ClockSource);
        }
        finally { File.Delete(path); }
    }

    // ------------------------------------------------------------------ SAMPLING panel

    [Theory]
    [InlineData(RecorderState.Idle, true, true, false, false, true)]
    [InlineData(RecorderState.Idle, false, false, false, false, true)]      // no input: ARM would wait forever
    [InlineData(RecorderState.Armed, true, false, true, true, false)]
    [InlineData(RecorderState.Recording, true, false, true, true, false)]
    [InlineData(RecorderState.Processing, true, false, false, false, false)]
    [InlineData(RecorderState.Done, true, true, false, false, true)]
    public void Sampler_buttons_follow_the_recorder_state(RecorderState st, bool input, bool arm, bool stop, bool cancel, bool edit)
    {
        var b = SamplerButtonState.For(st, input);
        Assert.Equal((arm, stop, cancel, edit), (b.CanArm, b.CanStop, b.CanCancel, b.CanEditSlot));
    }

    [Fact]
    public void Display_helpers()
    {
        Assert.Equal("MUTE", SamplingPanelViewModel.GainText(0));
        Assert.Equal("0.0 dB", SamplingPanelViewModel.GainText(63.5));
        Assert.Equal("+6.0 dB", SamplingPanelViewModel.GainText(127));
        Assert.Equal("-30.0 dB", SamplingPanelViewModel.GainText(31.75));
        Assert.Equal("OFF", SamplingPanelViewModel.SendText(0));
        Assert.Equal("64", SamplingPanelViewModel.SendText(64));
        Assert.Equal(0, SamplingPanelViewModel.ToMeter(0));
        Assert.Equal(1, SamplingPanelViewModel.ToMeter(1), 3);
    }

    private sealed class FakeInput : IAudioInput
    {
        public bool Succeed = true; public InputStatus St = InputStatus.Closed; public string Text = "";
        public int Starts; public int LastDevice = -99;
        public IReadOnlyList<AudioDeviceInfo> GetInputDevices() => [new AudioDeviceInfo(3, "Fake mic", 48000, 2, true), new AudioDeviceInfo(5, "Interface", 48000, 2, false)];
        public bool Start(int deviceId, int sampleRate, int framesPerBuffer, InputRing ring)
        {
            Starts++; LastDevice = deviceId;
            St = Succeed ? InputStatus.Running : InputStatus.NoDevice;
            Text = Succeed ? "" : "No audio input device found.";
            return Succeed;
        }
        public void Stop() { St = InputStatus.Closed; Text = ""; }
        public InputStatus Status => St;
        public string StatusText => Text;
        public string DeviceName => "Fake mic";
        public int DeviceChannels => 2;
        public int DeviceSampleRate => 48000;
        public double SilentSeconds => 0;
        public void Dispose() { }
    }

    private sealed class SamplingRig : IDisposable
    {
        public readonly ParameterStore Params = new();
        public readonly NoiseBank Noise = new();
        public AudioEngine Engine;
        public readonly AppSettings Settings = new();
        public readonly List<FakeInput> Inputs = new();
        public int Saves;
        public readonly SamplingPanelViewModel Vm;

        public SamplingRig(AppSettings? settings = null)
        {
            if (settings != null) Settings = settings;
            Engine = new AudioEngine(48000, Params, null, Noise);
            Vm = new SamplingPanelViewModel(() => Engine, Noise, Settings, () => Saves++,
                (label, id, fmt, onChange) =>
                {
                    var info = ParamTable.Get(id);
                    return new ParamKnobViewModel(label, id.ToString(), info.Min, info.Max, info.Default, false, fmt,
                        v => { Engine.SetGlobal(id, (float)v); onChange(v); }, Params.Get(id));
                },
                (id, v) => Engine.SetGlobal(id, v),
                e => { var f = new FakeInput(); Inputs.Add(f); return new LineInSession(e, f); });
        }

        public void SwapEngine() => Engine = new AudioEngine(44100, Params, null, Noise);
        public void Dispose() => Vm.Dispose();
    }

    private static string Temp(string ext) => Path.Combine(Path.GetTempPath(), "sambient-panel-" + Guid.NewGuid().ToString("N") + ext);

    [Fact]
    public void Sampling_options_are_built_from_the_panel_choices()
    {
        using var rig = new SamplingRig();
        var vm = rig.Vm;
        vm.SelectedSlot = vm.SlotOptions[2];
        vm.SelectedAutoRec = vm.AutoRecOptions.First(o => o.Value == -40);
        vm.SelectedCrossfade = vm.CrossfadeOptions.First(o => o.Value == 3);
        vm.SelectedCurve = vm.CurveOptions[1];
        vm.Normalize = false;
        var o = vm.BuildOptions();
        Assert.Equal(3, o.Slot);
        Assert.Equal(-40f, o.AutoRecDb);
        Assert.Equal(3f, o.Processing.CrossfadeSeconds);
        Assert.Equal(CrossfadeCurve.Line, o.Processing.Curve);
        Assert.False(o.Processing.Normalize);
        Assert.Equal("REC3", o.Processing.Name);                           // a factory slot is named RECn

        vm.SelectedAutoRec = vm.AutoRecOptions[0];
        Assert.Null(vm.BuildOptions().AutoRecDb);                          // OFF = start at once
        Assert.Equal("OFF", vm.AutoRecOptions[0].Text);
        Assert.Equal([0, -60, -55, -50, -45, -40, -35, -30, -25, -20], vm.AutoRecOptions.Select(a => a.Value).ToArray());
        Assert.Equal(8, vm.SlotOptions.Count);
    }

    [Fact]
    public void Sampling_choices_and_line_in_mix_persist_in_the_app_settings()
    {
        string path = Temp(".json");
        try
        {
            var s = AppSettings.Load(path);
            using (var rig = new SamplingRig(s))
            {
                rig.Vm.SelectedAutoRec = rig.Vm.AutoRecOptions.First(o => o.Value == -30);
                rig.Vm.SelectedCrossfade = rig.Vm.CrossfadeOptions.First(o => o.Value == 2);
                rig.Vm.SelectedCurve = rig.Vm.CurveOptions[1];
                rig.Vm.Normalize = false;
                rig.Vm.LineMono = true;
                rig.Vm.LineFx = false;
                rig.Vm.GainKnob.Value = 90;
                rig.Vm.ReverbSendKnob.Value = 40;
                rig.Vm.ShimmerSendKnob.Value = 12;
                Assert.Equal(1f, rig.Engine.Parameters.Get(GlobalParamId.LineInMono));
                Assert.Equal(0f, rig.Engine.Parameters.Get(GlobalParamId.LineInFx));
                Assert.Equal(90f, rig.Engine.Parameters.Get(GlobalParamId.LineInGain));
                Assert.True(rig.Saves >= 8);
                s.Save();
            }
            var b = AppSettings.Load(path);
            Assert.Equal(-30, b.SamplingAutoRecDb);
            Assert.Equal(2, b.SamplingCrossfade);
            Assert.True(b.SamplingCurveLine);
            Assert.False(b.SamplingNormalize);
            Assert.True(b.LineInMono);
            Assert.False(b.LineInFx);
            Assert.Equal(90f, b.LineInGain);
            Assert.Equal(40, b.LineInReverbSend);
            Assert.Equal(12, b.LineInShimmerSend);

            // a fresh panel restores them (and pushes them into the engine)
            using var again = new SamplingRig(b);
            Assert.Equal(-30, again.Vm.SelectedAutoRec.Value);
            Assert.True(again.Vm.LineMono);
            Assert.Equal(90.0, again.Vm.GainKnob.Value);
            Assert.Equal(90f, again.Engine.Parameters.Get(GlobalParamId.LineInGain));
            Assert.Equal(1f, again.Engine.Parameters.Get(GlobalParamId.LineInMono));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void App_settings_clamp_hand_edited_panel_values()
    {
        string path = Temp(".json");
        try
        {
            File.WriteAllText(path, "{ \"LineInGain\": 900, \"LineInReverbSend\": -4, \"SamplingAutoRecDb\": -5, \"SamplingCrossfade\": 99 }");
            var s = AppSettings.Load(path);
            Assert.Equal(127f, s.LineInGain);
            Assert.Equal(0, s.LineInReverbSend);
            Assert.Equal(-20, s.SamplingAutoRecDb);
            Assert.Equal(4, s.SamplingCrossfade);
            Assert.True(s.SamplingNormalize);                               // defaults for the absent ones
            Assert.True(s.LineInFx);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void The_input_is_off_until_started_and_arm_needs_it()
    {
        using var rig = new SamplingRig();
        var vm = rig.Vm;
        Assert.False(vm.IsInputOn);
        Assert.Empty(rig.Inputs);                                          // no session / no input stream created at startup
        Assert.False(vm.CanArm);
        Assert.Equal("START INPUT", vm.InputButtonText);
        Assert.Contains("off", vm.InputStatusText);

        vm.RefreshDevices();
        Assert.Equal(["System default input", "Fake mic", "Interface"], vm.Devices.Select(d => d.Name).ToArray());
        Assert.False(rig.Engine.Line.IsAttached);                          // listing devices does not open anything

        vm.ToggleInput();
        Assert.True(vm.IsInputOn);
        Assert.True(rig.Engine.Line.IsAttached);
        Assert.Equal("STOP INPUT", vm.InputButtonText);
        vm.Tick();
        Assert.True(vm.CanArm);
        Assert.Contains("Fake mic", vm.InputStatusText);

        vm.ToggleInput();
        Assert.False(vm.IsInputOn);
        Assert.False(rig.Engine.Line.IsAttached);
        vm.Tick();
        Assert.False(vm.CanArm);
    }

    [Fact]
    public void A_failing_input_shows_the_reason_and_stays_off()
    {
        using var rig = new SamplingRig();
        rig.Vm.RefreshDevices();
        rig.Inputs[0].Succeed = false;
        rig.Vm.StartInput();
        Assert.False(rig.Vm.IsInputOn);
        Assert.Contains("No audio input", rig.Vm.InputStatusText);
        rig.Vm.Tick();
        Assert.Contains("No audio input", rig.Vm.InputStatusText);
        Assert.False(rig.Vm.CanArm);
    }

    [Fact]
    public void Device_choice_is_remembered_by_name_and_switches_a_running_input()
    {
        var s = new AppSettings { InputDeviceName = "Interface" };
        using var rig = new SamplingRig(s);
        rig.Vm.RefreshDevices();
        Assert.Equal("Interface", rig.Vm.SelectedDevice!.Name);            // restored from the settings
        rig.Vm.StartInput();
        Assert.Equal(5, rig.Inputs[0].LastDevice);

        rig.Vm.SelectedDevice = rig.Vm.Devices.First(d => d.Name == "Fake mic");
        Assert.Equal("Fake mic", s.InputDeviceName);
        Assert.Equal(3, rig.Inputs[0].LastDevice);                         // restarted on the new device
        rig.Vm.SelectedDevice = rig.Vm.Devices[0];
        Assert.Null(s.InputDeviceName);                                    // system default = no name
    }

    [Fact]
    public void The_input_follows_a_new_engine()
    {
        using var rig = new SamplingRig();
        rig.Vm.StartInput();
        var first = rig.Engine;
        Assert.True(first.Line.IsAttached);

        rig.SwapEngine();                                                  // sample-rate change recreates the engine
        rig.Vm.Tick();
        Assert.False(first.Line.IsAttached);
        Assert.True(rig.Engine.Line.IsAttached);
        Assert.True(rig.Vm.IsInputOn);
    }

    [Fact]
    public void Arm_stop_and_cancel_drive_the_sampler()
    {
        using var rig = new SamplingRig();
        var vm = rig.Vm;
        vm.StartInput();
        vm.SelectedAutoRec = vm.AutoRecOptions.First(o => o.Value == -40);
        vm.Tick();
        vm.Arm();
        Assert.Equal(RecorderState.Armed, rig.Engine.Sampler.State);
        Assert.Equal(1, rig.Engine.Sampler.Slot);
        vm.Tick();
        Assert.False(vm.CanArm);
        Assert.True(vm.CanStop && vm.CanCancel);
        Assert.False(vm.CanEditSlot);
        Assert.Contains("-40", vm.RecorderStateText);

        vm.CancelRecording();                                              // the request is consumed by the (not running) audio thread:
        vm.StopInput();                                                    // stopping the input cancels a waiting recording as well
        Assert.False(vm.IsInputOn);
    }

    [Fact]
    public async Task Rename_revert_and_user_state_of_a_slot()
    {
        using var rig = new SamplingRig();
        var vm = rig.Vm;
        await rig.Noise.EnsureBuiltAsync(1);
        vm.Tick();
        Assert.False(vm.SlotIsUser);
        Assert.Contains("factory", vm.SlotCaption);
        Assert.Equal("RAIN", vm.SlotNameInput);

        vm.SlotNameInput = "my loop";
        Assert.Equal("MY LOOP", vm.RenameSlot());
        Assert.True(vm.SlotIsUser);
        Assert.Contains("user sample", vm.SlotCaption);
        Assert.Equal("MY LOOP", rig.Noise.GetName(1));

        vm.RevertSlotCommand.Execute(null);
        vm.RevertSlotCommand.ExecutionTask?.Wait();
        Assert.False(rig.Noise.IsUser(1));
        Assert.Equal("RAIN", rig.Noise.GetName(1));
        Assert.False(vm.SlotIsUser);
    }

    private static string WriteTone(string path)
    {
        var l = new float[4800];
        for (int i = 0; i < l.Length; i++) l[i] = (float)(0.5 * Math.Sin(2 * Math.PI * 440 * i / 48000));
        Assert.Null(WavFile.Write(path, new NoiseSample("tone", 48000, l, l)));
        return path;
    }

    [Fact]
    public async Task Import_stores_a_wav_in_the_selected_slot_and_export_writes_it_back()
    {
        string wav = Temp(".wav"), outWav = Temp(".wav");
        try
        {
            WriteTone(wav);
            using var rig = new SamplingRig();
            var vm = rig.Vm;
            vm.SelectedSlot = vm.SlotOptions[3];
            Assert.True(await vm.ImportWavAsync(wav));
            Assert.True(rig.Noise.IsUser(4));
            Assert.Contains("slot 4", vm.SlotStatus);
            Assert.Equal(32000, rig.Noise.Get(4)!.SampleRate);              // resampled to the slot rate
            Assert.True(vm.SlotIsUser);

            Assert.True(vm.ExportWav(outWav));
            Assert.True(File.Exists(outWav));
            Assert.True(WavFile.Read(outWav).Ok);
            Assert.Contains("Exported", vm.SlotStatus);
        }
        finally { File.Delete(wav); File.Delete(outWav); }
    }

    [Fact]
    public async Task Import_errors_are_surfaced_in_the_status_and_leave_the_slot_alone()
    {
        string bad = Temp(".wav"), missing = Temp(".wav");
        try
        {
            File.WriteAllText(bad, "this is not a RIFF file at all");
            using var rig = new SamplingRig();
            Assert.False(await rig.Vm.ImportWavAsync(bad));
            Assert.StartsWith("Import failed:", rig.Vm.SlotStatus);
            Assert.False(rig.Noise.IsUser(1));

            Assert.False(await rig.Vm.ImportWavAsync(missing));
            Assert.StartsWith("Import failed:", rig.Vm.SlotStatus);
            Assert.False(rig.Noise.IsUser(1));
        }
        finally { File.Delete(bad); }
    }

    [Fact]
    public async Task Export_to_an_unwritable_path_reports_the_error()
    {
        using var rig = new SamplingRig();
        await rig.Noise.EnsureBuiltAsync(1);
        Assert.False(rig.Vm.ExportWav(Path.Combine(Path.GetTempPath(), "no-such-dir-" + Guid.NewGuid().ToString("N"), "x.wav")));
        Assert.StartsWith("Export failed:", rig.Vm.SlotStatus);
    }

    [Fact]
    public void Every_new_help_topic_exists_and_the_panels_only_use_known_ones()
    {
        string root = AppContext.BaseDirectory;
        string? dir = AppContext.BaseDirectory;
        while (dir != null && !File.Exists(Path.Combine(dir, "Sambient.slnx"))) dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        root = dir;
        var rx = new System.Text.RegularExpressions.Regex(@"Help\.Topic=""((?:mp|sp)\.[^""]+)""");
        int n = 0;
        foreach (var f in new[] { "MidiPanel.axaml", "SamplingPanel.axaml" })
            foreach (System.Text.RegularExpressions.Match m in rx.Matches(File.ReadAllText(Path.Combine(root, "src", "Sambient.App", "Views", f))))
            { n++; Assert.True(HelpTexts.Contains(m.Groups[1].Value), m.Groups[1].Value); }
        Assert.True(n > 40);
        foreach (var o in MidiPanelViewModel.BuildLayerOptions().Concat(MidiPanelViewModel.BuildAutoOptions("mp.ch.pc"))) Assert.True(HelpTexts.Contains(o.HelpId!));
    }
}
