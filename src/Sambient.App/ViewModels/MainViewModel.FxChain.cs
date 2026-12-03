using CommunityToolkit.Mvvm.ComponentModel;
using Sambient.App.FxChain;
using Sambient.Dsp.Params;
using Sambient.Engine;

namespace Sambient.App.ViewModels;

/// <summary>
/// The visual FX chain strip above the FX row: a 30 Hz snapshot (<see cref="FxChain"/>) of the engine's lock-free meters
/// (<see cref="AudioEngine.Meters"/>) and the settings shown in the blocks, plus what a click on a block does.
/// </summary>
public partial class MainViewModel
{
    [ObservableProperty] private FxChainState _fxChain = FxChainState.Empty;

    /// <summary>Called from the 30 Hz tick.</summary>
    private void TickFxChain()
    {
        var e = Engine;
        var m = e.Meters;
        var layers = new float[4];
        var muted = new bool[4];
        for (int i = 0; i < 4; i++)
        {
            layers[i] = m.Peak(MeterId.Layer1 + i);
            muted[i] = _params.Get(i, ParamId.Mute) >= 0.5f;
        }
        int rt = (int)_params.Get(GlobalParamId.ReverbType), ft = (int)_params.Get(GlobalParamId.FxType);
        bool lineOn = e.Line.IsAttached;
        FxChain = new FxChainState
        {
            LayerLevels = layers,
            LayerMuted = muted,
            SelectedLayer = SelIdx,
            SendReverb = m.Peak(MeterId.SendReverb),
            SendShimmer = m.Peak(MeterId.SendShimmer),
            SendGrain = m.Peak(MeterId.SendGrain),
            GrainText = GrainChainText(),
            GrainOff = !GrainSendActive(),
            GrainLevel = m.Peak(MeterId.GrainOut),
            ReverbText = rt == 0 ? "OFF" : $"{SelectedReverb.Text} · {(int)_params.Get(GlobalParamId.ReverbMix)}",
            ReverbOff = rt == 0,
            ReverbLevel = m.Peak(MeterId.ReverbWet),
            FxText = ft == 0 ? "OFF" : $"{SelectedFx.Text} {(int)_params.Get(GlobalParamId.FxSpeed)}/{(int)_params.Get(GlobalParamId.FxAmount)}",
            FxOff = ft == 0,
            FxLevel = m.Peak(MeterId.FxOut),
            PatternText = FormatDb(ParamCurves.LevelGain(_params.Get(GlobalParamId.PatternLevel))),
            PatternLevel = m.Peak(MeterId.PatternOut),
            VolumeText = FormatDb(ParamCurves.LevelGain(_params.Get(GlobalParamId.MasterVolume))),
            VolumeLevel = m.Peak(MeterId.VolumeOut),
            OutLeft = e.PeakLeft,
            OutRight = e.PeakRight,
            Pre = _params.Get(GlobalParamId.FxRouting) >= 0.5f,
            LineActive = lineOn,
            LineFx = _params.Get(GlobalParamId.LineInFx) >= 0.5f,
            LineLevel = lineOn ? Math.Max(e.Line.PeakLeft, e.Line.PeakRight) : 0f,
        };
    }

    /// <summary>True while a layer or the line input sends anything to the grain effect (or the grain tail is still sounding).</summary>
    private bool GrainSendActive()
    {
        for (int i = 0; i < ParameterStore.MaxLayers; i++) if (_params.Get(i, ParamId.GrainSend) > 0.5f) return true;
        return _params.Get(GlobalParamId.LineInGrainSend) > 0.5f || Engine.Meters.Peak(MeterId.GrainOut) > 0.001f;
    }

    /// <summary>
    /// A click on a block of the chain strip. LAYERS selects the loudest layer's strip, LINE IN opens the SAMPLING drawer (line input
    /// settings); the other blocks are answered by the window, which flashes the matching controls (<see cref="FxChainFocus"/>).
    /// </summary>
    public FxChainFocus ClickFxBlock(FxBlock block)
    {
        switch (block)
        {
            case FxBlock.Layers: SelectLayer(FxChainLayout.LoudestLayer(FxChain)); return FxChainFocus.None;
            case FxBlock.Line: SelectDrawer(Array.IndexOf(DrawerKeys, "sampling")); return FxChainFocus.None;
            case FxBlock.Sends: case FxBlock.Reverb: return FxChainFocus.Reverb;
            case FxBlock.Grain: return FxChainFocus.Grain;
            case FxBlock.MasterFx: return FxChainFocus.MasterFx;
            case FxBlock.PatternLevel: return FxChainFocus.Pattern;
            default: return FxChainFocus.None;
        }
    }
}

/// <summary>Which section of the FX row a click on the chain strip should draw attention to.</summary>
public enum FxChainFocus { None, Reverb, Grain, MasterFx, Pattern }
