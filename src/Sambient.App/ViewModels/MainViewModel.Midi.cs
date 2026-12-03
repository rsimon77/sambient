using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sambient.Control;

namespace Sambient.App.ViewModels;

/// <summary>What the MIDI panel needs from the MIDI hub (a seam so the panel logic can be tested without CoreMIDI).</summary>
public interface IMidiPanelSource
{
    /// <summary>Every port the system reported at the last rescan.</summary>
    IReadOnlyList<MidiPortInfo> Ports { get; }
    /// <summary>Input names that are selected: the explicit list, or the default (Launchkey) inputs.</summary>
    IReadOnlyList<string> SelectedInputNames { get; }
    IReadOnlyList<string> OpenInputs { get; }
    IReadOnlyList<string> OpenOutputs { get; }
    /// <summary>Tempo of the external clock while following one, else null.</summary>
    double? ExternalBpm { get; }
    /// <summary>True while following an external clock that has not delivered a tempo yet.</summary>
    bool WaitingForClock { get; }
    void Rescan();
    /// <summary>Applies changed ports / clock settings.</summary>
    void ApplySettings();
}

/// <summary>Adapter: <see cref="MidiHub"/> as <see cref="IMidiPanelSource"/>.</summary>
public sealed class MidiHubPanelSource : IMidiPanelSource
{
    private readonly MidiHub _hub;
    public MidiHubPanelSource(MidiHub hub) => _hub = hub;
    public IReadOnlyList<MidiPortInfo> Ports => _hub.AvailablePorts;
    public IReadOnlyList<string> SelectedInputNames => _hub.SelectedInputNames();
    public IReadOnlyList<string> OpenInputs => _hub.OpenInputs;
    public IReadOnlyList<string> OpenOutputs => _hub.OpenOutputs;
    public double? ExternalBpm => _hub.ExternalBpm;
    public bool WaitingForClock => _hub.Settings.ClockSource == MidiClockSource.Midi && _hub.ExternalBpm == null;
    public void Rescan() => _hub.Rescan();
    public void ApplySettings() => _hub.ApplySettings();
}

/// <summary>One port in the input / output checklist.</summary>
public sealed partial class MidiPortItemViewModel : ObservableObject
{
    private readonly Action<MidiPortItemViewModel, bool> _changed;
    internal bool Loading;

    public MidiPortItemViewModel(string name, Action<MidiPortItemViewModel, bool> changed) { Name = name; _changed = changed; }

    public string Name { get; }
    [ObservableProperty] private bool _isSelected;
    /// <summary>The port exists right now (a selected port that was unplugged stays listed, greyed).</summary>
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(StateText))] private bool _isPresent = true;
    /// <summary>The port is really open.</summary>
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(StateText))] private bool _isOpen;

    public string StateText => !IsPresent ? "not connected" : IsOpen ? "open" : "";

    partial void OnIsSelectedChanged(bool value) { if (!Loading) _changed(this, value); }
}

/// <summary>A channel selector (OFF/1..16, AUTO/1..16, ANY ...): a combo box bound to one <see cref="MidiSettings"/> value.</summary>
public sealed partial class MidiChannelChoiceViewModel : ObservableObject
{
    private readonly Func<int> _get;
    private readonly Action<int> _set;
    private bool _loading;

    public MidiChannelChoiceViewModel(string label, IReadOnlyList<ChoiceOption> options, Func<int> get, Action<int> set)
    {
        Label = label; Options = options; _get = get; _set = set;
        Reload();
    }

    public string Label { get; }
    public IReadOnlyList<ChoiceOption> Options { get; }
    [ObservableProperty] private ChoiceOption? _selected;
    public int Value => Selected?.Value ?? 0;

    /// <summary>Shows the settings value without writing it back.</summary>
    public void Reload()
    {
        _loading = true;
        try { int v = _get(); Selected = Options.FirstOrDefault(o => o.Value == v) ?? Options[0]; }
        finally { _loading = false; }
    }

    partial void OnSelectedChanged(ChoiceOption? value) { if (!_loading && value != null) _set(value.Value); }
}

/// <summary>An input-port entry of the CLOCK IN list (<see cref="Name"/> null = the first open input).</summary>
public sealed record ClockPortChoice(string? Name, string Text)
{
    public override string ToString() => Text;
}

/// <summary>
/// The MIDI drawer tab: port checklists, channels, program change / controller / thru / sensing flags, clock. Every change is written to
/// the shared <see cref="MidiSettings"/> and saved; ports and the clock source are applied through the hub (<see cref="IMidiPanelSource"/>).
/// </summary>
public sealed partial class MidiPanelViewModel : ObservableObject
{
    public const string HelpLayerChannel = "mp.ch.layer", HelpAutoChannel = "mp.ch.auto", HelpPatternChannel = "mp.ch.pt",
        HelpOutChannel = "mp.ch.out", HelpProgramChannel = "mp.ch.pc";

    private readonly MidiSettings _s;
    private readonly IMidiPanelSource _src;
    private readonly Action _save;
    private bool _loading;

    public ObservableCollection<MidiPortItemViewModel> Inputs { get; } = new();
    public ObservableCollection<MidiPortItemViewModel> Outputs { get; } = new();
    public IReadOnlyList<MidiChannelChoiceViewModel> LayerChannels { get; }
    public MidiChannelChoiceViewModel AutoChannel { get; }
    public MidiChannelChoiceViewModel PatternChannel { get; }
    public IReadOnlyList<MidiChannelChoiceViewModel> OutChannels { get; }
    public MidiChannelChoiceViewModel ProgramChannel { get; }
    public IReadOnlyList<ChoiceOption> ClockSources { get; }
    public ObservableCollection<ClockPortChoice> ClockInputs { get; } = new();

    [ObservableProperty] private bool _rxProgramChange;
    [ObservableProperty] private bool _txProgramChange;
    [ObservableProperty] private bool _txCc;
    [ObservableProperty] private bool _thru;
    [ObservableProperty] private bool _txActiveSensing;
    [ObservableProperty] private bool _rxActiveSensing;
    [ObservableProperty] private bool _txClock;
    [ObservableProperty] private ChoiceOption? _selectedClockSource;
    [ObservableProperty] private ClockPortChoice? _selectedClockInput;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsExternalClock))] private bool _followsExternalClock;
    [ObservableProperty] private string _externalBpmText = "";

    public bool IsExternalClock => FollowsExternalClock;

    // ---- channel option lists (OFF / 1..16 / ANY, AUTO / 1..16)

    /// <summary>OFF, 1..16 (layer channels).</summary>
    public static IReadOnlyList<ChoiceOption> BuildLayerOptions()
        => Enumerable.Range(0, 17).Select(v => new ChoiceOption(v, MidiChannels.Label(v), HelpLayerChannel)).ToList();
    /// <summary>OFF, 1..16, ANY (AUTO channel and PT.CH).</summary>
    public static IReadOnlyList<ChoiceOption> BuildAnyOptions(string help)
        => Enumerable.Range(0, 18).Select(v => new ChoiceOption(v, MidiChannels.Label(v), help)).ToList();
    /// <summary>AUTO, 1..16 (O.CH and PC channel).</summary>
    public static IReadOnlyList<ChoiceOption> BuildAutoOptions(string help)
        => Enumerable.Range(0, 17).Select(v => new ChoiceOption(v, MidiChannels.AutoLabel(v), help)).ToList();

    public MidiPanelViewModel(MidiSettings settings, IMidiPanelSource source, Action save)
    {
        _s = settings; _src = source; _save = save;
        var layerOpts = BuildLayerOptions();
        var autoOpts = BuildAnyOptions(HelpAutoChannel);
        var ptOpts = BuildAnyOptions(HelpPatternChannel);
        var outOpts = BuildAutoOptions(HelpOutChannel);
        var pcOpts = BuildAutoOptions(HelpProgramChannel);
        var lc = new List<MidiChannelChoiceViewModel>();
        var oc = new List<MidiChannelChoiceViewModel>();
        for (int i = 0; i < MidiChannels.Layers; i++)
        {
            int l = i;
            lc.Add(new MidiChannelChoiceViewModel($"L{l + 1}", layerOpts, () => _s.LayerChannels[l], v => Edit(() => _s.LayerChannels[l] = v)));
            oc.Add(new MidiChannelChoiceViewModel($"L{l + 1}", outOpts, () => _s.OutChannels[l], v => Edit(() => _s.OutChannels[l] = v)));
        }
        LayerChannels = lc; OutChannels = oc;
        AutoChannel = new("AUTO", autoOpts, () => _s.AutoChannel, v => Edit(() => _s.AutoChannel = v));
        PatternChannel = new("PT.CH", ptOpts, () => _s.PatternChannel, v => Edit(() => _s.PatternChannel = v));
        ProgramChannel = new("PC.CH", pcOpts, () => _s.ProgramChannel, v => Edit(() => _s.ProgramChannel = v));
        ClockSources = new List<ChoiceOption> { new((int)MidiClockSource.Internal, "INT", "mp.clock.source"), new((int)MidiClockSource.Midi, "MIDI", "mp.clock.source") };
        LoadFromSettings();
        Refresh();
    }

    /// <summary>Re-reads every value from the settings (after the settings object changed from outside).</summary>
    public void LoadFromSettings()
    {
        _loading = true;
        try
        {
            foreach (var c in LayerChannels) c.Reload();
            foreach (var c in OutChannels) c.Reload();
            AutoChannel.Reload(); PatternChannel.Reload(); ProgramChannel.Reload();
            RxProgramChange = _s.RxProgramChange; TxProgramChange = _s.TxProgramChange; TxCc = _s.TxCc; Thru = _s.Thru;
            TxActiveSensing = _s.TxActiveSensing; RxActiveSensing = _s.RxActiveSensing; TxClock = _s.TxClock;
            SelectedClockSource = ClockSources.First(o => o.Value == (int)_s.ClockSource);
            FollowsExternalClock = _s.ClockSource == MidiClockSource.Midi;
        }
        finally { _loading = false; }
    }

    private void Edit(Action change)
    {
        if (_loading) return;
        change();
        _save();
    }

    // ---- flags (take effect at once: the hub reads the settings live)

    partial void OnRxProgramChangeChanged(bool value) => Edit(() => _s.RxProgramChange = value);
    partial void OnTxProgramChangeChanged(bool value) => Edit(() => _s.TxProgramChange = value);
    partial void OnTxCcChanged(bool value) => Edit(() => _s.TxCc = value);
    partial void OnThruChanged(bool value) => Edit(() => _s.Thru = value);
    partial void OnTxActiveSensingChanged(bool value) => Edit(() => _s.TxActiveSensing = value);
    partial void OnRxActiveSensingChanged(bool value) => Edit(() => _s.RxActiveSensing = value);

    // ---- clock (needs ApplySettings: the hub (un)hooks the sequencer clock)

    partial void OnTxClockChanged(bool value) { if (_loading) return; Edit(() => _s.TxClock = value); _src.ApplySettings(); }

    partial void OnSelectedClockSourceChanged(ChoiceOption? value)
    {
        if (value == null) return;
        FollowsExternalClock = value.Value == (int)MidiClockSource.Midi;
        if (_loading) return;
        Edit(() => _s.ClockSource = (MidiClockSource)value.Value);
        _src.ApplySettings();
        Tick();
    }

    partial void OnSelectedClockInputChanged(ClockPortChoice? value)
    {
        if (_loading || value == null) return;
        Edit(() => _s.ClockInputPort = value.Name);
        _src.ApplySettings();
    }

    // ---- ports

    [RelayCommand]
    private void Rescan()
    {
        _src.Rescan();
        Refresh();
    }

    /// <summary>Rebuilds the port checklists from the hub (call on the UI thread after PortsChanged).</summary>
    public void Refresh()
    {
        var selIn = _src.SelectedInputNames;
        var openIn = _src.OpenInputs;
        var openOut = _src.OpenOutputs;
        var inNames = _src.Ports.Where(p => p.Direction == MidiPortDirection.In).Select(p => p.Name).ToList();
        var outNames = _src.Ports.Where(p => p.Direction == MidiPortDirection.Out).Select(p => p.Name).ToList();
        Sync(Inputs, inNames, selIn, openIn, OnInputToggled);
        Sync(Outputs, outNames, _s.OutputPorts, openOut, OnOutputToggled);
        SyncClockInputs();
    }

    private static void Sync(ObservableCollection<MidiPortItemViewModel> list, List<string> present, IEnumerable<string> selected,
        IReadOnlyList<string> open, Action<MidiPortItemViewModel, bool> toggled)
    {
        var sel = selected.ToHashSet();
        var names = present.Distinct().ToList();
        foreach (var s in sel) if (!names.Contains(s)) names.Add(s);              // selected but unplugged: keep listed
        if (!list.Select(i => i.Name).SequenceEqual(names))
        {
            list.Clear();
            foreach (var n in names) list.Add(new MidiPortItemViewModel(n, toggled));
        }
        foreach (var item in list)
        {
            item.Loading = true;
            try
            {
                item.IsSelected = sel.Contains(item.Name);
                item.IsPresent = present.Contains(item.Name);
                item.IsOpen = open.Contains(item.Name);
            }
            finally { item.Loading = false; }
        }
    }

    private void OnInputToggled(MidiPortItemViewModel item, bool on)
    {
        // the default (null) selection is the Launchkey: the first explicit edit materialises it as a list
        var list = _s.InputPorts ??= _src.SelectedInputNames.ToList();
        if (on) { if (!list.Contains(item.Name)) list.Add(item.Name); }
        else list.Remove(item.Name);
        _save();
        _src.ApplySettings();
    }

    private void OnOutputToggled(MidiPortItemViewModel item, bool on)
    {
        var list = _s.OutputPorts;
        if (on) { if (!list.Contains(item.Name)) list.Add(item.Name); }
        else list.Remove(item.Name);
        _save();
        _src.ApplySettings();
    }

    private void SyncClockInputs()
    {
        var want = new List<ClockPortChoice> { new(null, "AUTO") };
        foreach (var i in Inputs) want.Add(new ClockPortChoice(i.Name, i.Name));
        if (_s.ClockInputPort != null && want.All(w => w.Name != _s.ClockInputPort)) want.Add(new ClockPortChoice(_s.ClockInputPort, _s.ClockInputPort));
        bool same = ClockInputs.Count == want.Count && ClockInputs.Zip(want).All(p => p.First == p.Second);
        _loading = true;
        try
        {
            if (!same)
            {
                ClockInputs.Clear();
                foreach (var w in want) ClockInputs.Add(w);
            }
            SelectedClockInput = ClockInputs.First(c => c.Name == _s.ClockInputPort);
        }
        finally { _loading = false; }
    }

    /// <summary>UI timer step: the external tempo readout.</summary>
    public void Tick()
    {
        ExternalBpmText = !FollowsExternalClock ? ""
            : _src.ExternalBpm is { } b ? "EXT " + b.ToString("0.0", CultureInfo.InvariantCulture) + " BPM"
            : "EXT: waiting for clock…";
    }
}

public partial class MainViewModel
{
    /// <summary>View model of the MIDI drawer tab (<c>Views/MidiPanel</c>).</summary>
    public MidiPanelViewModel MidiUi { get; private set; } = null!;

    /// <summary>Called once from the constructor after the MIDI hub exists.</summary>
    private void InitMidiPanel()
    {
        MidiUi = new MidiPanelViewModel(_settings.EnsureMidi(), new MidiHubPanelSource(_midi!), MarkSettingsDirty);
        _midi!.PortsChanged += () => Dispatcher.UIThread.Post(() => { if (!_disposed) MidiUi.Refresh(); });
    }

    private void TickMidiPanel() => MidiUi.Tick();
}
