using System.Runtime.CompilerServices;

namespace Sambient.Dsp.Flux;

/// <summary>
/// Allocation-free sliced-sample oscillator (mutable struct; keep it in a field or array element, never copy it by accident).
/// Audio-thread safe: no locks, no allocation, no virtual calls. Not thread-safe itself. The <see cref="FluxSource"/> passed to
/// <see cref="SetSource"/> is immutable and may be shared by any number of oscillators.
///
/// Playback model (docs/flux-layer-design.md 4.3):
/// - The SCAN position 0..255 (slice index with a fraction) picks a slice A = floor and its neighbour B; the output is
///   (1-f)*gain[A]*read(A) + f*gain[B]*read(B), so scanning across slice boundaries is continuous by construction.
/// - Each slice loops over its window [S, S+Le+X): the head of the loop is crossfaded over the last X frames, p wraps by Le,
///   so a held note sustains forever. Pitched sources (whole periods, zero-crossing aligned) use a linear fade, unpitched ones an
///   equal-power fade.
/// - Pitch: the caller passes the step in source frames per output sample (<see cref="BeginChunk"/>); it is ramped linearly
///   per sample. Reads are 4-point Hermite (<see cref="Hermite4"/>). Mip selection by the step (like the wavetable mips):
///   level k is alias-free up to a step of 1.1 / 1.83 / 3.66 / 7.32, with a 0.15 octave crossfade to the next level below
///   each limit.
/// - A jump of more than one slice in a single sample (never produced by the smoothed layer controls) crossfades from the old
///   state over 5 ms. So does a change of the loop-length setting (<see cref="SetLoop"/>): every slice has three loop lengths
///   and gain sets (SHORT / MED / LONG, see <see cref="FluxAnalyzer"/>), the old state keeps playing with its own table and fade.
/// - Natural attack (<see cref="SetOnset"/>): at note start the source's own first 0.2 s plays from the region start at the note's
///   pitch (position q advances with the same rate as the loop), held 80 ms, then crossfaded (smoothstep; linear for pitched,
///   equal-power for unpitched sources) into the scanned loop, whose phase is aligned to q (loop position = q - slice start,
///   modulo the loop length) so that pitched material stays coherent through the seam. The onset keeps the source's own dynamics:
///   it has the constant gain of slice 0 (not the per-slice loudness flattening), so a pluck's decay inside the first 0.2 s survives.
/// - A missing source (null) renders 0.
/// </summary>
public struct FluxOscillator
{
    private const float FadeOctaves = 0.15f;
    private const int FadeTable = 256;
    // log2 of the largest step each mip level is alias-free for (1.1, 1.83, 3.66; the last level has no limit)
    private static readonly double[] LevelLimitLog2 = [0.13750352374993502, 0.8714, 1.8714];
    private static readonly float[] FadeCos = BuildFade(true), FadeSin = BuildFade(false);

    private FluxSource? _src;
    private double _rate, _rateStep;     // source frames per output sample (ramped)
    private double _pLo, _pHi;           // loop positions of slice iLo and iLo+1 in [0, Le + X)
    private int _iLo;                   // -1 = not started
    private int _mipHi, _mipLo; private float _wHi;
    private float _xf, _xfTarget;        // loop crossfade length in level-0 frames (ramped by FadeRamp per sample)
    private int _tbl, _oTbl; private float _oXf;     // loop-length table (0 SHORT, 1 MED, 2 LONG) and the old state's table / fade
    private bool _onsetEnabled, _onsetOn; private double _q;   // natural attack: enabled for the next note, playing, position in frames from the region start
    private bool _xfSet, _first;
    private float _lastF;
    // 5 ms crossfade after a slice jump: the old state keeps playing and fades out
    private int _fadeLeft; private float _fadeInv;
    private double _oLo, _oHi; private int _oI; private float _oF;
    private int _fadeSamples;
    private const float FadeRamp = 2f;   // frames per sample: LOOP changes sweep the whole 0..60 ms range in about 20 ms

    /// <summary>The slice the oscillator currently reads as slice A (test hook).</summary>
    public readonly int Slice => _iLo;
    public readonly FluxSource? Source => _src;

    /// <summary>Output sample rate in Hz (sets the jump-crossfade length to 5 ms and the loop-fade ramp). Call once at construction.</summary>
    public void SetSampleRate(double fs)
    {
        _fadeSamples = Math.Max(16, (int)(0.005 * fs));
    }

    /// <summary>Starts a note on <paramref name="source"/>: phases at the loop start of the current slice, all fades reset. Null = silence.</summary>
    public void SetSource(FluxSource? source)
    {
        _src = source;
        if (_fadeSamples <= 0) _fadeSamples = 240;
        _pLo = _pHi = 0; _iLo = -1; _fadeLeft = 0;
        _xf = 0f; _xfSet = false;
        _mipHi = _mipLo = 0; _wHi = 1f;
        _rate = 0; _rateStep = 0; _first = true;
        _onsetOn = false; _q = 0;
    }

    /// <summary>Natural attack for the next note (call before the first <see cref="Next"/> after <see cref="SetSource"/>; a note that already started keeps its setting).</summary>
    public void SetOnset(bool enabled) => _onsetEnabled = enabled;

    /// <summary>True while the natural attack is still audible (test hook).</summary>
    public readonly bool OnsetActive => _onsetOn;

    /// <summary>
    /// Selects the loop length setting (0 SHORT, 1 MED, 2 LONG) and the loop crossfade length in level-0 frames. A change of the
    /// setting while a note sounds crossfades from the old state over 5 ms (loop lengths differ, so positions cannot be mapped).
    /// </summary>
    public void SetLoop(int table, float frames)
    {
        table = table < 0 ? 0 : table >= FluxSource.LoopSets ? FluxSource.LoopSets - 1 : table;
        float max = _src != null ? (float)_src.FadeFrames(FluxSource.MaxFadeSeconds) : 0f;
        float tgt = frames < 0f ? 0f : frames > max ? max : frames;
        if (!_xfSet) { _tbl = table; _xf = _xfTarget = tgt; _xfSet = true; return; }
        if (table == _tbl) { _xfTarget = tgt; return; }
        var src = _src;
        if (src != null && _iLo >= 0)
        {
            _oI = _iLo; _oLo = _pLo; _oHi = _pHi; _oF = _lastF; _oTbl = _tbl; _oXf = _xf;
            _fadeLeft = _fadeSamples; _fadeInv = 1f / _fadeSamples;
            _tbl = table; _xf = _xfTarget = tgt;
            _pLo = Fit(src, _pLo, _iLo); _pHi = Fit(src, _pHi, _iLo + 1);
        }
        else { _tbl = table; _xf = _xfTarget = tgt; }
    }

    /// <summary>Loop crossfade length in level-0 source frames (LOOP knob). Changes are ramped (never steps the fade weight).</summary>
    public void SetLoopFade(float frames) => SetLoop(_tbl, frames);

    /// <summary>
    /// Begins a chunk of <paramref name="n"/> samples: <paramref name="step"/> = source frames per output sample at the chunk end
    /// (rate ramps linearly from the previous value; first call jumps). Selects the mip level. Negative steps play backwards.
    /// </summary>
    public void BeginChunk(double step, int n)
    {
        if (!(step > -64.0 && step < 64.0)) step = 0.0;
        if (_first) { _rate = step; _first = false; }
        _rateStep = (step - _rate) / Math.Max(1, n);
        double a = Math.Abs(step);
        if (a < 1e-6) { _mipHi = _mipLo = 0; _wHi = 1f; return; }
        double lg = Math.Log2(a);
        int k = 0;
        while (k < 3 && lg > LevelLimitLog2[k]) k++;
        if (k < 3)
        {
            float d = (float)(LevelLimitLog2[k] - lg);
            if (d < FadeOctaves) { _mipHi = k; _mipLo = k + 1; _wHi = d / FadeOctaves; return; }
        }
        _mipHi = _mipLo = k; _wHi = 1f;
    }

    /// <summary>Renders one sample at slice position <paramref name="scan"/> (0..255, clamped; fractions blend neighbouring slices).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float Next(float scan)
    {
        var src = _src;
        if (src == null) return 0f;
        if (!(scan > 0f)) scan = 0f; else if (scan > 255f) scan = 255f;
        int i = (int)scan;
        if (i > 254) i = 254;
        float f = scan - i;
        if (i != _iLo) Retarget(src, i);

        // loop fade length ramp
        if (_xf != _xfTarget)
        {
            float d = _xfTarget - _xf;
            _xf = Math.Abs(d) <= FadeRamp ? _xfTarget : _xf + (d > 0 ? FadeRamp : -FadeRamp);
        }

        var loops = src.LoopTables[_tbl];
        float y = ReadPair(src, _tbl, _xf, _iLo, f, _pLo, _pHi);
        if (_fadeLeft > 0)
        {
            float o = ReadPair(src, _oTbl, _oXf, _oI, _oF, _oLo, _oHi);
            y += (o - y) * (_fadeLeft * _fadeInv);
            _fadeLeft--;
            var ol = src.LoopTables[_oTbl];
            _oLo = Advance(_oLo, ol[_oI], _oXf);
            _oHi = Advance(_oHi, ol[_oI + 1], _oXf);
        }
        if (_onsetOn) y = Onset(src, y);
        _lastF = f;
        _pLo = Advance(_pLo, loops[_iLo], _xf);
        _pHi = Advance(_pHi, loops[_iLo + 1], _xf);
        _rate += _rateStep;
        return y;
    }

    /// <summary>Mixes the natural attack (source read from its region start) into the scanned-loop sample <paramref name="loop"/> and advances it.</summary>
    private float Onset(FluxSource src, float loop)
    {
        double q = _q;
        if (q >= src.OnsetEnd || q < 0) { _onsetOn = false; return loop; }
        float on = ReadMip(src, FluxSource.DataOffset + q) * src.GainTables[_tbl][0];
        float w = 0f;
        if (q > src.OnsetHold) { w = (float)((q - src.OnsetHold) / (src.OnsetEnd - src.OnsetHold)); w = w * w * (3f - 2f * w); }
        _q = q + Math.Max(Math.Abs(_rate), 0.02);
        if (src.Pitched) return on + (loop - on) * w;
        int j = (int)(w * FadeTable);
        return on * FadeCos[j] + loop * FadeSin[j];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private readonly double Advance(double p, double le, float xf)
    {
        p += _rate;
        double x = Math.Min(xf, 0.5 * le);
        if (p >= le + x) p -= le;
        else if (p < 0) p += le;
        if (p < 0 || p >= le + x) p = 0;     // safety (never expected): stay inside the window
        return p;
    }

    private void Retarget(FluxSource src, int i)
    {
        int d = i - _iLo;
        if (_iLo >= 0 && d == 1) { _pLo = _pHi; _pHi = Fit(src, _pHi, i + 1); }
        else if (_iLo >= 0 && d == -1) { _pHi = _pLo; _pLo = Fit(src, _pLo, i); }
        else
        {
            if (_iLo >= 0)
            {
                _oI = _iLo; _oLo = _pLo; _oHi = _pHi; _oF = _lastF; _oTbl = _tbl; _oXf = _xf;
                _fadeLeft = _fadeSamples; _fadeInv = 1f / _fadeSamples;
            }
            if (_iLo < 0 && _onsetEnabled && src.OnsetEnd > 0)
            {
                // note start with the natural attack: loop phases follow the onset position q = 0 (period-coherent for pitched sources)
                _onsetOn = true; _q = 0;
                _pLo = Align(src, i); _pHi = Align(src, i + 1);
            }
            else
            {
                double p = _iLo >= 0 ? _pLo : 0.0;
                _pLo = Fit(src, p, i); _pHi = Fit(src, p, i + 1);
            }
        }
        _iLo = i;
    }

    private readonly double Fit(FluxSource src, double p, int slice)
    {
        double le = src.LoopTables[_tbl][slice];
        if (p >= le + Math.Min(_xf, 0.5 * le)) p -= Math.Floor(p / le) * le;
        return p < 0 ? 0 : p;
    }

    /// <summary>Loop position of <paramref name="slice"/> that reads the same source frame (modulo the loop length) as the onset at q = 0.</summary>
    private readonly double Align(FluxSource src, int slice)
    {
        double le = src.LoopTables[_tbl][slice];
        double a = FluxSource.DataOffset - (double)src.Starts[slice];
        double p = a - Math.Floor(a / le) * le;
        return p < 0 || p >= le ? 0 : p;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private float ReadPair(FluxSource src, int tbl, float xf, int i, float f, double pLo, double pHi)
    {
        var gains = src.GainTables[tbl];
        if (f < 1e-4f) return ReadSlice(src, tbl, xf, i, pLo) * gains[i];
        if (f > 0.9999f) return ReadSlice(src, tbl, xf, i + 1, pHi) * gains[i + 1];
        float a = ReadSlice(src, tbl, xf, i, pLo) * gains[i];
        float b = ReadSlice(src, tbl, xf, i + 1, pHi) * gains[i + 1];
        return a + (b - a) * f;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private readonly float ReadSlice(FluxSource src, int tbl, float xf, int slice, double p)
    {
        double s = src.Starts[slice];
        double le = src.LoopTables[tbl][slice];
        if (p < le) return ReadMip(src, s + p);
        double x = Math.Min(xf, 0.5 * le);
        float w = x > 0.0 ? (float)((p - le) / x) : 1f;
        if (w > 1f) w = 1f;
        float tail = ReadMip(src, s + p);
        float head = ReadMip(src, s + (p - le));
        if (src.Pitched) return tail + (head - tail) * w;
        int k = (int)(w * FadeTable);
        return tail * FadeCos[k] + head * FadeSin[k];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private readonly float ReadMip(FluxSource src, double pos)
    {
        float y = ReadLevel(src.Mips[_mipHi], pos);
        if (_wHi < 1f)
        {
            float lo = ReadLevel(src.Mips[_mipLo], pos);
            y = lo + (y - lo) * _wHi;
        }
        return y;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float ReadLevel(float[] d, double pos)
    {
        int i = (int)pos;
        float t = (float)(pos - i);
        return Hermite4.Interpolate(d[i - 1], d[i], d[i + 1], d[i + 2], t);
    }

    private static float[] BuildFade(bool cos)
    {
        var t = new float[FadeTable + 1];
        for (int i = 0; i <= FadeTable; i++)
        {
            double a = 0.5 * Math.PI * i / FadeTable;
            t[i] = (float)(cos ? Math.Cos(a) : Math.Sin(a));
        }
        return t;
    }
}
