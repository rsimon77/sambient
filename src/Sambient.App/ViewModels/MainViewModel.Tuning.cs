using CommunityToolkit.Mvvm.ComponentModel;
using Sambient.Engine;

namespace Sambient.App.ViewModels;

/// <summary>Tuning panel (temperament, layer key, master tune, tune all) and the FX routing toggle.</summary>
public partial class MainViewModel
{
    [ObservableProperty] private bool _showMasterHz;
    [ObservableProperty] private bool _tuningSpecial;
    [ObservableProperty] private bool _keyEnabled;
    [ObservableProperty] private bool _octaveEnabled = true;
    [ObservableProperty] private bool _fxPre;
    /// <summary>True while the SCALE choices matter: a pure major / minor temperament supplies the chord-mode scale itself (the temperament key).</summary>
    [ObservableProperty] private bool _scaleEditable = true;

    public string FxRoutingText => FxPre ? "PRE" : "POST";
    /// <summary>Tooltip topics that follow the tuning state.</summary>
    public string OctaveHelpId => TuningSpecial ? "octave.special" : "octave.normal";
    public string OctaveDownHelpId => TuningSpecial ? "octave.special" : "octave.down";
    public string OctaveUpHelpId => TuningSpecial ? "octave.special" : "octave.up";
    /// <summary>The WAVE preview shows a wavetable on synth layers and the sample on the NOISE layer.</summary>
    public string WavePreviewHelpId => IsNoiseLayer ? "wave.preview.noise" : "wave.preview.synth";
    public string FxRoutingHelpId => FxPre ? "fx.routing.pre" : "fx.routing.post";
    /// <summary>KEY tooltip: depends on the temperament (tonic C..B / Solfeggio Hz / chakra / planetary / none).</summary>
    [ObservableProperty] private string _tuningKeyHelpId = "key.equa";

    private static string KeyHelpFor(Temperament t) => t switch
    {
        Temperament.Equal => "key.equa",
        Temperament.Solfeggio => "key.solfeggio",
        Temperament.Chakra => "key.chakra",
        Temperament.Planetary => "key.planetary",
        _ => "key.tonic",
    };

    partial void OnShowMasterHzChanged(bool value)
    {
        _settings.ShowMasterTuneHz = value; MarkSettingsDirty();
        MasterTuneKnob.RefreshDisplay();
    }

    partial void OnFxPreChanged(bool value)
    {
        OnPropertyChanged(nameof(FxRoutingText));
        OnPropertyChanged(nameof(FxRoutingHelpId));
        if (!_loading) Engine.SetGlobal(GlobalParamId.FxRouting, value ? 1f : 0f);
    }

    /// <summary>Key labels / enabled states for the current temperament and the selected layer's key (reads the store, writes nothing).</summary>
    private void RefreshTuningUi()
    {
        var t = (Temperament)Math.Clamp((int)_params.Get(GlobalParamId.Temperament), 0, TuningLabels.TemperamentNames.Length - 1);
        TuningSpecial = Tuning.IsSpecialTemperament(t);
        var labels = TuningLabels.KeyLabels(t);
        string keyHelp = KeyHelpFor(t);
        TuningKeyHelpId = keyHelp;
        TuningKeyChoice.SetHelpIds(_ => keyHelp);
        TuningKeyChoice.SetOptions(labels.Select((l, i) => new ChoiceOption(i, l, keyHelp)));
        TuningKeyChoice.Load(Math.Clamp((int)_params.GetBase(SelIdx, ParamId.TuningKey), 0, labels.Count - 1));
        KeyEnabled = TuningLabels.KeyEnabled(t);
        ScaleEditable = t is not (Temperament.PureMajor or Temperament.PureMinor);
        OctaveEnabled = !TuningSpecial;
        MasterTuneKnob.IsEnabled = !TuningSpecial;
        MasterTuneKnob.RefreshDisplay();
        MasterTuneKnob.HelpId = TuningSpecial ? "knob.mastertune.special" : "knob.mastertune";
        OnPropertyChanged(nameof(OctaveHelpId));
        OnPropertyChanged(nameof(OctaveDownHelpId));
        OnPropertyChanged(nameof(OctaveUpHelpId));
    }
}
