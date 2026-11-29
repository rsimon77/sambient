using Sambient.Audio;
using Sambient.Dsp.Params;

namespace Sambient.Engine;

/// <summary>
/// The engine's view of the line input. Once per engine chunk the audio thread calls <see cref="Fetch"/>: it pulls the chunk's frames
/// from the <see cref="InputRing"/> (silence when no input is attached or the ring is dry), meters the RAW input (peak L / R, clip
/// flag), then applies LINE IN GAIN (smoothed) and MONO. The conditioned block (<see cref="L"/> / <see cref="R"/>, <see cref="Count"/>
/// frames) is what the direct line mix, the LN.IN noise source and the sampler all see. Allocation-free.
/// </summary>
public sealed class LineInput
{
    private readonly ParameterStore _params;
    private readonly float[] _tmp = new float[AudioEngine.MaxBlock * 2];
    private SmoothedValue _gain;
    private InputRing? _ring;

    private float _peakL, _peakR;           // audio thread running peaks (with decay)
    private float _pubPeakL, _pubPeakR;     // published
    private int _clip;                      // 1 once a raw sample reached full scale since the last ResetClip
    private int _hasSignal;                 // 1 when the last chunk carried real (ring-supplied) audio

    /// <summary>Conditioned input of the current chunk (after GAIN / MONO). Only the first <see cref="Count"/> entries are valid.</summary>
    public readonly float[] L = new float[AudioEngine.MaxBlock], R = new float[AudioEngine.MaxBlock];
    public int Count { get; private set; }

    /// <summary>True while an input source is attached (the block may still be silent).</summary>
    public bool IsAttached => Volatile.Read(ref _ring) != null;

    public LineInput(ParameterStore parameters, int sampleRate)
    {
        _params = parameters;
        _gain = new SmoothedValue(ParamCurves.LevelGain(parameters.Get(GlobalParamId.LineInGain)), sampleRate, 20f);
    }

    /// <summary>Attaches (or with null detaches) the ring the input stream writes into. Any thread.</summary>
    public void Attach(InputRing? ring) => Volatile.Write(ref _ring, ring);

    /// <summary>Raw input peak (before GAIN / MONO) of the left / right channel, with a ~0.9 per block decay. 0..1+; read by the UI meters.</summary>
    public float PeakLeft => Volatile.Read(ref _pubPeakL);
    public float PeakRight => Volatile.Read(ref _pubPeakR);
    /// <summary>True when the raw input reached full scale (|x| &gt;= 0.999) since <see cref="ResetClip"/>.</summary>
    public bool Clipped => Volatile.Read(ref _clip) != 0;
    public void ResetClip() => Volatile.Write(ref _clip, 0);

    /// <summary>True when the most recent chunk carried real audio from the ring (false: silence from an empty / unprimed ring or no input).</summary>
    public bool HasSignal => Volatile.Read(ref _hasSignal) != 0;

    /// <summary>Audio thread. Fills <see cref="L"/> / <see cref="R"/> with <paramref name="n"/> frames.</summary>
    internal void Fetch(int n)
    {
        Count = n;
        var ring = Volatile.Read(ref _ring);
        var l = L.AsSpan(0, n); var r = R.AsSpan(0, n);
        if (ring == null)
        {
            l.Clear(); r.Clear();
            Publish(0f, 0f, false);
            return;
        }
        bool real = ring.Read(_tmp, n);
        float pl = 0f, pr = 0f;
        bool mono = _params.Get(GlobalParamId.LineInMono) >= 0.5f;
        _gain.SetTarget(ParamCurves.LevelGain(_params.Get(GlobalParamId.LineInGain)));
        for (int i = 0; i < n; i++)
        {
            float a = _tmp[2 * i], b = _tmp[2 * i + 1];
            float aa = MathF.Abs(a), ab = MathF.Abs(b);
            if (aa > pl) pl = aa;
            if (ab > pr) pr = ab;
            float g = _gain.Next();
            if (mono) { a = b = 0.5f * (a + b); }
            l[i] = a * g; r[i] = b * g;
        }
        if (pl >= 0.999f || pr >= 0.999f) Volatile.Write(ref _clip, 1);
        Publish(pl, pr, real);
    }

    private void Publish(float pl, float pr, bool real)
    {
        _peakL = Math.Max(pl, _peakL * 0.9f);
        _peakR = Math.Max(pr, _peakR * 0.9f);
        Volatile.Write(ref _pubPeakL, _peakL);
        Volatile.Write(ref _pubPeakR, _peakR);
        Volatile.Write(ref _hasSignal, real ? 1 : 0);
    }
}
