using Sambient.Dsp.Wavetables;
using Sambient.Engine;

namespace Sambient.App.Controls;

/// <summary>
/// The numbers behind the spectrum analyzer (no UI types, unit-testable): Hann-windowed FFT of the newest samples of a
/// <see cref="SpectrumTap"/>, mapped onto log-spaced display points (20 Hz - 20 kHz) with 1/6-octave smoothing, in dBFS (a full-scale
/// sine reads 0 dB), followed by attack / release ballistics and a peak-hold line that holds, then decays. Every buffer is allocated once;
/// <see cref="Update"/> allocates nothing.
/// </summary>
public sealed class SpectrumModel
{
    public const int FftSize = 8192;
    public const int Points = 192;
    public const double MinHz = 20, MaxHz = 20000;
    public const float FloorDb = -90f, CeilDb = 0f;
    /// <summary>Smoothing bandwidth in octaves (1/6 octave: +-1/12 octave around every point).</summary>
    public const double SmoothOctaves = 1.0 / 6.0;

    // ballistics at ~30 updates per second
    private const float Attack = 0.65f;            // fraction of the way up per frame (fast)
    private const float Release = 0.10f;           // fraction of the way down per frame (slow, ~300 ms)
    private const double HannEnbwBins = 1.5;
    private const int PeakHoldFrames = 36;         // ~1.2 s
    private const float PeakFallDb = 1.1f;         // dB per frame after the hold

    private readonly Fft _fft = Fft.GetShared(FftSize);
    private readonly double[] _window = new double[FftSize];
    private readonly double[] _re = new double[FftSize], _im = new double[FftSize];
    private readonly float[] _samples = new float[FftSize];
    private readonly double[] _power = new double[FftSize / 2 + 1];
    private readonly double _norm;

    private int _sampleRate;
    private readonly double[] _loBin = new double[Points], _hiBin = new double[Points];
    private readonly int[] _holdLeft = new int[Points];

    /// <summary>Centre frequency of every display point (log-spaced).</summary>
    public double[] FreqHz { get; } = new double[Points];
    /// <summary>Smoothed level with attack / release ballistics, dBFS (FloorDb..CeilDb).</summary>
    public float[] Level { get; } = new float[Points];
    /// <summary>Peak-hold line, dBFS.</summary>
    public float[] Peak { get; } = new float[Points];
    /// <summary>Instantaneous (unballasted) level of the last frame, dBFS - for tests.</summary>
    public float[] Raw { get; } = new float[Points];

    public SpectrumModel()
    {
        double sum = 0;
        for (int i = 0; i < FftSize; i++)
        {
            _window[i] = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / FftSize);     // periodic Hann
            sum += _window[i];
        }
        _norm = 2.0 / sum;                                                       // amplitude-true: a sine of amplitude A reads A
        for (int p = 0; p < Points; p++)
        {
            FreqHz[p] = MinHz * Math.Pow(MaxHz / MinHz, p / (double)(Points - 1));
            Level[p] = Peak[p] = Raw[p] = FloorDb;
        }
    }

    /// <summary>Forgets the ballistics (source switch): everything drops to the floor.</summary>
    public void Reset()
    {
        for (int p = 0; p < Points; p++) { Level[p] = Peak[p] = Raw[p] = FloorDb; _holdLeft[p] = 0; }
    }

    private void Prepare(int sampleRate)
    {
        _sampleRate = sampleRate;
        double binHz = (double)sampleRate / FftSize;
        double half = Math.Pow(2.0, SmoothOctaves / 2);
        for (int p = 0; p < Points; p++)
        {
            _loBin[p] = FreqHz[p] / half / binHz;
            _hiBin[p] = FreqHz[p] * half / binHz;
        }
    }

    /// <summary>Reads the newest window from the tap and updates the levels. Returns false (and decays) when no sample rate is known.</summary>
    public void Update(SpectrumTap tap, int sampleRate)
    {
        // false with enough samples written = the writer lapped the reader (torn copy): keep the previous frame
        if (!tap.ReadLatest(_samples) && tap.Written >= _samples.Length) return;
        Update(_samples, sampleRate);
    }

    /// <summary>Analyzes one window of <see cref="FftSize"/> samples (a shorter span is zero-padded at the start, a longer one uses its newest samples).</summary>
    public void Update(ReadOnlySpan<float> window, int sampleRate)
    {
        if (sampleRate != _sampleRate) Prepare(sampleRate);
        int n = Math.Min(window.Length, FftSize);
        var src = window.Slice(window.Length - n);
        int off = FftSize - n;
        for (int i = 0; i < off; i++) { _re[i] = 0; _im[i] = 0; }
        for (int i = 0; i < n; i++) { _re[off + i] = src[i] * _window[off + i]; _im[off + i] = 0; }
        _fft.Forward(_re, _im);
        int bins = FftSize / 2;
        for (int k = 0; k <= bins; k++) _power[k] = (_re[k] * _re[k] + _im[k] * _im[k]) * _norm * _norm;

        double nyquist = sampleRate * 0.5;
        for (int p = 0; p < Points; p++)
        {
            float db;
            if (FreqHz[p] >= nyquist) db = FloorDb;
            else
            {
                double lo = _loBin[p], hi = Math.Min(_hiBin[p], bins);
                double pw;
                if (hi - lo < 1.0)
                {
                    // narrower than a bin (low end): interpolate between the neighbouring bins at the centre
                    double c = 0.5 * (lo + hi);
                    int k0 = (int)c; int k1 = Math.Min(k0 + 1, bins);
                    double f = c - k0;
                    pw = _power[k0] * (1 - f) + _power[k1] * f;
                }
                else
                {
                    int k0 = (int)Math.Ceiling(lo), k1 = (int)Math.Floor(hi);
                    double acc = 0; int cnt = 0;
                    for (int k = k0; k <= k1; k++) { acc += _power[k]; cnt++; }
                    // band power: the mean bin power scaled by the band width in Hann-ENBW units (1.5 bins), so a tone reads its true
                    // amplitude (the lobe energy is summed, not averaged away) and noise reads as band level (pink noise looks flat)
                    pw = cnt > 0 ? acc / cnt : _power[(int)Math.Round(0.5 * (lo + hi))];
                    pw *= Math.Max(1.0, (hi - lo) / HannEnbwBins);
                }
                db = pw <= 1e-18 ? FloorDb : (float)(10.0 * Math.Log10(pw));
                if (!(db > FloorDb)) db = FloorDb;
                if (db > CeilDb) db = CeilDb;
            }
            Raw[p] = db;
            float cur = Level[p];
            cur += (db - cur) * (db > cur ? Attack : Release);
            Level[p] = cur;
            if (cur >= Peak[p]) { Peak[p] = cur; _holdLeft[p] = PeakHoldFrames; }
            else if (_holdLeft[p] > 0) _holdLeft[p]--;
            else Peak[p] = Math.Max(FloorDb, Peak[p] - PeakFallDb);
        }
    }

    /// <summary>x position (0..1) of a frequency on the log axis.</summary>
    public static double FreqToX(double hz) => Math.Log(hz / MinHz) / Math.Log(MaxHz / MinHz);

    /// <summary>y position (0 = top = CeilDb, 1 = bottom = FloorDb) of a level.</summary>
    public static double DbToY(double db) => (CeilDb - Math.Clamp(db, FloorDb, CeilDb)) / (CeilDb - FloorDb);
}
