using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using Sambient.Dsp.Effects;
using Sambient.Engine;

namespace Sambient.App.ViewModels;

/// <summary>
/// The GRAIN section of the FX row: TYPE (16 patches), the GRAIN A / GRAIN B macro knobs, MIX, the GRAIN -> REVERB amount, FREEZE and the
/// SYNC capture length, plus STORE / FACT (store the current macro position into the patch for this project / back to the factory patch).
/// The 16 patch slots live in a <see cref="GrainPatchBank"/> shared by all engines; the user patches are part of the project file.
/// </summary>
public partial class MainViewModel
{
    private readonly GrainPatchBank _grainBank = new();
    /// <summary>FLUXY sources: the 12 factory sources load on the background builder at startup; shared by every engine instance.</summary>
    private readonly Sambient.Dsp.Flux.FluxBank _fluxBank = CreateFluxBank();
    private static Sambient.Dsp.Flux.FluxBank CreateFluxBank() { var b = new Sambient.Dsp.Flux.FluxBank(); _ = b.LoadFactoryAsync(); return b; }

    public ParamChoiceViewModel GrainTypeChoice { get; private set; } = null!;
    public ParamChoiceViewModel GrainSyncChoice { get; private set; } = null!;
    public ParamKnobViewModel GrainAKnob { get; private set; } = null!;
    public ParamKnobViewModel GrainBKnob { get; private set; } = null!;
    public ParamKnobViewModel GrainMixKnob { get; private set; } = null!;
    public ParamKnobViewModel GrainToReverbKnob { get; private set; } = null!;
    public ICommand GrainStoreCommand { get; private set; } = null!;
    public ICommand GrainFactoryCommand { get; private set; } = null!;

    /// <summary>FREEZE: the capture buffer stops writing.</summary>
    [ObservableProperty] private bool _grainFreeze;
    /// <summary>The selected patch is a user patch (stored over the factory patch in this project).</summary>
    [ObservableProperty] private bool _grainIsUser;

    private void InitGrain()
    {
        GrainTypeChoice = new ParamChoiceViewModel("GRAIN", GrainPatches.Names.Select((n, i) => new ChoiceOption(i, n)),
            v => { Engine.SetGlobal(GlobalParamId.GrainType, v); RefreshGrainUser(); ResetGrainMacros(); }, v => "grain.type." + v);
        TrackTouch(GrainTypeChoice);
        GrainSyncChoice = new ParamChoiceViewModel("SYNC", GrainFx.SyncNames.Select((n, i) => new ChoiceOption(i, n)),
            v => Engine.SetGlobal(GlobalParamId.GrainSync, v), v => "grain.sync");
        TrackTouch(GrainSyncChoice);
        GrainAKnob = AddGlobalKnob("GRAIN A", GlobalParamId.GrainA, v => $"{v:0}");
        GrainBKnob = AddGlobalKnob("GRAIN B", GlobalParamId.GrainB, v => $"{v:0}");
        GrainMixKnob = AddGlobalKnob("MIX", GlobalParamId.GrainMix, v => $"{v:0}");
        GrainToReverbKnob = AddGlobalKnob("→REV", GlobalParamId.GrainToReverb, v => $"{v:0}");
        GrainStoreCommand = new RelayCommand(StoreGrainPatch);
        GrainFactoryCommand = new RelayCommand(RestoreFactoryGrainPatch);
        ApplyGrainPatchesFromProject();
        LoadGrainUi();
    }

    partial void OnGrainFreezeChanged(bool value)
    {
        if (_loading) return;
        Engine.SetGlobal(GlobalParamId.GrainFreeze, value ? 1f : 0f);
        ParamTouched("GRAIN FREEZE", value ? "ON" : "OFF");
    }

    /// <summary>Reads the grain globals back into the controls (palette load, project open).</summary>
    private void LoadGrainUi()
    {
        bool was = _loading;
        _loading = true;
        try
        {
            GrainTypeChoice.Load((int)_params.Get(GlobalParamId.GrainType));
            GrainSyncChoice.Load((int)_params.Get(GlobalParamId.GrainSync));
            GrainAKnob.Load(_params.Get(GlobalParamId.GrainA));
            GrainBKnob.Load(_params.Get(GlobalParamId.GrainB));
            GrainMixKnob.Load(_params.Get(GlobalParamId.GrainMix));
            GrainToReverbKnob.Load(_params.Get(GlobalParamId.GrainToReverb));
            GrainFreeze = _params.Get(GlobalParamId.GrainFreeze) >= 0.5f;
        }
        finally { _loading = was; }
        RefreshGrainUser();
    }

    private int GrainTypeIndex => Math.Clamp((int)_params.Get(GlobalParamId.GrainType), 0, GrainPatches.Count - 1);

    private void RefreshGrainUser() => GrainIsUser = !_grainBank.Get(GrainTypeIndex).IsFactory;

    /// <summary>A new patch starts with both macros in the centre (the patch as stored).</summary>
    private void ResetGrainMacros()
    {
        if (_loading) return;
        GrainAKnob.Value = 63.5; GrainBKnob.Value = 63.5;
    }

    /// <summary>
    /// STORE: bakes the current GRAIN A / B position into the selected patch (its base parameters become the resolved ones, the knobs return to
    /// the centre) and keeps it in the project under the patch name.
    /// </summary>
    private void StoreGrainPatch()
    {
        int idx = GrainTypeIndex;
        var patch = _grainBank.Get(idx);
        var p = patch.Resolve(_params.Get(GlobalParamId.GrainA), _params.Get(GlobalParamId.GrainB));
        if (!_session.Project.SetGrainPatch(patch.Name, p) && patch.Base == p.Clamped()) { ParamTouched("GRAIN", patch.Name + " same"); return; }
        _grainBank.Set(idx, patch.WithBase(p));
        GrainAKnob.Value = 63.5; GrainBKnob.Value = 63.5;
        RefreshGrainUser();
        ParamTouched("GRAIN STORE", patch.Name);
    }

    /// <summary>FACT: removes the user patch of the selected type from the project (the factory patch applies again).</summary>
    private void RestoreFactoryGrainPatch()
    {
        int idx = GrainTypeIndex;
        _session.Project.ClearGrainPatch(GrainPatches.Factory[idx].Name);
        _grainBank.Set(idx, GrainPatches.Factory[idx]);
        GrainAKnob.Value = 63.5; GrainBKnob.Value = 63.5;
        RefreshGrainUser();
        ParamTouched("GRAIN FACT", GrainPatches.Factory[idx].Name);
    }

    /// <summary>Loads the project's user patches into the shared bank (project open / new / revert).</summary>
    private void ApplyGrainPatchesFromProject()
    {
        _grainBank.ResetToFactory();
        foreach (var kv in _session.Project.GetGrainPatches())
        {
            int idx = GrainPatches.IndexOf(kv.Key);
            if (idx >= 0) _grainBank.Set(idx, GrainPatches.Factory[idx].WithBase(kv.Value));
        }
        if (GrainTypeChoice != null) RefreshGrainUser();
    }

    /// <summary>The text of the GRAIN block of the chain strip.</summary>
    private string GrainChainText()
    {
        var patch = _grainBank.Get(GrainTypeIndex);
        return (patch.IsFactory ? "" : "*") + patch.Name + (_params.Get(GlobalParamId.GrainFreeze) >= 0.5f || patch.Base.Freeze ? " FRZ" : "");
    }
}
