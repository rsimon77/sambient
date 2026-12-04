using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sambient.App.Controls;
using Sambient.Control;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.App.ViewModels;

/// <summary>One row of the preset list: a group header ("FACTORY" / "USER") or a preset.</summary>
public sealed class PresetRow
{
    public string Text { get; }
    public LayerPreset? Preset { get; }
    public bool IsHeader => Preset == null;
    public bool IsPreset => Preset != null;
    public bool IsCurrent { get; init; }
    public PresetRow(string text, LayerPreset? preset) { Text = text; Preset = preset; }
}

/// <summary>
/// Layer presets of the selected layer (a Sambient extra, see <see cref="LayerPreset"/>) and the spectrum analyzer.
/// A preset is applied through the engine's normal parameter path (the layers smooth the values, WAVE builds are requested, the project
/// becomes dirty); the sequence is untouched. The preset a layer was loaded from is remembered until another palette is loaded; any later
/// edit of the layer shows it as modified.
/// </summary>
public partial class MainViewModel
{
    private LayerPresetLibrary _presetLib = LayerPresetLibrary.Load(AppDataPaths.File("layer-presets.json"));
    private readonly LayerPreset?[] _layerPreset = new LayerPreset?[ParameterStore.MaxLayers];

    /// <summary>The preset library (factory + user presets; tests point it at a temp file with <see cref="UseLayerPresetLibrary"/>).</summary>
    public LayerPresetLibrary PresetLibrary => _presetLib;

    public ObservableCollection<PresetRow> PresetRows { get; } = new();
    [ObservableProperty] private string _presetFilter = "";
    /// <summary>"NAME", "NAME •" (edited since) or "—" (none) for the selected layer.</summary>
    [ObservableProperty] private string _presetDisplayText = "—";
    [ObservableProperty] private bool _canRenamePreset;

    /// <summary>The preset the selected layer was loaded from (null: none).</summary>
    public LayerPreset? CurrentPreset => _layerPreset[SelIdx];
    public bool IsPresetModified => CurrentPreset is { } p && !p.Matches(_params, SelIdx);

    public void UseLayerPresetLibrary(LayerPresetLibrary lib)
    {
        _presetLib = lib;
        RebuildPresetRows();
        RefreshPresetTexts();
    }

    partial void OnPresetFilterChanged(string value) => RebuildPresetRows();

    private void InitPresets()
    {
        RebuildPresetRows();
        RefreshPresetTexts();
    }

    /// <summary>Re-reads the list of the selected layer (filtered by <see cref="PresetFilter"/>): "FACTORY" group, then "USER".</summary>
    public void RebuildPresetRows()
    {
        PresetRows.Clear();
        int layer = SelIdx;
        string f = PresetFilter.Trim();
        bool Hit(LayerPreset p) => f.Length == 0 || p.Name.Contains(f, StringComparison.OrdinalIgnoreCase);
        var cur = CurrentPreset;
        var user = _presetLib.User.Where(p => p.IsCompatible(layer) && Hit(p)).ToList();
        var fac = LayerPresetLibrary.Factory.Where(p => p.IsCompatible(layer) && Hit(p)).ToList();
        if (user.Count > 0)
        {
            PresetRows.Add(new PresetRow("USER", null));
            foreach (var p in user) PresetRows.Add(new PresetRow(p.Name, p) { IsCurrent = p == cur });
        }
        if (fac.Count > 0)
        {
            PresetRows.Add(new PresetRow("FACTORY", null));
            foreach (var p in fac) PresetRows.Add(new PresetRow(p.Name, p) { IsCurrent = p == cur });
        }
        var flux = LayerPresetLibrary.FactoryFluxy.Where(p => p.IsCompatible(layer) && Hit(p)).ToList();
        if (flux.Count > 0)
        {
            PresetRows.Add(new PresetRow("FLUXY", null));
            foreach (var p in flux) PresetRows.Add(new PresetRow(p.Name, p) { IsCurrent = p == cur });
        }
    }

    private void RefreshPresetTexts()
    {
        foreach (var st in Strips)
        {
            var p = _layerPreset[st.Index];
            st.PresetText = p == null ? "—" : p.Matches(_params, st.Index) ? p.Name : p.Name + " •";
        }
        PresetDisplayText = Strips[SelIdx].PresetText;
        CanRenamePreset = CurrentPreset is { IsFactory: false } cp && _presetLib.User.Contains(cp);
    }

    private int _presetTick;
    private void TickPresets()
    {
        if (++_presetTick % 5 == 0) RefreshPresetTexts();
    }

    /// <summary>The palette (or project) changed: the remembered presets no longer describe the layers.</summary>
    private void ForgetLayerPresets()
    {
        Array.Clear(_layerPreset);
        RebuildPresetRows();
        RefreshPresetTexts();
    }

    /// <summary>Applies a preset to the SELECTED layer (false for an incompatible one): sound parameters only, never the sequence.</summary>
    public bool ApplyPreset(LayerPreset preset)
    {
        int layer = SelIdx;
        if (!preset.IsCompatible(layer)) return false;
        preset.ApplyTo(layer, (l, id, v) => Engine.SetParam(l, id, v));
        _layerPreset[layer] = preset;
        SelectLayer(layer);                                  // the editor shows the new values (no write-back)
        _session.Project.MarkDirty();
        ParamTouched("PRESET", preset.Name);
        RebuildPresetRows();
        RefreshPresetTexts();
        return true;
    }

    private List<LayerPreset> PresetsForSelected() => _presetLib.ForLayer(SelIdx).ToList();

    /// <summary>Steps to the previous (-1) / next (+1) compatible preset; with none loaded, +1 picks the first and -1 the last.</summary>
    public void StepPreset(int dir)
    {
        var list = PresetsForSelected();
        if (list.Count == 0) return;
        int i = CurrentPreset == null ? -1 : list.IndexOf(CurrentPreset);
        int n = i < 0 ? (dir > 0 ? 0 : list.Count - 1) : Math.Clamp(i + dir, 0, list.Count - 1);
        ApplyPreset(list[n]);
    }

    [RelayCommand] private void PresetPrev() => StepPreset(-1);
    [RelayCommand] private void PresetNext() => StepPreset(1);

    /// <summary>Saves the sound of the selected layer as a USER preset (same-named user presets of the same kind are replaced) and makes it current.</summary>
    public LayerPreset? SaveLayerAsPreset(string name)
    {
        name = LayerPresetLibrary.NormalizeName(name);
        if (name.Length == 0) return null;
        var p = _presetLib.AddUser(name, _params, SelIdx);
        _layerPreset[SelIdx] = p;
        ParamTouched("PRESET", "saved " + p.Name);
        RebuildPresetRows();
        RefreshPresetTexts();
        return p;
    }

    /// <summary>Renames the current USER preset (factory presets cannot be renamed).</summary>
    public bool RenameCurrentPreset(string newName)
    {
        if (CurrentPreset is not { IsFactory: false } p) return false;
        var np = _presetLib.Rename(p, newName);
        if (np == null) return false;
        for (int l = 0; l < _layerPreset.Length; l++) if (_layerPreset[l] == p) _layerPreset[l] = np;
        RebuildPresetRows();
        RefreshPresetTexts();
        return true;
    }

    /// <summary>Deletes the current USER preset from the library (the layer keeps its sound).</summary>
    public bool DeleteCurrentPreset()
    {
        if (CurrentPreset is not { IsFactory: false } p || !_presetLib.Delete(p)) return false;
        for (int l = 0; l < _layerPreset.Length; l++) if (_layerPreset[l] == p) _layerPreset[l] = null;
        RebuildPresetRows();
        RefreshPresetTexts();
        return true;
    }

    /// <summary>Default name proposed by the "Save as preset…" dialog.</summary>
    public string SuggestedPresetName => CurrentPreset is { IsFactory: false } p ? p.Name : $"MY L{SelIdx + 1}";

    // ------------------------------------------------------------ spectrum analyzer

    /// <summary>The numbers drawn by the spectrum analyzer control.</summary>
    public SpectrumModel Spectrum { get; } = new();
    /// <summary>Incremented after every model update: the control repaints when it changes.</summary>
    [ObservableProperty] private int _spectrumFrame;
    /// <summary>false = the selected layer's output, true = the master output.</summary>
    [ObservableProperty] private bool _spectrumMaster;
    public string SpectrumSourceText => SpectrumMaster ? "MASTER" : "LAYER";
    public string SpectrumSourceHelpId => SpectrumMaster ? "spectrum.source.master" : "spectrum.source.layer";
    /// <summary>The analyzer is only computed while it is on screen (not while the drawer is maximized over the voice section).</summary>
    public bool SpectrumActive => !DrawerMaximized;

    partial void OnSpectrumMasterChanged(bool value)
    {
        _settings.SpectrumMaster = value;
        MarkSettingsDirty();
        Spectrum.Reset();
        OnPropertyChanged(nameof(SpectrumSourceText));
        OnPropertyChanged(nameof(SpectrumSourceHelpId));
    }

    partial void OnSelectedLayerIndexChanged(int value)
    {
        Spectrum.Reset();
        if (Strips.Count > 0) { RebuildPresetRows(); RefreshPresetTexts(); }
    }

    private void TickSpectrum()
    {
        var e = Engine;
        e.SpectrumLayer = SpectrumMaster ? -1 : SelIdx;
        if (!SpectrumActive) return;
        Spectrum.Update(SpectrumMaster ? e.MasterTap : e.LayerTap, e.SampleRate);
        SpectrumFrame++;
    }
}
