using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Sambient.App.ViewModels;

/// <summary>One entry of a list parameter (combo box / segmented button). <see cref="Value"/> is the engine value.</summary>
public sealed partial class ChoiceOption : ObservableObject
{
    public int Value { get; }
    public string Text { get; }
    /// <summary>False greys the entry out and makes it unselectable (e.g. UNI on the NOISE layer).</summary>
    [ObservableProperty] private bool _isEnabled = true;

    /// <summary>Tooltip topic id of this entry (also the combo box's own tooltip while it is selected).</summary>
    public string? HelpId { get; set; }

    public ChoiceOption(int value, string text, string? helpId = null) { Value = value; Text = text; HelpId = helpId; }
    public override string ToString() => Text;
}

/// <summary>
/// A list parameter of the selected layer (STRUCTURE, LFO SHAPE, VOICE MODE ...). User selections are written through the
/// supplied callback; <see cref="Load"/> shows an engine value without writing it back (layer switch).
/// </summary>
public sealed partial class ParamChoiceViewModel : ObservableObject
{
    private readonly Action<int> _apply;
    private Func<int, string?>? _helpId;
    private bool _loading;

    public ObservableCollection<ChoiceOption> Options { get; } = new();
    [ObservableProperty] private ChoiceOption? _selected;
    [ObservableProperty] private string _label;

    /// <summary>Raised after a USER selection has been written (not for <see cref="Load"/>).</summary>
    public event Action<ChoiceOption>? UserChanged;

    public ParamChoiceViewModel(string label, IEnumerable<ChoiceOption> options, Action<int> apply, Func<int, string?>? helpId = null)
    {
        _label = label; _apply = apply; _helpId = helpId;
        foreach (var o in options) Options.Add(WithHelp(o));
        _selected = Options.FirstOrDefault();
    }

    /// <summary>Fills the tooltip topic of an entry from the id function (entries that already carry one keep it).</summary>
    private ChoiceOption WithHelp(ChoiceOption o)
    {
        o.HelpId ??= _helpId?.Invoke(o.Value);
        return o;
    }

    /// <summary>Replaces the tooltip id function (entries added from now on use it).</summary>
    public void SetHelpIds(Func<int, string?> helpId) => _helpId = helpId;

    partial void OnSelectedChanged(ChoiceOption? value)
    {
        if (_loading || value == null) return;
        _apply(value.Value);
        UserChanged?.Invoke(value);
    }

    /// <summary>Replaces the option list (selection is restored by the following <see cref="Load"/>).</summary>
    public void SetOptions(IEnumerable<ChoiceOption> options)
    {
        _loading = true;
        try
        {
            Options.Clear();
            foreach (var o in options) Options.Add(WithHelp(o));
        }
        finally { _loading = false; }
    }

    /// <summary>Selects the option with the engine value; falls back to the first enabled option. Returns the selected value.</summary>
    public int Load(int value)
    {
        _loading = true;
        try
        {
            Selected = Options.FirstOrDefault(o => o.Value == value) ?? Options.FirstOrDefault();
            return Selected?.Value ?? value;
        }
        finally { _loading = false; }
    }

    public ChoiceOption? Find(int value) => Options.FirstOrDefault(o => o.Value == value);
}

/// <summary>One LFO panel (LFO1 or LFO2): SHAPE / ASSIGN / TRIG lists plus the RATE and DEPTH knobs.</summary>
public sealed class LfoPanelViewModel
{
    public string Title { get; }
    public ParamChoiceViewModel Shape { get; }
    public ParamChoiceViewModel Assign { get; }
    public ParamChoiceViewModel Trig { get; }
    public ParamKnobViewModel RateKnob { get; }
    public ParamKnobViewModel DepthKnob { get; }

    public LfoPanelViewModel(string title, ParamChoiceViewModel shape, ParamChoiceViewModel assign, ParamChoiceViewModel trig,
        ParamKnobViewModel rate, ParamKnobViewModel depth)
    {
        Title = title; Shape = shape; Assign = assign; Trig = trig; RateKnob = rate; DepthKnob = depth;
    }
}
