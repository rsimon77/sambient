using System.Globalization;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Sambient.Dsp.Flux;
using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.App.ViewModels;

/// <summary>
/// FLUXY (the sliced-sample structure) in the layer panel: the SRC selector (12 factory sources, then the user slots U1..U8 with the
/// file name or a dash), LOOP and SUB OCT, the ROOT note of a user source and the WAV import. The audio work lives in
/// <see cref="FluxUserLibrary"/> (background thread); this part only maps it to controls and texts (design: docs/flux-layer-design.md).
/// </summary>
public sealed partial class MainViewModel
{
    private FluxUserLibrary _fluxLib = null!;

    /// <summary>SRC: slot 1..20 (1..12 factory, 13..20 = U1..U8). Values are the engine values (1-based).</summary>
    public ParamChoiceViewModel FluxSourceChoice { get; private set; } = null!;
    /// <summary>LOOP: crossfade length SHORT / MED / LONG.</summary>
    public ParamChoiceViewModel FluxLoopChoice { get; private set; } = null!;
    /// <summary>SUB OCT: -2..+2 octaves (stored as -2..+2).</summary>
    public ParamChoiceViewModel FluxSubOctChoice { get; private set; } = null!;
    public ParamChoiceViewModel FluxOnsetChoice { get; private set; } = null!;
    /// <summary>ROOT: the note at which the selected user source plays unchanged (MIDI 0..127).</summary>
    public ParamChoiceViewModel FluxRootChoice { get; private set; } = null!;

    /// <summary>True while the selected layer is a synth layer with the FLUXY structure (shows the FLUXY controls).</summary>
    public bool IsFluxLayer => IsSynthLayer && _structure == (int)Structure.Flux;
    /// <summary>Caption of the WAVE stepper: with FLUXY the wavetable is the sub oscillator.</summary>
    public string WaveCaption => IsFluxLayer ? "SUB WAVE" : "WAVE";
    /// <summary>A user slot (U1..U8) is the selected source: LOAD targets it and CLEAR / ROOT apply.</summary>
    public bool FluxUserSelected => FluxSelectedUserSlot > 0;
    /// <summary>The selected user slot holds a source (ROOT and CLEAR are usable).</summary>
    public bool FluxUserFilled => FluxSelectedUserSlot > 0 && _fluxBank.IsReady(FluxBank.FactoryCount + FluxSelectedUserSlot);
    [ObservableProperty] private string _fluxInfo = "";

    private int FluxSelectedSlot => (int)_params.GetBase(SelIdx, ParamId.FluxSource);
    /// <summary>1..8 when a user slot is the selected source, else 0.</summary>
    private int FluxSelectedUserSlot => FluxSelectedSlot > FluxBank.FactoryCount ? FluxSelectedSlot - FluxBank.FactoryCount : 0;

    private void InitFluxy()
    {
        FluxSourceChoice = new ParamChoiceViewModel("SRC", FluxSourceOptions(), v => ApplyLayerParam(SelIdx, ParamId.FluxSource, v),
            v => v <= FluxBank.FactoryCount ? "flux.src." + v.ToString(CultureInfo.InvariantCulture) : "flux.src.user");
        FluxSourceChoice.UserChanged += _ => RefreshFluxUi();
        TrackTouch(FluxSourceChoice, "FLUXY SRC");
        FluxLoopChoice = new ParamChoiceViewModel("LOOP",
            new[] { "SHORT", "MED", "LONG" }.Select((n, i) => new ChoiceOption(i, n)), v => ApplyLayerParam(SelIdx, ParamId.FluxLoop, v), v => "flux.loop." + v);
        TrackTouch(FluxLoopChoice);
        FluxSubOctChoice = new ParamChoiceViewModel("SUB OCT",
            Enumerable.Range(-2, 5).Select(o => new ChoiceOption(o, o == 0 ? "0" : o.ToString("+0;-0", CultureInfo.InvariantCulture))),
            v => ApplyLayerParam(SelIdx, ParamId.FluxSubOct, v), _ => "flux.subocct");
        TrackTouch(FluxSubOctChoice);
        FluxOnsetChoice = new ParamChoiceViewModel("ONSET",
            new[] { "OFF", "ON" }.Select((n, i) => new ChoiceOption(i, n)), v => ApplyLayerParam(SelIdx, ParamId.FluxOnset, v), v => "flux.onset." + v);
        TrackTouch(FluxOnsetChoice);
        FluxRootChoice = new ParamChoiceViewModel("ROOT", Enumerable.Range(0, 128).Select(n => new ChoiceOption(n, NoteName(n))), OnFluxRootPicked, _ => "flux.root");

        _fluxLib = new FluxUserLibrary(_fluxBank);
        _ = _fluxLib.Bind(_session.Project);
        _patternBank.ProjectReplaced += () => _ = _fluxLib.Bind(_session.Project);
        _fluxBank.SlotChanged += _ => Dispatcher.UIThread.Post(RefreshFluxUi);   // published on the builder thread
    }

    private IEnumerable<ChoiceOption> FluxSourceOptions()
    {
        for (int i = 1; i <= FluxBank.SlotCount; i++)
            yield return new ChoiceOption(i, FluxSourceText(i));
    }

    /// <summary>Entry text: the factory name (BOW1 ...) or "U1 NAME" / "U1 —" for the user slots.</summary>
    private string FluxSourceText(int slot)
    {
        if (slot <= FluxBank.FactoryCount) return FluxBank.FactoryIds[slot - 1][2..];
        int u = slot - FluxBank.FactoryCount;
        string? name = _session.Project.GetUserFlux(u)?.Name ?? _fluxBank.Get(slot)?.Name;
        return $"U{u} {name ?? "—"}";
    }

    internal static string NoteName(int midi)
    {
        string[] n = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];
        return n[midi % 12] + (midi / 12 - 1).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Rebuilds the SRC entries (user names), the ROOT selection and the info line after a slot, layer or project change.</summary>
    private void RefreshFluxUi()
    {
        if (_disposed) return;
        bool wasLoading = _loading;
        _loading = true;
        try
        {
            FluxSourceChoice.SetOptions(FluxSourceOptions());
            FluxSourceChoice.Load(FluxSelectedSlot);
            FluxLoopChoice.Load((int)_params.GetBase(SelIdx, ParamId.FluxLoop));
            FluxSubOctChoice.Load((int)_params.GetBase(SelIdx, ParamId.FluxSubOct));
            FluxOnsetChoice.Load((int)_params.GetBase(SelIdx, ParamId.FluxOnset));
            int u = FluxSelectedUserSlot;
            var stored = u > 0 ? _session.Project.GetUserFlux(u) : null;
            if (stored != null) FluxRootChoice.Load((int)Math.Round(stored.RootMidi));
        }
        finally { _loading = wasLoading; }
        OnPropertyChanged(nameof(FluxUserSelected));
        OnPropertyChanged(nameof(FluxUserFilled));
        FluxInfo = FluxInfoText();
    }

    private string FluxInfoText()
    {
        int slot = FluxSelectedSlot;
        var s = _fluxBank.Get(slot);
        if (s == null) return slot > FluxBank.FactoryCount ? "empty: LOAD a WAV" : "loading…";
        string root = NoteName((int)Math.Round(s.RootMidi));
        return $"{s.Seconds:0.0} s · root {root}" + (s.Pitched ? "" : " · unpitched");
    }

    private void OnFluxRootPicked(int midi)
    {
        if (_loading) return;
        int u = FluxSelectedUserSlot;
        if (u == 0) return;
        _ = ApplyFluxRootAsync(u, midi);
    }

    private async Task ApplyFluxRootAsync(int slot, int midi)
    {
        string? err = await _fluxLib.SetRootAsync(slot, midi);
        Status = err == null ? $"FLUXY U{slot}: root {NoteName(midi)}" : "FLUXY: " + err;
    }

    /// <summary>
    /// Imports a WAV file into the selected user slot (an empty one when a factory source is selected; the source selection follows).
    /// The decoding and analysis run on the background builder; the result (or a Hungarian error) goes to the status line.
    /// </summary>
    public async Task<bool> ImportFluxWavAsync(string path)
    {
        int u = FluxSelectedUserSlot;
        if (u == 0)
        {
            u = Enumerable.Range(1, FluxBank.UserSlots).FirstOrDefault(i => _session.Project.GetUserFlux(i) == null);
            if (u == 0) u = 1;                                   // all taken: replace U1
        }
        Status = $"FLUXY U{u}: elemzés…";
        var r = await _fluxLib.ImportWavAsync(u, path);
        if (!r.Ok) { Status = "FLUXY: " + r.Error; return false; }
        int slot = FluxBank.FactoryCount + u;
        if (FluxSelectedSlot != slot) { ApplyLayerParam(SelIdx, ParamId.FluxSource, slot); }
        RefreshFluxUi();
        Status = $"FLUXY U{u}: {r.Stored!.Name} betöltve (root {NoteName((int)Math.Round(r.Stored.RootMidi))}).";
        return true;
    }

    /// <summary>Empties the selected user slot.</summary>
    [CommunityToolkit.Mvvm.Input.RelayCommand]
    public void ClearFluxSource()
    {
        int u = FluxSelectedUserSlot;
        if (u == 0) return;
        _fluxLib.Clear(u);
        RefreshFluxUi();
        Status = $"FLUXY U{u}: törölve.";
    }
}
