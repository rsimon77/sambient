namespace Sambient.Engine;

/// <summary>
/// The optional "classic" polyphony budget of the original: 34 oscillators shared by all four layers. A sounding voice costs
/// <see cref="StructureInfo.OscillatorCost"/> oscillators of its layer's structure (DRONE 2, PAD 3, ATMOS1 3, ATMOS2 3, FLUXY 3, NOISE 1);
/// UNISON needs no extra rule because it already allocates four voices per note (4 x the cost).
///
/// When <see cref="GlobalParamId.ClassicBudget"/> is on and the total exceeds <see cref="Limit"/>, voices are killed (the usual
/// ~5 ms click-free fade) starting with the LOWEST-priority layer (L4 NOISE, then L3, L2, L1; L1 has the highest priority).
/// Inside the layer the oldest RELEASING voice goes first, then the oldest held one; the note that was just played is never
/// its own victim. In UNISON a whole group of four goes at once. With the budget off nothing is touched (unlimited polyphony).
///
/// Audio thread only; allocation free and deterministic (only voice ages decide). <see cref="Used"/> is the oscillator count
/// after the last <see cref="Enforce"/>, for the UI ("OSC 27/34").
/// </summary>
public sealed class PolyphonyBudget
{
    public const int Limit = 34;

    private readonly SynthLayer[] _synth;
    private readonly NoiseLayer _noise;
    private readonly ParameterStore _params;
    // age of the voice at the moment it was killed by the budget: a dying voice stays Active for a few ms but costs nothing
    private readonly long[][] _dyingAge;
    private int _used;

    internal PolyphonyBudget(SynthLayer[] synth, NoiseLayer noise, ParameterStore parameters)
    {
        _synth = synth; _noise = noise; _params = parameters;
        _dyingAge = new long[synth.Length + 1][];
        for (int i = 0; i < synth.Length; i++) _dyingAge[i] = NewMarks(SynthLayer.VoiceCount);
        _dyingAge[synth.Length] = NewMarks(NoiseLayer.VoiceCount);
    }

    private static long[] NewMarks(int n) { var a = new long[n]; Array.Fill(a, -1L); return a; }

    /// <summary>Oscillators in use after the last <see cref="Enforce"/>.</summary>
    public int Used => Volatile.Read(ref _used);

    public bool Enabled => _params.Get(GlobalParamId.ClassicBudget) >= 0.5f;

    // ------------------------------------------------------------------ accounting

    private int SynthCost(int layer)
        => StructureInfo.OscillatorCost((Structure)Math.Clamp((int)MathF.Round(_params.Get(layer, ParamId.Structure)), 0, StructureInfo.MaxIndex));

    private bool Dying(int layer, int voice, bool active, long age)
    {
        long m = _dyingAge[layer][voice];
        if (m < 0) return false;
        if (active && age == m) return true;
        _dyingAge[layer][voice] = -1;       // finished or reused
        return false;
    }

    /// <summary>Oscillators one voice of the synth layer costs (its structure).</summary>
    internal int CostOfLayer(int layer) => SynthCost(layer);

    /// <summary>Oscillators held (sounding, not releasing, not being killed) by synth layers 0..<paramref name="layer"/>: what the layer and everything with higher priority keep.</summary>
    internal int HeldCostThrough(int layer)
    {
        int total = 0;
        for (int l = 0; l <= layer && l < _synth.Length; l++)
        {
            var vs = _synth[l].VoicesForTest;
            int n = 0;
            for (int i = 0; i < vs.Length; i++)
                if (vs[i].Active && !vs[i].IsReleasing && !Dying(l, i, true, vs[i].Age)) n++;
            total += n * SynthCost(l);
        }
        return total;
    }

    /// <summary>Current oscillator cost of all voices that are not being killed.</summary>
    public int Count()
    {
        int total = 0;
        for (int l = 0; l < _synth.Length; l++)
        {
            var vs = _synth[l].VoicesForTest;
            int c = SynthCost(l), n = 0;
            for (int i = 0; i < vs.Length; i++)
                if (vs[i].Active && !Dying(l, i, true, vs[i].Age)) n++;
            total += n * c;
        }
        var nv = _noise.VoicesForTest;
        int ni = _synth.Length, cnt = 0;
        for (int i = 0; i < nv.Length; i++)
            if (nv[i].Active && !Dying(ni, i, true, nv[i].Age)) cnt++;
        return total + cnt;
    }

    // ------------------------------------------------------------------ enforcement

    /// <summary>Recounts and, when the budget is on and exceeded, kills voices. Call after note-ons and once per chunk.</summary>
    public void Enforce()
    {
        int used = Count();
        if (used > Limit && Enabled)
        {
            for (int guard = 0; guard < 64 && used > Limit; guard++)
            {
                int freed = StealOne();
                if (freed <= 0) break;
                used -= freed;
            }
        }
        Volatile.Write(ref _used, used);
    }

    /// <summary>Kills one victim (a voice, or a UNISON group) in the lowest-priority layer that has one. Returns the oscillators freed.</summary>
    private int StealOne()
    {
        int noiseLayer = _synth.Length;
        for (int l = noiseLayer; l >= 0; l--)
        {
            int freed = l == noiseLayer ? StealNoise() : StealSynth(l);
            if (freed > 0) return freed;
        }
        return 0;
    }

    private int StealSynth(int l)
    {
        var layer = _synth[l];
        var vs = layer.VoicesForTest;
        long newest = -1;
        for (int i = 0; i < vs.Length; i++)
            if (vs[i].Active && !Dying(l, i, true, vs[i].Age) && vs[i].Age > newest) newest = vs[i].Age;
        // the newest note (all its unison voices share the age) is protected: the budget never silences what was just played
        int best = -1; bool bestRel = false;
        for (int i = 0; i < vs.Length; i++)
        {
            var v = vs[i];
            if (!v.Active || Dying(l, i, true, v.Age) || v.Age == newest) continue;
            bool rel = v.IsReleasing;
            if (best < 0 || (rel && !bestRel) || (rel == bestRel && v.Age < vs[best].Age)) { best = i; bestRel = rel; }
        }
        if (best < 0) return 0;
        int cost = SynthCost(l), freed = 0;
        bool unison = layer.Modes.Mode == VoiceMode.Unison;
        int from = best, to = best + 1;
        if (unison) { from = best / 4 * 4; to = from + 4; }
        for (int i = from; i < to; i++)
        {
            var v = vs[i];
            if (!v.Active || Dying(l, i, true, v.Age)) continue;
            if (unison && v.Age != vs[best].Age) continue;
            _dyingAge[l][i] = v.Age;
            v.Kill();
            freed += cost;
        }
        return freed;
    }

    private int StealNoise()
    {
        var vs = _noise.VoicesForTest;
        int l = _synth.Length;
        long newest = -1;
        for (int i = 0; i < vs.Length; i++)
            if (vs[i].Active && !Dying(l, i, true, vs[i].Age) && vs[i].Age > newest) newest = vs[i].Age;
        int best = -1; bool bestRel = false;
        for (int i = 0; i < vs.Length; i++)
        {
            var v = vs[i];
            if (!v.Active || Dying(l, i, true, v.Age) || v.Age == newest) continue;
            bool rel = v.IsReleasing;
            if (best < 0 || (rel && !bestRel) || (rel == bestRel && v.Age < vs[best].Age)) { best = i; bestRel = rel; }
        }
        if (best < 0) return 0;
        _dyingAge[l][best] = vs[best].Age;
        vs[best].Kill();
        return 1;
    }
}
