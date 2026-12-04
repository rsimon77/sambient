using Avalonia;

namespace Sambient.App.FxChain;

/// <summary>The blocks of the signal-flow strip, in no particular order (see <see cref="FxChainLayout.Order"/> for the flow order).</summary>
public enum FxBlock { Line, Layers, Sends, Grain, Reverb, MasterFx, PatternLevel, Volume, Out }

/// <summary>
/// One snapshot of everything the FX chain strip shows (levels are linear peaks, 0..~1; texts are ready to draw). Built by the
/// view model at 30 Hz from the engine's lock-free meters and the parameter store; immutable so the control can keep it.
/// </summary>
public sealed class FxChainState
{
    public float[] LayerLevels { get; init; } = new float[4];
    public bool[] LayerMuted { get; init; } = new bool[4];
    public int SelectedLayer { get; init; }
    public float SendReverb { get; init; }
    public float SendShimmer { get; init; }
    public float SendGrain { get; init; }
    public string GrainText { get; init; } = "";
    /// <summary>No layer / line-in send feeds the grain effect: its block is dimmed.</summary>
    public bool GrainOff { get; init; }
    public float GrainLevel { get; init; }
    public string ReverbText { get; init; } = "";
    public bool ReverbOff { get; init; }
    public float ReverbLevel { get; init; }
    public string FxText { get; init; } = "";
    public bool FxOff { get; init; }
    public float FxLevel { get; init; }
    public string PatternText { get; init; } = "";
    public float PatternLevel { get; init; }
    public string VolumeText { get; init; } = "";
    public float VolumeLevel { get; init; }
    public float OutLeft { get; init; }
    public float OutRight { get; init; }
    /// <summary>FX ROUTING = PRE: master FX before the pattern level (POST: after it, so FX tails survive PTN LVL 0).</summary>
    public bool Pre { get; init; }
    /// <summary>The line input stream is running.</summary>
    public bool LineActive { get; init; }
    /// <summary>LINE IN -> FX: the direct line mix goes through the master FX (off: it bypasses FX and pattern level).</summary>
    public bool LineFx { get; init; }
    public float LineLevel { get; init; }

    public static FxChainState Empty { get; } = new();
}

/// <summary>Where the blocks of the strip are and what is under a point. Pure geometry (no drawing), so it is unit-testable.</summary>
public static class FxChainLayout
{
    /// <summary>Space above the blocks for the arc of the LINE IN route.</summary>
    public const double TopLane = 9;
    public const double Gap = 16, MinBlockW = 52;

    /// <summary>
    /// The blocks left to right in the order the signal passes them: [LINE IN] LAYERS SENDS GRAIN REVERB (the grain return also feeds the reverb), then MASTER FX and PTN LVL in
    /// the engine's order (POST: pattern level first, then the FX; PRE: FX first), then VOL and OUT.
    /// </summary>
    public static IReadOnlyList<FxBlock> Order(bool pre, bool lineActive)
    {
        var l = new List<FxBlock>(9);
        if (lineActive) l.Add(FxBlock.Line);
        l.Add(FxBlock.Layers); l.Add(FxBlock.Sends); l.Add(FxBlock.Grain); l.Add(FxBlock.Reverb);
        if (pre) { l.Add(FxBlock.MasterFx); l.Add(FxBlock.PatternLevel); }
        else { l.Add(FxBlock.PatternLevel); l.Add(FxBlock.MasterFx); }
        l.Add(FxBlock.Volume); l.Add(FxBlock.Out);
        return l;
    }

    private static double Weight(FxBlock b) => b switch
    {
        FxBlock.Layers => 1.3, FxBlock.Sends => 1.0, FxBlock.Grain => 1.2, FxBlock.Reverb => 1.3, FxBlock.MasterFx => 1.3,
        FxBlock.PatternLevel => 0.9, FxBlock.Volume => 0.9, FxBlock.Out => 1.0, _ => 0.9,
    };

    /// <summary>The block rectangles for a strip of the given size (blocks use the height below <see cref="TopLane"/>); the arrows between them follow from the order.</summary>
    public static IReadOnlyList<(FxBlock Block, Rect Rect)> Compute(double width, double height, bool pre, bool lineActive)
    {
        var order = Order(pre, lineActive);
        double avail = Math.Max(order.Count * MinBlockW, width - (order.Count - 1) * Gap);
        double wsum = 0;
        foreach (var b in order) wsum += Weight(b);
        var res = new List<(FxBlock, Rect)>(order.Count);
        double x = 0, y = TopLane, h = Math.Max(10, height - TopLane - 1);
        foreach (var b in order)
        {
            double w = Math.Max(MinBlockW, avail * Weight(b) / wsum);
            res.Add((b, new Rect(Math.Round(x), y, Math.Round(w), h)));
            x += w + Gap;
        }
        return res;
    }

    public static FxBlock? HitTest(IReadOnlyList<(FxBlock Block, Rect Rect)> blocks, Point p)
    {
        foreach (var (b, r) in blocks) if (r.Contains(p)) return b;
        return null;
    }

    /// <summary>The loudest layer (lowest index on ties), or the selected one when everything is silent.</summary>
    public static int LoudestLayer(FxChainState s)
    {
        int best = -1; float bv = 0.0005f;
        for (int i = 0; i < s.LayerLevels.Length; i++) if (s.LayerLevels[i] > bv) { bv = s.LayerLevels[i]; best = i; }
        return best < 0 ? s.SelectedLayer : best;
    }

    /// <summary>Linear peak -> bar fraction: -60 dBFS..0 dBFS maps to 0..1.</summary>
    public static double BarFraction(float peak)
        => peak <= 0.001f ? 0 : Math.Clamp((20.0 * Math.Log10(peak) + 60.0) / 60.0, 0, 1);
}
