using System.Runtime.CompilerServices;

namespace Sambient.Dsp.Effects;

/// <summary>
/// GRAIN send effect: a tempo-synced stereo capture buffer (1/8, 1/4, 1/2 or 1 bar) that is played back as a cloud of up to
/// <see cref="MaxGrains"/> overlapping, windowed grains (10..500 ms) with random start positions (POSITION), playback speed (TIME WARP, with a
/// reverse probability), stereo scatter (SPREAD) and pitch (harmonize offset or a random interval from an octave / fifth / scale set).
/// FREEZE stops writing the buffer, FEEDBACK feeds the grain output back into it. All grain parameters are latched when a grain starts, so
/// changing a patch or a macro never touches playing grains (they finish with their old settings while new grains use the new ones:
/// that is the click-free patch switch). Grain reads are 4-point Hermite interpolated; the pool, the buffer and the windows are allocated
/// in the constructor; <see cref="Process"/> never allocates. Random choices use a seedable xorshift generator (deterministic).
/// Audio thread only (setters are meant to be called from it too, once per block).
/// </summary>
public sealed class GrainFx
{
    public const int MaxGrains = 32;
    /// <summary>Capture lengths in bars: 1/8, 1/4, 1/2, 1.</summary>
    public static readonly float[] SyncBars = { 0.125f, 0.25f, 0.5f, 1f };
    public static readonly string[] SyncNames = { "1/8", "1/4", "1/2", "1 BAR" };
    public const float MinBpm = 40f, MaxBpm = 250f;
    private const int WinSize = 1024;
    private const uint DefaultSeed = 0x9E3779B9u;

    private struct Grain
    {
        public double Dist;        // read position, in samples behind the write head
        public float Speed;        // playback speed (warp x pitch ratio)
        public float Dir;          // +1 forward, -1 reverse
        public int Age, Len, Shape;
        public bool Rev;
        public float Gain, PanL, PanR, Spread;
    }

    private static readonly float[][] Windows = BuildWindows();

    private readonly float _fs;
    private readonly float[] _bufL, _bufR;
    private readonly Grain[] _g = new Grain[MaxGrains];
    private int _n;                        // active grains: _g[0.._n)
    private int _len, _w;                  // capture length in samples, next write index
    private float _bpm = 90f;
    private int _sync = 2;
    private uint _rng;
    private readonly uint _seed;

    private GrainParams _p = GrainParams.Default;
    private bool _patchFreeze, _userFreeze;
    private float _mixTarget, _mix, _fbTarget, _fb, _sm;
    private float _acc, _yL, _yR, _flip = 1e-14f;
    private bool _wasFrozen;
    private int _fadeIn, _fadeLen;                   // unfreeze junction: the new input fades in over _fadeLen samples
    private int _scaleMask = 0b101010110101;          // major
    private readonly int[] _scaleIv = new int[24];
    private int _scaleIvCount;

    public GrainFx(float sampleRate, uint seed = DefaultSeed)
    {
        _fs = sampleRate;
        _seed = seed == 0 ? DefaultSeed : seed;
        _rng = _seed;
        int cap = (int)MathF.Ceiling(SyncBars[^1] * 4f * 60f / MinBpm * sampleRate) + 16;
        _bufL = new float[cap]; _bufR = new float[cap];
        _sm = FxMath.SmoothCoef(0.02f, sampleRate);
        SetScale(_scaleMask);
        SetMix(100f);
        _mix = _mixTarget; _fb = _fbTarget = _p.Feedback;
        UpdateLength();
    }

    // ------------------------------------------------------------------ control

    /// <summary>Capture length in samples for a tempo and a sync index (0..3), clamped to the preallocated buffer.</summary>
    public static int CaptureSamples(float bpm, int syncIndex, float sampleRate)
    {
        bpm = float.IsNaN(bpm) ? 90f : Math.Clamp(bpm, MinBpm, MaxBpm);
        syncIndex = Math.Clamp(syncIndex, 0, SyncBars.Length - 1);
        return Math.Max(64, (int)MathF.Round(SyncBars[syncIndex] * 4f * 60f / bpm * sampleRate));
    }

    public int CaptureLength => _len;
    public int ActiveGrains => _n;
    public float Bpm => _bpm;
    public int Sync => _sync;

    public void SetTempo(float bpm) { if (bpm != _bpm) { _bpm = float.IsNaN(bpm) ? 90f : Math.Clamp(bpm, MinBpm, MaxBpm); UpdateLength(); } }
    public void SetSync(int index) { index = Math.Clamp(index, 0, SyncBars.Length - 1); if (index != _sync) { _sync = index; UpdateLength(); } }

    private void UpdateLength()
    {
        _len = Math.Min(CaptureSamples(_bpm, _sync, _fs), _bufL.Length);
        if (_w >= _len) _w = 0;
    }

    /// <summary>Sets the resolved grain parameters (cheap; call once per block).</summary>
    public void SetParams(in GrainParams p)
    {
        _p = p;
        _patchFreeze = p.Freeze;
        _fbTarget = p.Feedback;
    }

    /// <summary>FREEZE: stop writing the capture buffer (the grains keep playing what is in it).</summary>
    public void SetFreeze(bool on) => _userFreeze = on;
    public bool Frozen => _userFreeze || _patchFreeze;

    /// <summary>Return level, hardware units 0..127 (same perceptual curve as the reverb return).</summary>
    public void SetMix(float mix0To127)
    {
        float x = FxMath.Clamp01(mix0To127 / 127f);
        _mixTarget = x * MathF.Sqrt(x) * 1.5f;
    }

    /// <summary>
    /// The scale for the SCALE pitch mode: bit i set = semitone i above the root belongs to the scale. A grain can take every interval
    /// (-12..+12, never 0) that keeps at least 70 % of the scale tones inside the scale (for a diatonic scale: 2nds, 4ths, 5ths, octaves), so the
    /// shifted copies stay in key whatever the input note is.
    /// </summary>
    public void SetScale(int mask12)
    {
        _scaleMask = mask12 & 0xFFF;
        int count = 0;
        for (int x = 0; x < 12; x++) count += (_scaleMask >> x) & 1;
        int c = 0;
        for (int d = -12; d <= 12; d++)
        {
            if (d == 0) continue;
            int score = 0;
            for (int x = 0; x < 12; x++)
                if (((_scaleMask >> x) & 1) != 0 && ((_scaleMask >> ((((x + d) % 12) + 12) % 12)) & 1) != 0) score++;
            if (score * 10 >= count * 7) _scaleIv[c++] = d;
        }
        if (c == 0) { _scaleIv[c++] = 12; _scaleIv[c++] = -12; }
        _scaleIvCount = c;
    }

    /// <summary>Clears the capture buffer, the grains and the feedback state; restarts the random generator.</summary>
    public void Reset()
    {
        Array.Clear(_bufL); Array.Clear(_bufR);
        _n = 0; _w = 0; _acc = 0f; _yL = _yR = 0f; _fadeIn = 0; _wasFrozen = false;
        _mix = _mixTarget; _fb = _fbTarget;
        _rng = _seed;
    }

    // ------------------------------------------------------------------ random

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private float Rand()
    {
        uint x = _rng;
        x ^= x << 13; x ^= x >> 17; x ^= x << 5;
        _rng = x;
        return (x >> 8) * (1f / 16777216f);
    }

    private float PickSemis()
    {
        float semis = _p.PitchSemis;
        if (_p.PitchMode == GrainPitchMode.Fixed || Rand() >= _p.PitchRand) return semis;
        switch (_p.PitchMode)
        {
            case GrainPitchMode.Octaves: semis += Rand() < 0.5f ? -12f : 12f; break;
            case GrainPitchMode.Fifths:
            {
                float r = Rand();
                semis += r < 0.4f ? 7f : r < 0.7f ? 12f : r < 0.85f ? -5f : -12f;
                break;
            }
            default:
            {
                int iv = _scaleIv[(int)(Rand() * _scaleIvCount) % _scaleIvCount];
                semis += iv;
                break;
            }
        }
        return semis;
    }

    // ------------------------------------------------------------------ grains

    private void Spawn()
    {
        if (_n >= MaxGrains) return;
        var p = _p;
        float semis = Math.Clamp(PickSemis(), -24f, 24f);
        float speed = Math.Clamp(p.Warp * MathF.Pow(2f, semis * (1f / 12f)), 0.125f, 4f);
        int len = Math.Max(32, (int)(p.SizeMs * 0.001f * _fs));
        len = Math.Min(len, (int)((_len - 8) / (speed + 2.5f)));
        if (len < 32) return;
        bool rev = p.Reverse > 0f && Rand() < p.Reverse;
        double dmin, dmax;
        if (!rev) { dmin = speed * len + 2; dmax = _len - 3 - len; }
        else { dmin = 2; dmax = _len - 3 - (speed + 1f) * len; }
        if (dmax < dmin) dmax = dmin;
        ref var g = ref _g[_n++];
        g.Dist = dmin + Rand() * p.Position * (dmax - dmin);
        g.Speed = speed; g.Rev = rev; g.Dir = rev ? -1f : 1f;
        g.Age = 0; g.Len = len; g.Shape = (int)p.Shape;
        g.Gain = 1f / MathF.Sqrt(Math.Max(1f, p.Overlap));
        float pan = (Rand() * 2f - 1f);
        float ang = (pan + 1f) * (MathF.PI / 4f);
        g.PanL = 1.41421356f * MathF.Cos(ang); g.PanR = 1.41421356f * MathF.Sin(ang);
        g.Spread = p.Spread;
    }

    /// <summary>
    /// Writing resumes where it stopped, so the stored stream has a time gap at the write position: the frozen content ends at one phase, the new
    /// input starts at another. To keep that junction click-free (grains replay it for a whole capture length) the last few ms of the frozen
    /// content are faded out and the new input is faded in over the same time (a short dip instead of a step).
    /// </summary>
    private void BeginUnfreeze()
    {
        int f = Math.Max(8, Math.Min((int)(0.006f * _fs), _len / 8));
        for (int k = 0; k < f; k++)
        {
            int idx = _w - f + k;
            if (idx < 0) idx += _len;
            float g = 1f - (k + 1) / (float)(f + 1);
            _bufL[idx] *= g; _bufR[idx] *= g;
        }
        _fadeLen = f; _fadeIn = f;
    }

    // ------------------------------------------------------------------ audio

    /// <summary>
    /// Processes a block. <paramref name="outL"/> / <paramref name="outR"/> are OVERWRITTEN with the wet signal (already scaled by the mix level).
    /// All spans have the same length.
    /// </summary>
    public void Process(ReadOnlySpan<float> inL, ReadOnlySpan<float> inR, Span<float> outL, Span<float> outR)
    {
        int n = Math.Min(Math.Min(inL.Length, inR.Length), Math.Min(outL.Length, outR.Length));
        float sm = _sm;
        bool frozen = _userFreeze || _patchFreeze;
        if (_wasFrozen && !frozen) BeginUnfreeze();
        _wasFrozen = frozen;
        float head = frozen ? 0f : 1f;
        int len = _len;
        float rate = 1f / Math.Max(32f, _p.SizeMs * 0.001f * _fs) * _p.Overlap;     // grains per sample
        var bufL = _bufL; var bufR = _bufR;
        var win = Windows;

        for (int s = 0; s < n; s++)
        {
            _mix += (_mixTarget - _mix) * sm;
            _fb += (_fbTarget - _fb) * sm;

            // --- capture
            if (!frozen)
            {
                float il = inL[s], ir = inR[s];
                if (!float.IsFinite(il)) il = 0f;
                if (!float.IsFinite(ir)) ir = 0f;
                _flip = -_flip;
                float gin = 1f;
                if (_fadeIn > 0) { gin = (_fadeLen - _fadeIn + 1) / (float)(_fadeLen + 1); _fadeIn--; }
                bufL[_w] = Math.Clamp((il + _fb * _yL) * gin, -4f, 4f) + _flip;
                bufR[_w] = Math.Clamp((ir + _fb * _yR) * gin, -4f, 4f) + _flip;
                if (++_w >= len) _w = 0;
            }

            // --- spawn (regular spacing when POSITION = 0: stutter, otherwise +-25 % timing jitter)
            _acc += rate;
            if (_acc >= 1f)
            {
                _acc -= _p.Position <= 0f ? 1f : 1f + (Rand() - 0.5f) * 0.5f;
                if (_acc < 0f) _acc = 0f;
                Spawn();
            }

            // --- grains
            float oL = 0f, oR = 0f;
            for (int i = _n - 1; i >= 0; i--)
            {
                ref var g = ref _g[i];
                if (g.Age >= g.Len) { _g[i] = _g[--_n]; continue; }
                float ph = (g.Age + 0.5f) * (1f / g.Len);
                if (g.Rev && g.Shape == 2) ph = 1f - ph;
                float wpos = ph * (WinSize - 1);
                int wi = (int)wpos;
                float wf = wpos - wi;
                var wt = win[g.Shape];
                float wv = (wt[wi] + (wt[wi + 1] - wt[wi]) * wf) * g.Gain;

                double pos = _w - g.Dist;
                while (pos < 0) pos += len;
                while (pos >= len) pos -= len;
                int i0 = (int)pos;
                float f = (float)(pos - i0);
                int im = i0 == 0 ? len - 1 : i0 - 1, i1 = i0 + 1 >= len ? i0 + 1 - len : i0 + 1, i2 = i1 + 1 >= len ? i1 + 1 - len : i1 + 1;
                float l = FxMath.Hermite(bufL[im], bufL[i0], bufL[i1], bufL[i2], f);
                float r = FxMath.Hermite(bufR[im], bufR[i0], bufR[i1], bufR[i2], f);
                float sp = g.Spread;
                if (sp > 0f)
                {
                    float m = 0.5f * (l + r);
                    l += sp * (m * g.PanL - l);
                    r += sp * (m * g.PanR - r);
                }
                oL += l * wv; oR += r * wv;
                g.Dist += head - g.Dir * g.Speed;
                g.Age++;
            }

            // --- bounded output
            const float lim = 1.5f;
            float yl = lim * FxMath.Tanh(oL * (1f / lim)), yr = lim * FxMath.Tanh(oR * (1f / lim));
            _yL = yl; _yR = yr;
            outL[s] = yl * _mix;
            outR[s] = yr * _mix;
        }
    }

    // ------------------------------------------------------------------ windows

    private static float[][] BuildWindows()
    {
        var w = new float[3][];
        for (int k = 0; k < 3; k++) w[k] = new float[WinSize + 1];
        for (int i = 0; i <= WinSize; i++)
        {
            float t = i / (float)WinSize;
            // Hann
            w[0][i] = 0.5f - 0.5f * MathF.Cos(MathF.Tau * t);
            // Tukey (alpha 0.5): cosine tapers over the outer quarters, flat in the middle
            const float a = 0.5f;
            w[1][i] = t < a * 0.5f ? 0.5f * (1f - MathF.Cos(MathF.Tau * t / a))
                    : t > 1f - a * 0.5f ? 0.5f * (1f - MathF.Cos(MathF.Tau * (1f - t) / a)) : 1f;
            // exponential decay after a short raised-cosine attack, with a short taper to exactly zero at the end
            float att = t < 0.03f ? 0.5f * (1f - MathF.Cos(MathF.PI * t / 0.03f)) : 1f;
            float tail = t > 0.95f ? 0.5f * (1f + MathF.Cos(MathF.PI * (t - 0.95f) / 0.05f)) : 1f;
            w[2][i] = att * tail * MathF.Exp(-5f * t) * 1.4f;
        }
        w[0][0] = w[0][WinSize] = w[1][0] = w[1][WinSize] = w[2][0] = w[2][WinSize] = 0f;
        return w;
    }
}
