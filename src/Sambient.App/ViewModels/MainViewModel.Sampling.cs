using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sambient.App.Settings;
using Sambient.Audio;
using Sambient.Dsp.Noise;
using Sambient.Engine;

namespace Sambient.App.ViewModels;

/// <summary>An entry of the input device selector (<see cref="Id"/> -1 = the system default input).</summary>
public sealed record InputDeviceChoice(int Id, string Name)
{
    public override string ToString() => Name;
}

/// <summary>Which sampler buttons are usable in a recorder state (ARM needs a running input: without one nothing would ever arrive).</summary>
public readonly record struct SamplerButtonState(bool CanArm, bool CanStop, bool CanCancel, bool CanEditSlot)
{
    public static SamplerButtonState For(RecorderState state, bool inputOn)
    {
        bool idle = state is RecorderState.Idle or RecorderState.Done;
        bool busy = state is RecorderState.Armed or RecorderState.Recording;
        return new SamplerButtonState(CanArm: idle && inputOn, CanStop: busy, CanCancel: busy, CanEditSlot: idle);
    }
}

/// <summary>Creates a global-parameter knob (label, id, display format, change callback).</summary>
public delegate ParamKnobViewModel GlobalKnobFactory(string label, GlobalParamId id, Func<double, string> format, Action<double> onChange);

/// <summary>
/// The SAMPLING drawer tab: the audio input (device, START / STOP, status, meters), the LINE IN mix controls and the sampler that records
/// the input into the NOISE slots (plus slot rename / revert / WAV import / export). The input is OFF until the user starts it. The engine is
/// re-created when the sample rate changes: <see cref="Tick"/> re-binds the input session to the current engine and resumes the input.
/// </summary>
public sealed partial class SamplingPanelViewModel : ObservableObject, IDisposable
{
    private const int InputFrames = 256;

    private readonly Func<AudioEngine> _getEngine;
    private readonly NoiseBank _noise;
    private readonly AppSettings _settings;
    private readonly Action _save;
    private readonly Action<GlobalParamId, float> _setGlobal;
    private readonly Func<AudioEngine, LineInSession> _sessionFactory;
    private LineInSession? _session;
    private AudioEngine? _boundEngine;
    private SampleRecorderResult? _lastResult;
    private bool _loading;
    private bool _disposed;
    private string? _inputError;

    public ParamKnobViewModel GainKnob { get; }
    public ParamKnobViewModel ReverbSendKnob { get; }
    public ParamKnobViewModel ShimmerSendKnob { get; }
    public ParamKnobViewModel GrainSendKnob { get; }

    public ObservableCollection<InputDeviceChoice> Devices { get; } = new();
    public IReadOnlyList<ChoiceOption> SlotOptions { get; }
    public IReadOnlyList<ChoiceOption> AutoRecOptions { get; }
    public IReadOnlyList<ChoiceOption> CrossfadeOptions { get; }
    public IReadOnlyList<ChoiceOption> CurveOptions { get; }

    [ObservableProperty] private InputDeviceChoice? _selectedDevice;
    [ObservableProperty] private bool _isInputOn;
    [ObservableProperty] private string _inputStatusText = "";
    [ObservableProperty] private double _meterL;
    [ObservableProperty] private double _meterR;
    [ObservableProperty] private bool _clipped;
    [ObservableProperty] private bool _hasSignal;
    [ObservableProperty] private bool _lineMono;
    [ObservableProperty] private bool _lineFx;

    [ObservableProperty] private ChoiceOption _selectedSlot;
    [ObservableProperty] private ChoiceOption _selectedAutoRec;
    [ObservableProperty] private ChoiceOption _selectedCrossfade;
    [ObservableProperty] private ChoiceOption _selectedCurve;
    [ObservableProperty] private bool _normalize;

    [ObservableProperty] private RecorderState _recorderState;
    [ObservableProperty] private string _recorderStateText = "";
    [ObservableProperty] private double _progress;
    [ObservableProperty] private string _progressText = "";
    [ObservableProperty] private string _resultText = "";
    [ObservableProperty] private bool _canArm;
    [ObservableProperty] private bool _canStop;
    [ObservableProperty] private bool _canCancel;
    [ObservableProperty] private bool _canEditSlot = true;

    [ObservableProperty] private string _slotNameInput = "";
    [ObservableProperty] private string _slotCaption = "";
    [ObservableProperty] private bool _slotIsUser;
    [ObservableProperty] private string _slotStatus = "";

    public string InputButtonText => IsInputOn ? "STOP INPUT" : "START INPUT";
    public string LineInNote => "The NOISE layer can play this input live: pick LN.IN as its WAVE.";

    public SamplingPanelViewModel(Func<AudioEngine> getEngine, NoiseBank noise, AppSettings settings, Action save, GlobalKnobFactory knobs,
        Action<GlobalParamId, float> setGlobal, Func<AudioEngine, LineInSession>? sessionFactory = null)
    {
        _getEngine = getEngine; _noise = noise; _settings = settings; _save = save; _setGlobal = setGlobal;
        _sessionFactory = sessionFactory ?? (e => new LineInSession(e));

        SlotOptions = Enumerable.Range(1, NoiseBank.SlotCount).Select(i => new ChoiceOption(i, i.ToString(CultureInfo.InvariantCulture), "sp.slot")).ToList();
        AutoRecOptions = new[] { 0 }.Concat(Enumerable.Range(0, 9).Select(i => -60 + 5 * i))
            .Select(db => new ChoiceOption(db, db == 0 ? "OFF" : db + " dB", "sp.autorec")).ToList();
        CrossfadeOptions = Enumerable.Range(0, 5).Select(s => new ChoiceOption(s, s == 0 ? "OFF" : s + " s", "sp.xfade")).ToList();
        CurveOptions = new List<ChoiceOption> { new(0, "EXP", "sp.curve"), new(1, "LINE", "sp.curve") };

        _selectedSlot = SlotOptions[0];
        _selectedAutoRec = AutoRecOptions.FirstOrDefault(o => o.Value == settings.SamplingAutoRecDb) ?? AutoRecOptions[0];
        _selectedCrossfade = CrossfadeOptions.FirstOrDefault(o => o.Value == settings.SamplingCrossfade) ?? CrossfadeOptions[0];
        _selectedCurve = CurveOptions[settings.SamplingCurveLine ? 1 : 0];
        _normalize = settings.SamplingNormalize;

        // restore the LINE IN mix (app-level) before the knobs read their initial values
        _loading = true;
        setGlobal(GlobalParamId.LineInGain, settings.LineInGain);
        setGlobal(GlobalParamId.LineInMono, settings.LineInMono ? 1f : 0f);
        setGlobal(GlobalParamId.LineInReverbSend, settings.LineInReverbSend);
        setGlobal(GlobalParamId.LineInShimmerSend, settings.LineInShimmerSend);
        setGlobal(GlobalParamId.LineInGrainSend, settings.LineInGrainSend);
        setGlobal(GlobalParamId.LineInFx, settings.LineInFx ? 1f : 0f);
        _lineMono = settings.LineInMono;
        _lineFx = settings.LineInFx;
        _loading = false;

        GainKnob = knobs("GAIN", GlobalParamId.LineInGain, GainText, v => { settings.LineInGain = (float)v; _save(); });
        ReverbSendKnob = knobs("→REV", GlobalParamId.LineInReverbSend, SendText, v => { settings.LineInReverbSend = (int)Math.Round(v); _save(); });
        ShimmerSendKnob = knobs("→SHIM", GlobalParamId.LineInShimmerSend, SendText, v => { settings.LineInShimmerSend = (int)Math.Round(v); _save(); });
        GrainSendKnob = knobs("→GRAIN", GlobalParamId.LineInGrainSend, SendText, v => { settings.LineInGrainSend = (int)Math.Round(v); _save(); });
        GainKnob.HelpId = "sp.gain"; ReverbSendKnob.HelpId = "sp.rev"; ShimmerSendKnob.HelpId = "sp.shim"; GrainSendKnob.HelpId = "sp.grain";
        GrainSendKnob.Load(settings.LineInGrainSend);
        GainKnob.Load(settings.LineInGain);
        ReverbSendKnob.Load(settings.LineInReverbSend);
        ShimmerSendKnob.Load(settings.LineInShimmerSend);

        RefreshSlot(resetName: true);
        UpdateButtons(RecorderState.Idle);
        InputStatusText = StatusFor(null);
    }

    // ------------------------------------------------------------------ display helpers

    /// <summary>LINE IN GAIN knob text: MUTE, -60..0..+6 dB (the LEVEL curve).</summary>
    public static string GainText(double v)
    {
        if (v <= 0) return "MUTE";
        double db = v <= 63.5 ? -60.0 * (1.0 - v / 63.5) : 6.0 * (v - 63.5) / 63.5;
        return (db >= -0.05 && db < 0.05 ? "0.0" : db.ToString("+0.0;-0.0", CultureInfo.InvariantCulture)) + " dB";
    }

    public static string SendText(double v) => v < 0.5 ? "OFF" : Math.Round(v).ToString(CultureInfo.InvariantCulture);

    /// <summary>-60 dBFS..0 dBFS -> 0..1.</summary>
    public static double ToMeter(float peak) => peak <= 0.001f ? 0 : Math.Clamp((20.0 * Math.Log10(peak) + 60.0) / 60.0, 0, 1);

    private string StatusFor(LineInSession? s)
    {
        if (_inputError != null && (s == null || !s.IsOpen)) return _inputError;
        if (s == null || s.Status == InputStatus.Closed) return "Input off — pick a device and press START INPUT.";
        if (s.IsOpen && s.Status == InputStatus.Running) return "Input on: " + s.DeviceName;
        string t = s.StatusText;
        return string.IsNullOrWhiteSpace(t) ? "Input unavailable." : t;
    }

    // ------------------------------------------------------------------ input session

    private LineInSession Session()
    {
        var e = _getEngine();
        if (_session == null || !ReferenceEquals(e, _boundEngine))
        {
            bool wasOn = _session?.IsOpen == true;
            _session?.Dispose();
            _boundEngine = e;
            _session = _sessionFactory(e);
            if (wasOn) _session.Start(SelectedDevice?.Id ?? -1, InputFrames);   // the engine was re-created: pick the input up again
        }
        return _session;
    }

    /// <summary>Lists the input devices (call when the panel is shown). Keeps the stored device selected when it is still there.</summary>
    [RelayCommand]
    public void RefreshDevices()
    {
        IReadOnlyList<AudioDeviceInfo> list;
        try { list = Session().GetDevices(); } catch (Exception) { list = Array.Empty<AudioDeviceInfo>(); }
        string? want = SelectedDevice != null && SelectedDevice.Id >= 0 ? SelectedDevice.Name : _settings.InputDeviceName;
        _loading = true;
        try
        {
            Devices.Clear();
            Devices.Add(new InputDeviceChoice(-1, "System default input"));
            foreach (var d in list) Devices.Add(new InputDeviceChoice(d.Id, d.Name));
            SelectedDevice = Devices.FirstOrDefault(d => d.Id >= 0 && d.Name == want) ?? Devices[0];
        }
        finally { _loading = false; }
    }

    partial void OnSelectedDeviceChanged(InputDeviceChoice? value)
    {
        if (_loading || value == null) return;
        _settings.InputDeviceName = value.Id >= 0 ? value.Name : null;
        _save();
        if (IsInputOn) StartInput();            // switch the running input to the new device
    }

    [RelayCommand]
    public void ToggleInput()
    {
        if (IsInputOn) StopInput(); else StartInput();
    }

    public void StartInput()
    {
        LineInSession s;
        _inputError = null;
        try
        {
            s = Session();
            if (Devices.Count == 0) RefreshDevices();
            s.Start(SelectedDevice?.Id ?? -1, InputFrames);
        }
        catch (Exception ex)
        {
            IsInputOn = false;
            _inputError = "Audio input unavailable: " + ex.Message;
            InputStatusText = _inputError;
            return;
        }
        IsInputOn = s.IsOpen;
        InputStatusText = StatusFor(s);
        OnPropertyChanged(nameof(InputButtonText));
    }

    public void StopInput()
    {
        _inputError = null;
        // an armed / running recording would wait forever without input
        var e = _getEngine();
        if (e.Sampler.State is RecorderState.Armed or RecorderState.Recording) e.Sampler.Cancel();
        _session?.Stop();
        IsInputOn = false;
        InputStatusText = StatusFor(_session);
        OnPropertyChanged(nameof(InputButtonText));
    }

    partial void OnIsInputOnChanged(bool value) => OnPropertyChanged(nameof(InputButtonText));

    [RelayCommand]
    private void ResetClip() => _getEngine().Line.ResetClip();

    partial void OnLineMonoChanged(bool value)
    {
        if (_loading) return;
        _setGlobal(GlobalParamId.LineInMono, value ? 1f : 0f);
        _settings.LineInMono = value; _save();
    }

    partial void OnLineFxChanged(bool value)
    {
        if (_loading) return;
        _setGlobal(GlobalParamId.LineInFx, value ? 1f : 0f);
        _settings.LineInFx = value; _save();
    }

    // ------------------------------------------------------------------ sampling options

    partial void OnSelectedAutoRecChanged(ChoiceOption value) { _settings.SamplingAutoRecDb = value.Value; _save(); }
    partial void OnSelectedCrossfadeChanged(ChoiceOption value) { _settings.SamplingCrossfade = value.Value; _save(); }
    partial void OnSelectedCurveChanged(ChoiceOption value) { _settings.SamplingCurveLine = value.Value == 1; _save(); }
    partial void OnNormalizeChanged(bool value) { _settings.SamplingNormalize = value; _save(); }
    partial void OnSelectedSlotChanged(ChoiceOption value) => RefreshSlot(resetName: true);

    /// <summary>The slot number (1..8) the recording / slot actions address.</summary>
    public int Slot => SelectedSlot.Value;

    /// <summary>Post-processing chosen in the panel (name, crossfade, curve, normalise), used by recording and WAV import.</summary>
    public SampleProcessing BuildProcessing(string name)
        => new(name, SelectedCrossfade.Value, SelectedCurve.Value == 1 ? CrossfadeCurve.Line : CrossfadeCurve.Exp, Normalize);

    /// <summary>The options <see cref="Arm"/> passes to the sampler. A user slot keeps its name; a factory slot becomes RECn.</summary>
    public SamplingOptions BuildOptions()
    {
        int slot = Slot;
        string name = _noise.IsUser(slot) ? _noise.GetName(slot) : "REC" + slot;
        float? thresh = SelectedAutoRec.Value == 0 ? null : SelectedAutoRec.Value;
        return new SamplingOptions(slot, BuildProcessing(name), thresh);
    }

    // ------------------------------------------------------------------ recording

    [RelayCommand]
    public void Arm()
    {
        if (!CanArm) return;
        try
        {
            if (_getEngine().Sampler.Arm(BuildOptions())) { ResultText = ""; Tick(); }
            else ResultText = "The sampler is busy.";
        }
        catch (ArgumentOutOfRangeException) { ResultText = "Invalid slot."; }
    }

    [RelayCommand] public void StopRecording() { if (CanStop) { _getEngine().Sampler.Stop(); } }
    [RelayCommand] public void CancelRecording() { if (CanCancel) { _getEngine().Sampler.Cancel(); } }

    private void UpdateButtons(RecorderState state)
    {
        var b = SamplerButtonState.For(state, IsInputOn);
        CanArm = b.CanArm; CanStop = b.CanStop; CanCancel = b.CanCancel; CanEditSlot = b.CanEditSlot;
        RecorderState = state;
        RecorderStateText = state switch
        {
            RecorderState.Armed => SelectedAutoRec.Value == 0 ? "Starting…" : $"Waiting for signal above {SelectedAutoRec.Value} dB…",
            RecorderState.Recording => "Recording…",
            RecorderState.Processing => "Processing…",
            RecorderState.Done => "Done",
            _ => IsInputOn ? "Ready" : "Start the input first",
        };
    }

    // ------------------------------------------------------------------ slot actions

    private void RefreshSlot(bool resetName)
    {
        int s = Slot;
        string name = _noise.GetName(s);
        SlotIsUser = _noise.IsUser(s);
        SlotCaption = $"SLOT {s}: {name} · {(SlotIsUser ? "user sample" : "factory")}";
        if (resetName) SlotNameInput = name;
    }

    /// <summary>Renames the selected slot's sample (4..8 characters, normalised). Returns the stored name, or null when the slot is not ready.</summary>
    public string? RenameSlot()
    {
        if (!CanEditSlot) return null;
        string? n = _noise.Rename(Slot, SlotNameInput);
        SlotStatus = n == null ? "The slot is not ready yet." : "Renamed to " + n;
        RefreshSlot(resetName: true);
        return n;
    }

    [RelayCommand] private void Rename() => RenameSlot();

    /// <summary>Brings the factory texture back into the selected slot.</summary>
    [RelayCommand]
    public async Task RevertSlot()
    {
        if (!CanEditSlot || !SlotIsUser) return;
        await _noise.RevertToFactory(Slot);
        SlotStatus = "Factory texture restored.";
        RefreshSlot(resetName: true);
    }

    /// <summary>Imports a WAV file into the selected slot with the panel's crossfade / curve / normalise options. Errors end up in <see cref="SlotStatus"/>.</summary>
    public async Task<bool> ImportWavAsync(string path)
    {
        if (!CanEditSlot) { SlotStatus = "Wait until the recording has finished."; return false; }
        int slot = Slot;
        string name = Path.GetFileNameWithoutExtension(path);
        var processing = BuildProcessing(name);
        (NoiseSample? Sample, string? Error) r;
        try { r = await Task.Run(() => WavFile.Import(path, processing)); }
        catch (Exception ex) { r = (null, ex.Message); }
        if (r.Sample == null) { SlotStatus = "Import failed: " + (r.Error ?? "unknown error"); return false; }
        _noise.Set(slot, r.Sample);
        SlotStatus = $"Imported {r.Sample.Name} into slot {slot}.";
        RefreshSlot(resetName: Slot == slot);
        return true;
    }

    /// <summary>Writes the selected slot's sample to a WAV file. Returns true on success; errors end up in <see cref="SlotStatus"/>.</summary>
    public bool ExportWav(string path)
    {
        var s = _noise.Get(Slot);
        if (s == null) { SlotStatus = "The slot is not ready yet."; return false; }
        string? err = WavFile.Write(path, s);
        SlotStatus = err == null ? "Exported " + Path.GetFileName(path) : "Export failed: " + err;
        return err == null;
    }

    /// <summary>Suggested file name for an export of the selected slot.</summary>
    public string SuggestedExportName => _noise.GetName(Slot).Trim('_', ' ') + ".wav";

    // ------------------------------------------------------------------ timer

    /// <summary>UI timer step (30 Hz): meters, input status, recorder state / progress / result, slot caption.</summary>
    public void Tick()
    {
        if (_disposed) return;
        if (_session != null) Session();                    // follows an engine swap
        var e = _getEngine();
        var s = _session;
        bool on = s?.IsOpen == true;
        if (on != IsInputOn) { IsInputOn = on; }
        InputStatusText = StatusFor(s);
        if (on)
        {
            MeterL = ToMeter(e.Line.PeakLeft); MeterR = ToMeter(e.Line.PeakRight);
            Clipped = e.Line.Clipped; HasSignal = e.Line.HasSignal;
        }
        else { MeterL = MeterR = 0; Clipped = false; HasSignal = false; }

        var sam = e.Sampler;
        var st = sam.State;
        UpdateButtons(st);
        Progress = st is RecorderState.Recording or RecorderState.Processing ? sam.Progress : 0;
        ProgressText = st is RecorderState.Recording or RecorderState.Processing
            ? $"{sam.RecordedSeconds.ToString("0.0", CultureInfo.InvariantCulture)} s / {SampleDsp.MaxSeconds} s" : "";
        var r = sam.LastResult;
        if (r != null && !ReferenceEquals(r, _lastResult))
        {
            _lastResult = r;
            ResultText = r.Ok ? $"Stored in slot {r.Slot} as {r.Sample!.Name}." : "Recording failed: " + r.Error;
        }
        RefreshSlot(resetName: false);
    }

    public void Dispose()
    {
        _disposed = true;
        _session?.Dispose();
        _session = null;
    }
}

public partial class MainViewModel
{
    /// <summary>View model of the SAMPLING drawer tab (<c>Views/SamplingPanel</c>).</summary>
    public SamplingPanelViewModel SamplingUi { get; private set; } = null!;

    /// <summary>Called once from the constructor after the knobs / extras exist.</summary>
    private void InitSamplingPanel()
    {
        SamplingUi = new SamplingPanelViewModel(() => Engine, _noise, _settings, MarkSettingsDirty,
            (label, id, fmt, onChange) => AddGlobalKnob(label, id, fmt, false, onChange),
            (id, v) => Engine.SetGlobal(id, v));
        SamplingUi.GainKnob.LatchEnabled = MidiLatch;
        SamplingUi.ReverbSendKnob.LatchEnabled = MidiLatch;
        SamplingUi.ShimmerSendKnob.LatchEnabled = MidiLatch;
        SamplingUi.GrainSendKnob.LatchEnabled = MidiLatch;
    }

    private void TickSamplingPanel() => SamplingUi.Tick();
}
