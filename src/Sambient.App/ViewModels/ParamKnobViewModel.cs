using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using Sambient.Control;

namespace Sambient.App.ViewModels;

/// <summary>
/// One knob bound to one engine parameter. UI edits write the engine immediately (lock-free store). MIDI CCs call
/// <see cref="SetFromMidi"/> on the MIDI thread: the engine is written directly and the UI value is picked up by the
/// 30 Hz timer (<see cref="ApplyPendingMidi"/>), so no dispatcher post per CC message.
/// </summary>
public sealed partial class ParamKnobViewModel : ObservableObject
{
    private readonly Func<double, string> _format;
    private readonly Action<double> _apply;
    private double _pending;
    private int _dirty;
    private bool _loading;
    private PickupLatch _latch;                 // MIDI thread only
    private double _curNorm;                    // stored value, normalized 0..1 (any thread; the latch compares against it)
    private int _latchOn;
    private double _pickupDir, _pickupPos;      // published by the MIDI thread for the 30 Hz UI refresh

    /// <summary>Display label (may change at run time, e.g. FX SPEED -> TIME).</summary>
    [ObservableProperty] private string _label;
    /// <summary>Tooltip topic id (see <c>HelpTexts</c>); defaults to "knob.&lt;target&gt;" and follows the context for the structure / FX dependent knobs.</summary>
    [ObservableProperty] private string _helpId;
    /// <summary>Parameter id used by the MIDI map (enum name, e.g. "Cutoff").</summary>
    public string MidiTarget { get; }
    public double Minimum { get; }
    public double Maximum { get; }
    public double DefaultValue { get; }
    public bool IsBipolar { get; }
    public ICommand? LearnCommand { get; set; }
    public ICommand? ClearMappingCommand { get; set; }

    [ObservableProperty] private double _value;
    [ObservableProperty] private string _displayText = "";
    [ObservableProperty] private bool _isLearning;
    /// <summary>LATCH mode: 0 when the MIDI knob has taken over (or Jump mode), +1 / -1 while it waits and has to be turned up / down.</summary>
    [ObservableProperty] private int _pickupDirection;
    /// <summary>Physical position (0..1) of the MIDI knob while it waits for pickup.</summary>
    [ObservableProperty] private double _pickupPosition;
    /// <summary>False greys the knob out and ignores the mouse (e.g. BALANCE on ATMOS1).</summary>
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(Opacity))] private bool _isEnabled = true;
    public double Opacity => IsEnabled ? 1.0 : 0.35;

    public ParamKnobViewModel(string label, string midiTarget, double min, double max, double def, bool bipolar,
        Func<double, string> format, Action<double> apply, double? initial = null)
    {
        _helpId = "knob." + midiTarget.ToLowerInvariant();
        _label = label; MidiTarget = midiTarget; Minimum = min; Maximum = max; DefaultValue = def; IsBipolar = bipolar;
        _format = format; _apply = apply;
        _value = initial ?? def;
        _displayText = format(_value);
        _curNorm = ToNorm(_value);
    }

    private double ToNorm(double v) => Maximum > Minimum ? Math.Clamp((v - Minimum) / (Maximum - Minimum), 0, 1) : 0;

    /// <summary>Jump (false, default) or Latch / pickup (true) for the MIDI CC of this knob. Any thread.</summary>
    public bool LatchEnabled
    {
        get => Volatile.Read(ref _latchOn) != 0;
        set { Volatile.Write(ref _latchOn, value ? 1 : 0); if (!value) ResetPickup(); }
    }

    /// <summary>Forgets the pickup state (layer change, palette load): the knob has to find the stored value again. Any thread.</summary>
    public void ResetPickup()
    {
        lock (_pickupLock) _latch.Reset();
        Volatile.Write(ref _pickupDir, 0);
        Volatile.Write(ref _dirty2, 1);
    }

    private readonly object _pickupLock = new();     // MIDI thread vs UI-thread reset; uncontended, no allocation
    private int _dirty2;

    partial void OnValueChanged(double value)
    {
        _curNorm = ToNorm(value);
        if (!_loading) _apply(value);
        DisplayText = _format(value);
        if (!_loading && !_fromMidi) UserChanged?.Invoke(this);
        if (!_loading) Touched?.Invoke(this);
    }

    /// <summary>Raised after any value change that is not a reload (UI or MIDI): the LCD shows the parameter name and value.</summary>
    public Action<ParamKnobViewModel>? Touched { get; set; }

    private bool _fromMidi;
    /// <summary>Raised when the USER changed the value (not MIDI input, not a reload): drives TX.CC.</summary>
    public Action<ParamKnobViewModel>? UserChanged { get; set; }

    /// <summary>Shows <paramref name="value"/> without writing it to the engine (the engine already holds it, e.g. after a layer switch).</summary>
    public void Load(double value)
    {
        _loading = true;
        try { Value = Math.Clamp(value, Minimum, Maximum); }
        finally { _loading = false; }
        DisplayText = _format(Value);
        _curNorm = ToNorm(Value);
    }

    public void RefreshDisplay() => DisplayText = _format(Value);

    /// <summary>Pushes the current value into the engine (e.g. after the engine was recreated).</summary>
    public void Reapply() => _apply(Value);

    /// <summary>MIDI thread: normalized 0..1.</summary>
    public void SetFromMidi(double normalized)
    {
        normalized = Math.Clamp(normalized, 0, 1);
        if (LatchEnabled)
        {
            bool pass;
            lock (_pickupLock)
            {
                pass = _latch.Process(normalized * 127.0, Volatile.Read(ref _curNorm) * 127.0);
                Volatile.Write(ref _pickupDir, _latch.WaitingDirection);
                Volatile.Write(ref _pickupPos, normalized);
            }
            Volatile.Write(ref _dirty2, 1);
            if (!pass) return;
        }
        double v = Minimum + normalized * (Maximum - Minimum);
        Volatile.Write(ref _curNorm, normalized);
        _apply(v);
        Volatile.Write(ref _pending, v);
        Volatile.Write(ref _dirty, 1);
    }

    /// <summary>UI thread (timer).</summary>
    public void ApplyPendingMidi()
    {
        if (Interlocked.Exchange(ref _dirty2, 0) == 1)
        {
            PickupDirection = (int)Volatile.Read(ref _pickupDir);
            PickupPosition = Volatile.Read(ref _pickupPos);
        }
        if (Interlocked.Exchange(ref _dirty, 0) != 1) return;
        _fromMidi = true;
        try { Value = Volatile.Read(ref _pending); }
        finally { _fromMidi = false; }
    }
}

public sealed record WaveOption(int Index, string Name, bool IsAvailable, bool IsNoise = false)
{
    /// <summary>Greys the entry out in a stepper / segmented list.</summary>
    public bool IsEnabled => IsAvailable;
    /// <summary>Tooltip topic: the WAVE recipe / noise texture description.</summary>
    public string HelpId => !IsAvailable ? "wave.na" : IsNoise ? $"noise.{Index}" : $"wave.{Index}";
    public string Text => IsAvailable ? $"{Index} {Name}" : $"{Index} (n/a)";
    public double Opacity => IsAvailable ? 1.0 : 0.4;
}

public sealed record FilterOption(Sambient.Engine.FilterType Type, string Text)
{
    /// <summary>Greys the entry out in a stepper / segmented list.</summary>
    public bool IsEnabled => true;
    public string HelpId => Type switch
    {
        Sambient.Engine.FilterType.LowPass => "filter.lpf",
        Sambient.Engine.FilterType.HighPass => "filter.hpf",
        Sambient.Engine.FilterType.BandPass => "filter.bpf",
        _ => "filter.off",
    };
}

public sealed record PlayModeOption(Sambient.Dsp.Noise.SamplePlayMode Mode, string Text)
{
    /// <summary>Greys the entry out in a stepper / segmented list.</summary>
    public bool IsEnabled => true;
    public string HelpId => Mode == Sambient.Dsp.Noise.SamplePlayMode.Loop ? "playmode.loop" : "playmode.shot";
}

public sealed record ReverbOption(Sambient.Dsp.Effects.ReverbType Type, string Text)
{
    /// <summary>Greys the entry out in a stepper / segmented list.</summary>
    public bool IsEnabled => true;
    public string HelpId => $"reverb.type.{(int)Type}";
}

public sealed record FxOption(Sambient.Dsp.Effects.MasterFxType Type, string Text, string SpeedLabel, string AmountLabel)
{
    /// <summary>Greys the entry out in a stepper / segmented list.</summary>
    public bool IsEnabled => true;
    public string HelpId => $"fx.type.{(int)Type}";
}
