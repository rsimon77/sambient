using CommunityToolkit.Mvvm.ComponentModel;
using Sambient.Dsp.Wavetables;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.App.ViewModels;

/// <summary>
/// Instrument extras: classic polyphony budget readout, MIDI knob latch (pickup), pitch bend range, the DICE (arp probability)
/// knob, user WAVE names (WT.RN, stored in the project) and the pattern length in bars.
/// </summary>
public partial class MainViewModel
{
    /// <summary>DICE: probability that an arpeggiator note sounds (25..100 %); shown in the voice section while ARP is selected.</summary>
    public ParamKnobViewModel ArpProbabilityKnob { get; private set; } = null!;

    /// <summary>MIDI CC knob mode: false = Jump, true = Latch / pickup (app setting).</summary>
    [ObservableProperty] private bool _midiLatch;
    /// <summary>Pitch bend range in semitones 0..24 (app setting; a global engine parameter).</summary>
    [ObservableProperty] private decimal? _pitchBendRangeValue = 2;
    /// <summary>Classic polyphony budget on / off (app setting).</summary>
    [ObservableProperty] private bool _classicBudget;
    /// <summary>"OSC 27/34": oscillators in use against the classic limit.</summary>
    [ObservableProperty] private string _oscText = "OSC 0/34";
    /// <summary>Pattern length in bars (0 = AUTO), saved in the palette.</summary>
    [ObservableProperty] private decimal? _patternBarsValue = 0;

    /// <summary>Diagnostic / test access to the engine's parameter store.</summary>
    public ParameterStore ParamsForTest => _params;

    /// <summary>Diagnostic / test access to the sequencer.</summary>
    public Sequencer SeqForTest => Seq;

    private bool _extrasLoading;

    /// <summary>Called once from the constructor (after the knobs exist, before the first layer selection).</summary>
    private void InitExtras()
    {
        ArpProbabilityKnob = AddSelKnob("DICE", ParamId.ArpProbability, v => $"{v:0}%");

        _extrasLoading = true;
        try
        {
            MidiLatch = _settings.MidiLatch;
            PitchBendRangeValue = (decimal)Math.Clamp(_settings.PitchBendRange, 0, 24);
            ClassicBudget = _settings.ClassicBudget;
        }
        finally { _extrasLoading = false; }
        Engine.SetGlobal(GlobalParamId.PitchBendRange, (float)(PitchBendRangeValue ?? 2));
        Engine.SetGlobal(GlobalParamId.ClassicBudget, ClassicBudget ? 1f : 0f);
        ApplyLatchMode();
        RefreshWaveNames(updateUi: false);
    }

    // ------------------------------------------------------------ latch

    partial void OnMidiLatchChanged(bool value)
    {
        ApplyLatchMode();
        if (_extrasLoading) return;
        _settings.MidiLatch = value;
        _settings.Save();
    }

    private void ApplyLatchMode()
    {
        foreach (var k in AllKnobs()) k.LatchEnabled = MidiLatch;
    }

    /// <summary>Layer change / palette load: every latched knob has to find the stored value again.</summary>
    private void ResetPickupAll()
    {
        foreach (var k in AllKnobs()) k.ResetPickup();
    }

    // ------------------------------------------------------------ pitch bend range + budget

    partial void OnPitchBendRangeValueChanged(decimal? value)
    {
        if (value is not { } d) return;
        int v = Math.Clamp((int)d, 0, 24);
        Engine.SetGlobal(GlobalParamId.PitchBendRange, v);
        if (_extrasLoading) return;
        _settings.PitchBendRange = v;
        _settings.Save();
    }

    partial void OnClassicBudgetChanged(bool value)
    {
        Engine.SetGlobal(GlobalParamId.ClassicBudget, value ? 1f : 0f);
        if (_extrasLoading) return;
        _settings.ClassicBudget = value;
        _settings.Save();
    }

    private void TickExtras()
    {
        var e = Engine;
        OscText = $"OSC {e.OscillatorsUsed}/{e.OscillatorLimit}";
    }

    // ------------------------------------------------------------ WAVE names

    /// <summary>The name shown for synth WAVE <paramref name="wave"/>: the project's user name, else the default short name.</summary>
    internal string WaveDisplayName(int wave)
        => _session.Project.GetWaveName(wave) ?? (WaveRecipes.TryGet(wave, out var r) ? r.ShortName : $"W{wave}");

    /// <summary>True when the layer editor shows a synth layer (the NOISE layer's sample slots cannot be renamed).</summary>
    public bool CanRenameWave => !IsNoiseLayer;

    /// <summary>The currently selected WAVE's index (1..32) or 0 on the NOISE layer.</summary>
    public int RenameWaveIndex => IsNoiseLayer ? 0 : SelectedWave?.Index ?? 0;

    public string CurrentWaveUserName => _session.Project.GetWaveName(RenameWaveIndex) ?? "";

    /// <summary>Sets (or, with a blank name, resets) the user name of the selected synth WAVE. False when the name is invalid.</summary>
    public bool RenameCurrentWave(string? name)
    {
        int w = RenameWaveIndex;
        if (w == 0) return false;
        if (!string.IsNullOrWhiteSpace(name) && Project.NormalizeWaveName(name) == null) return false;
        _session.Project.SetWaveName(w, name);
        RefreshWaveNames(updateUi: true);
        return true;
    }

    /// <summary>Rebuilds the synth WAVE options from the project's names (project open, rename).</summary>
    private void RefreshWaveNames(bool updateUi)
    {
        var arr = (WaveOption[])_synthWaves;
        for (int i = 1; i <= arr.Length; i++)
            if (WaveRecipes.TryGet(i, out _)) arr[i - 1] = new WaveOption(i, WaveDisplayName(i), true);
        if (!updateUi || IsNoiseLayer) return;
        bool was = _loading;
        _loading = true;
        try
        {
            int sel = Math.Clamp(SelectedWave?.Index ?? 1, 1, arr.Length);
            Waves = new List<WaveOption>(arr);          // a new list instance makes the combo box re-read the names
            SelectedWave = Waves[sel - 1];
        }
        finally { _loading = was; }
    }

    // ------------------------------------------------------------ pattern bars

    partial void OnPatternBarsValueChanged(decimal? value)
    {
        OnPropertyChanged(nameof(PatternBarsText));
        if (_extrasLoading || _loading || value is not { } d) return;
        Seq.PatternBars = Math.Clamp((int)d, 0, 512);
    }

    public string PatternBarsText => (PatternBarsValue ?? 0) == 0 ? "AUTO" : PatternBarsValue == 1 ? "1 bar" : $"{(int)PatternBarsValue!.Value} bars";

    /// <summary>Shows the palette's pattern length (palette load / switch) without writing it back.</summary>
    private void RefreshExtras()
    {
        bool was = _extrasLoading;
        _extrasLoading = true;
        try { PatternBarsValue = (decimal)Seq.PatternBars; }
        finally { _extrasLoading = was; }
    }
}
