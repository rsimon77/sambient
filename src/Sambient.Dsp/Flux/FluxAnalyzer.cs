namespace Sambient.Dsp.Flux;

/// <summary>
/// Offline analysis that turns a mono recording into a <see cref="FluxSource"/> (docs/flux-layer-design.md section 4.2 and 18).
/// Runs on a worker thread at load time, never on the audio thread; deterministic (same input, same source), about 60 ms for a 5 s
/// source at 32 kHz.
///
/// Steps: (1) region trim to where the short-time RMS exceeds -50 dBFS (at most 8 s, at least 0.25 s) | (2) YIN pitch detection
/// on the loudest second (parabola-free: the lag is refined with a Hermite-interpolated difference function, a few hundredths
/// of a cent on clean tones) | (3) 256 slices spread evenly over the usable start range | (4) every slice start moves to the
/// nearest rising zero crossing within half a period (2 ms when unpitched); THREE loop tables share the slice starts: SHORT (a whole
/// number of periods, at least 4 and 20 ms; unpitched 80 ms with a correlation-chosen end), MED (about 150 ms) and LONG (about 420 ms),
/// where pitched loops are the nearest whole number of periods trimmed by up to half a period to the best seam and unpitched ones pick the
/// best correlating end within +-10 ms; MED / LONG loops of the last slices shrink to what is left of the region | (5) per-table slice
/// loudness gains (median-referenced, clamped 0.25..4, smoothed over 3 neighbours, global gain puts the loudest slice at -3 dBFS peak)
/// | (6) mip levels 1..3 (half-band decimation, 127-tap Kaiser FIR with about 90 dB stop band, brought back to the full rate) | (7) natural
/// onset hold / end (80 ms + 120 ms, clamped for short regions) | (8) validation (finite data, at least 16 non-silent slices).
/// </summary>
public static class FluxAnalyzer
{
    private const double RegionThresholdDb = -50.0;
    private const double MinRegionSeconds = 0.25;
    private const double MinLoopSeconds = 0.020;
    private const double UnpitchedLoopSeconds = 0.080;
    private const double MaxLoopSeconds = 0.100;
    private const int UnpitchedSearch = 96;      // +-3 ms at 32 kHz: loop-end correlation search (SHORT)
    private const int UnpitchedSearchLong = 320; // +-10 ms (MED / LONG)
    private const double TargetRms = 0.45;          // typical slice loudness: about the RMS of a full-scale wavetable (the sub oscillator)
    private const double PeakCap = 2.0;             // but no slice peak above +6 dBFS (natural sources are peaky; the voice runs in float)
    private const int MinActiveSlices = 16;

    /// <summary>
    /// Analyses <paramref name="mono"/> (mono samples at <paramref name="sampleRate"/>, normally 32 kHz after <c>SampleDsp</c>).
    /// <paramref name="rootMidi"/> overrides the detected root (a stored or user-corrected root); pass null to detect.
    /// Returns false and a message in <paramref name="error"/> when the material is unusable.
    /// </summary>
    public static bool TryBuild(ReadOnlySpan<float> mono, int sampleRate, string id, string name, float? rootMidi,
        out FluxSource? source, out string? error)
    {
        source = null; error = null;
        if (sampleRate < 8000 || sampleRate > 192000) { error = "unsupported sample rate"; return false; }
        for (int i = 0; i < mono.Length; i++)
            if (!float.IsFinite(mono[i])) { error = "the audio contains invalid values"; return false; }

        // ---- 1. region
        if (!FindRegion(mono, sampleRate, out int a, out int b)) { error = "the audio is silent"; return false; }
        if (b - a > (int)(FluxSource.MaxRegionSeconds * sampleRate)) b = a + (int)(FluxSource.MaxRegionSeconds * sampleRate);
        int frames = b - a;
        if (frames < MinRegionSeconds * sampleRate) { error = "the audio is shorter than 0.25 s"; return false; }

        int padded = ((FluxSource.DataOffset + frames + 16) + 7) & ~7;
        var d0 = new float[padded + 8];
        mono.Slice(a, frames).CopyTo(d0.AsSpan(FluxSource.DataOffset));
        int regionStart = FluxSource.DataOffset, regionEnd = FluxSource.DataOffset + frames;

        // ---- 2. pitch
        bool pitched = DetectPitch(d0, regionStart, regionEnd, sampleRate, out double hz);
        double period = pitched ? sampleRate / hz : 0.0;
        float root = rootMidi ?? (pitched ? (float)(69.0 + 12.0 * Math.Log2(hz / 440.0)) : 60f);

        // ---- 3./4. slices and the three loop tables
        int fadeMax = (int)Math.Ceiling(FluxSource.MaxFadeSeconds * sampleRate);
        const int Sets = FluxSource.LoopSets;
        var loopBase = new double[Sets];
        if (pitched)
        {
            int n0 = Math.Max(4, (int)Math.Ceiling(MinLoopSeconds * sampleRate / period));
            while (n0 > 2 && n0 * period > MaxLoopSeconds * sampleRate) n0--;
            loopBase[0] = n0 * period;
            for (int t = 1; t < Sets; t++)
            {
                loopBase[t] = Math.Max(n0, (int)Math.Round(FluxSource.LoopSeconds[t] * sampleRate / period)) * period;
            }
        }
        else
        {
            loopBase[0] = Math.Round(UnpitchedLoopSeconds * sampleRate);
            for (int t = 1; t < Sets; t++)
                loopBase[t] = Math.Max(loopBase[t - 1], Math.Round(FluxSource.LoopSeconds[t] * sampleRate));
        }
        // Only the SHORT loop (plus the longest fade) has to fit behind every slice start; MED / LONG loops of the last slices shrink to
        // what is left of the region (so a long loop never shortens the scan range). Seam search: SHORT keeps the exact whole periods
        // (unpitched: +-3 ms), MED / LONG trim by up to half a period (unpitched: +-10 ms).
        int searchLong = pitched ? (int)Math.Ceiling(period * 0.5) + 1 : UnpitchedSearchLong;
        int needed = (int)Math.Ceiling(loopBase[0]) + fadeMax + (pitched ? 0 : UnpitchedSearch) + 8;
        int usable = frames - needed;
        if (usable < FluxSource.SliceCount) { error = "the audio is too short to be sliced"; return false; }

        var starts = new int[FluxSource.SliceCount + 1];
        int radius = pitched ? Math.Max(1, (int)(period * 0.5)) : Math.Max(1, (int)(0.002 * sampleRate));
        int lastStart = regionEnd - needed;
        for (int i = 0; i < FluxSource.SliceCount; i++)
        {
            int nominal = regionStart + (int)Math.Round(i * (usable / (double)(FluxSource.SliceCount - 1)));
            int s = AlignRising(d0, nominal, radius, regionStart, lastStart);
            if (i > 0 && s <= starts[i - 1]) s = starts[i - 1] + 1;
            if (s > lastStart) s = lastStart;
            starts[i] = s;
        }
        starts[FluxSource.SliceCount] = regionEnd;
        // the last clamps may have collapsed neighbours on very short material: keep the starts non-decreasing and unique if possible
        for (int i = FluxSource.SliceCount - 1; i > 0; i--)
            if (starts[i] <= starts[i - 1] && starts[i - 1] > regionStart) starts[i - 1] = starts[i] - 1;

        var loopTables = new double[Sets][];
        for (int t = 0; t < Sets; t++)
        {
            var loops = loopTables[t] = new double[FluxSource.SliceCount];
            for (int i = 0; i < FluxSource.SliceCount; i++)
            {
                int s = starts[i];
                if (t == 0) loops[i] = pitched ? loopBase[0] : BestLoopLength(d0, s, (int)loopBase[0], UnpitchedSearch, 2, 256);
                else
                {
                    // what is left behind this slice start: the loop, its fade, the seam search reach and the correlation window must fit
                    double room = regionEnd - s - fadeMax - searchLong - 768 - 8;
                    if (pitched)
                    {
                        int n0 = Math.Max(2, (int)Math.Round(loopBase[0] / period));
                        int n = Math.Max(n0, (int)Math.Floor(Math.Min(loopBase[t], room) / period + 1e-9));
                        int w = Math.Clamp((int)(2 * period), 384, 768), r = Math.Max(1, (int)Math.Floor(period * 0.5));
                        loops[i] = BestLoopLength(d0, s, (int)Math.Round(n * period), r, r > 160 ? 2 : 1, w);
                    }
                    else
                    {
                        int nom = (int)Math.Max(loopBase[0], Math.Min(loopBase[t], room));
                        loops[i] = BestLoopLength(d0, s, nom, UnpitchedSearchLong, 2, 512);
                    }
                }
            }
        }

        // ---- 5. gains (one set per loop table: a 400 ms loop of a decaying pluck is quieter than its first 20 ms)
        var gainTables = new float[Sets][];
        int active = 0;
        for (int t = 0; t < Sets; t++)
        {
            gainTables[t] = ComputeGains(d0, starts, loopTables[t], out int act);
            if (t == 0) active = act;
        }
        if (active < MinActiveSlices) { error = "the audio is too quiet or too sparse to be sliced"; return false; }

        // ---- 6. mips, overview
        var mips = new float[FluxSource.MipLevels][];
        mips[0] = d0;
        // band-limit by half-band decimation (cheap, steep), then bring every level back to the full rate: the cubic interpolator
        // of the oscillator only keeps its images below -60 dB when the content sits far below the data's Nyquist frequency
        var dec = d0;
        for (int k = 1; k < FluxSource.MipLevels; k++)
        {
            dec = HalfBand(dec, (padded >> k) + 8);
            var up = dec;
            for (int u = k; u > 0; u--) up = UpsampleHalfBand(up, (padded >> (u - 1)) + 8);
            mips[k] = up;
        }
        var overview = BuildOverview(d0, regionStart, frames);

        double onsetHold = Math.Min(FluxSource.OnsetHoldSeconds * sampleRate, 0.15 * frames);
        double onsetEnd = Math.Min(onsetHold + FluxSource.OnsetFadeSeconds * sampleRate, 0.35 * frames);
        source = new FluxSource(id, name, sampleRate, root, pitched, period, frames, mips, starts, loopTables, gainTables, overview, onsetHold, onsetEnd);
        return true;
    }

    // ------------------------------------------------------------------ region

    private static bool FindRegion(ReadOnlySpan<float> x, int sr, out int a, out int b)
    {
        a = b = 0;
        int win = Math.Max(8, sr / 100);
        double thr = Math.Pow(10.0, RegionThresholdDb / 10.0);      // mean square
        int first = -1, last = -1;
        for (int s = 0; s + win <= x.Length; s += win)
        {
            double e = 0;
            for (int i = 0; i < win; i++) e += (double)x[s + i] * x[s + i];
            if (e / win > thr) { if (first < 0) first = s; last = s + win; }
        }
        if (first < 0) return false;
        a = first; b = last;
        return true;
    }

    // ------------------------------------------------------------------ zero crossings and loops

    /// <summary>Nearest index j to <paramref name="start"/> (within <paramref name="radius"/>) with x[j-1] &lt;= 0 &lt; x[j]; the start itself when none.</summary>
    internal static int AlignRising(float[] x, int start, int radius, int lo, int hi)
    {
        start = Math.Clamp(start, lo + 1, hi);
        for (int k = 0; k <= radius; k++)
        {
            int j = start + k;
            if (j <= hi && x[j - 1] <= 0f && x[j] > 0f) return j;
            if (k == 0) continue;
            j = start - k;
            if (j >= lo + 1 && x[j - 1] <= 0f && x[j] > 0f) return j;
        }
        return start;
    }

    /// <summary>
    /// Loop length within +-<paramref name="radius"/> of <paramref name="nominal"/> (step <paramref name="step"/>) whose end (the tail that is
    /// crossfaded into the head) correlates best with the start over a window of <paramref name="w"/> frames.
    /// </summary>
    private static double BestLoopLength(float[] x, int s, int nominal, int radius, int step, int w)
    {
        double best = double.NegativeInfinity; int bestLen = nominal;
        double eHead = 0;
        for (int q = 0; q < w; q++) eHead += (double)x[s + q] * x[s + q];
        for (int len = nominal - radius; len <= nominal + radius; len += step)
        {
            double c = 0, eTail = 0;
            for (int q = 0; q < w; q++) { float t = x[s + len + q]; c += (double)x[s + q] * t; eTail += (double)t * t; }
            double n = c / Math.Sqrt(eHead * eTail + 1e-18);
            if (n > best) { best = n; bestLen = len; }
        }
        return bestLen;
    }

    // ------------------------------------------------------------------ loudness

    private static float[] ComputeGains(float[] x, int[] starts, double[] loops, out int active)
    {
        int n = FluxSource.SliceCount;
        var rms = new double[n];
        var peak = new double[n];
        var list = new List<double>(n);
        for (int i = 0; i < n; i++)
        {
            int s = starts[i], e = s + Math.Max(1, (int)loops[i]);
            double acc = 0, pk = 0;
            for (int j = s; j < e; j++) { double v = x[j]; acc += v * v; double av = Math.Abs(v); if (av > pk) pk = av; }
            rms[i] = Math.Sqrt(acc / Math.Max(1, e - s));
            peak[i] = pk;
            if (rms[i] > 1e-4) list.Add(rms[i]);
        }
        active = list.Count;
        var g = new double[n];
        if (active == 0) { var z = new float[n]; Array.Fill(z, 1f); return z; }
        list.Sort();
        double target = list[list.Count / 2];
        for (int i = 0; i < n; i++) g[i] = rms[i] > 1e-4 ? Math.Clamp(target / rms[i], 0.25, 4.0) : 1.0;
        var sm = new double[n];
        for (int i = 0; i < n; i++)
            sm[i] = 0.25 * g[Math.Max(0, i - 1)] + 0.5 * g[i] + 0.25 * g[Math.Min(n - 1, i + 1)];
        // loudness, not peak, sets the level: a peak-normalised natural source sat 8-24 dB below the sub oscillator
        double global = TargetRms / target;
        var res = new float[n];
        for (int i = 0; i < n; i++) res[i] = (float)Math.Min(sm[i] * global, PeakCap / Math.Max(peak[i], 1e-9));   // per-slice peak limit
        return res;
    }

    private static float[] BuildOverview(float[] x, int start, int frames)
    {
        var o = new float[FluxSource.OverviewLength];
        for (int i = 0; i < o.Length; i++)
        {
            int s = start + (int)((long)i * frames / o.Length), e = start + (int)((long)(i + 1) * frames / o.Length);
            float pk = 0f;
            for (int j = s; j < Math.Max(e, s + 1) && j < x.Length; j++) pk = Math.Max(pk, Math.Abs(x[j]));
            o[i] = pk;
        }
        return o;
    }

    // ------------------------------------------------------------------ mips (half-band decimation)

    private const int HbPairs = 32;      // odd taps 1, 3 .. 63 on each side of the centre: 127-tap filter, 33 multiplies per output
    private static readonly (double[] Coef, double Centre) Hb = DesignHalfBand();

    private static (double[], double) DesignHalfBand()
    {
        const double beta = 9.0;        // Kaiser: about 90 dB stop band
        const int M = 2 * HbPairs;      // 64: window half length
        var h = new double[HbPairs];
        double sum = 0.5;               // centre tap before normalisation
        for (int p = 0; p < HbPairs; p++)
        {
            int m = 2 * p + 1;
            double sinc = Math.Sin(Math.PI * m / 2.0) / (Math.PI * m / 2.0);
            double r = (double)m / M;
            double w = BesselI0(beta * Math.Sqrt(Math.Max(0.0, 1.0 - r * r))) / BesselI0(beta);
            h[p] = 0.5 * sinc * w;
            sum += 2.0 * h[p];
        }
        for (int p = 0; p < HbPairs; p++) h[p] /= sum;       // unity DC gain
        return (h, 0.5 / sum);
    }

    private static double BesselI0(double x)
    {
        double sum = 1.0, term = 1.0, q = x * x * 0.25;
        for (int k = 1; k < 60; k++) { term *= q / ((double)k * k); sum += term; if (term < 1e-14 * sum) break; }
        return sum;
    }

    private static float[] HalfBand(float[] input, int outLength)
    {
        var o = new float[outLength];
        double centre = Hb.Centre;
        var coef = Hb.Coef;
        int n = input.Length;
        for (int j = 0; j < outLength - 8; j++)
        {
            int i = 2 * j;
            if (i >= n) break;
            double acc = centre * input[i];
            for (int p = 0; p < HbPairs; p++)
            {
                int m = 2 * p + 1;
                double v = 0;
                if (i - m >= 0) v += input[i - m];
                if (i + m < n) v += input[i + m];
                acc += coef[p] * v;
            }
            o[j] = (float)acc;
        }
        return o;
    }

    /// <summary>x2 interpolation with the same half-band filter (zero stuffing, unity passband gain).</summary>
    private static float[] UpsampleHalfBand(float[] input, int outLength)
    {
        var o = new float[outLength];
        double centre2 = 2.0 * Hb.Centre;
        var coef = Hb.Coef;
        int n = input.Length;
        for (int j = 0; j < outLength - 8; j++)
        {
            if ((j & 1) == 0) { int i = j >> 1; o[j] = i < n ? (float)(centre2 * input[i]) : 0f; continue; }
            double acc = 0;
            for (int p = 0; p < HbPairs; p++)
            {
                int m = 2 * p + 1;
                int lo = (j - m) >> 1, hi = (j + m) >> 1;
                double v = 0;
                if (lo >= 0 && lo < n) v += input[lo];
                if (hi >= 0 && hi < n) v += input[hi];
                acc += coef[p] * v;
            }
            o[j] = (float)(2.0 * acc);
        }
        return o;
    }

    // ------------------------------------------------------------------ pitch (YIN)

    private const int YinWindow = 1024, YinFrame = 2048;

    /// <summary>
    /// YIN on the loudest second of the region: per-frame lag from the cumulative-mean-normalised difference function (threshold
    /// 0.15), refined to a fraction of a sample by minimising the difference function at fractional lags (Hermite-interpolated);
    /// the median of the voiced frames is the pitch. Unpitched (false) when fewer than 60 % of the audible frames agree within
    /// 100 cents of the median.
    /// </summary>
    internal static bool DetectPitch(float[] x, int start, int end, int sr, out double hz)
    {
        hz = 0;
        int len = end - start;
        if (len < YinFrame + 8) return false;
        int tauMin = Math.Max(2, sr / 2000), tauMax = Math.Min(sr / 40, YinFrame - YinWindow - 8);
        if (tauMax <= tauMin + 2) return false;

        // loudest second (energy via prefix sums)
        int span = Math.Min(len, sr);
        var cs = new double[len + 1];
        for (int i = 0; i < len; i++) cs[i + 1] = cs[i] + (double)x[start + i] * x[start + i];
        int bestStart = 0; double bestE = -1;
        for (int s = 0; s + span <= len; s += Math.Max(1, sr / 4))
        {
            double e = cs[s + span] - cs[s];
            if (e > bestE) { bestE = e; bestStart = s; }
        }

        double silentMs = Math.Pow(10.0, (RegionThresholdDb + 6.0) / 10.0);
        var pitches = new List<double>();
        int audible = 0;
        var d = new double[tauMax + 2];
        var dp = new double[tauMax + 2];
        for (int f = bestStart; f + YinFrame <= bestStart + span && f + YinFrame <= len; f += YinWindow)
        {
            if ((cs[f + YinFrame] - cs[f]) / YinFrame < silentMs) continue;
            audible++;
            int fs0 = start + f;
            // difference function
            for (int tau = 1; tau <= tauMax; tau++)
            {
                double acc = 0;
                for (int j = 0; j < YinWindow; j++) { double v = (double)x[fs0 + j] - x[fs0 + j + tau]; acc += v * v; }
                d[tau] = acc;
            }
            double run = 0; dp[0] = 1.0;
            for (int tau = 1; tau <= tauMax; tau++) { run += d[tau]; dp[tau] = run > 1e-30 ? d[tau] * tau / run : 1.0; }
            int found = -1;
            for (int tau = tauMin; tau < tauMax; tau++)
            {
                if (dp[tau] < 0.15)
                {
                    while (tau + 1 < tauMax && dp[tau + 1] < dp[tau]) tau++;
                    found = tau; break;
                }
            }
            if (found < 0)
            {
                int am = tauMin; for (int tau = tauMin; tau < tauMax; tau++) if (dp[tau] < dp[am]) am = tau;
                if (dp[am] < 0.25) found = am;
            }
            if (found < 0) continue;
            double lag = RefineLag(x, fs0, Math.Max(1.0, found - 1.0), found + 1.0);
            pitches.Add(sr / lag);
        }
        if (audible == 0 || pitches.Count == 0) return false;
        pitches.Sort();
        double med = pitches[pitches.Count / 2];
        int agree = 0; var good = new List<double>();
        foreach (double p in pitches)
            if (Math.Abs(1200.0 * Math.Log2(p / med)) < 100.0) { agree++; good.Add(p); }
        if (agree < 0.6 * audible || audible < 2) return false;
        good.Sort();
        hz = good[good.Count / 2];
        return true;
    }

    /// <summary>Minimum of the fractional-lag difference function in [lo, hi] (golden-section search).</summary>
    private static double RefineLag(float[] x, int f0, double lo, double hi)
    {
        const double gr = 0.6180339887498949;
        double c = hi - gr * (hi - lo), dd = lo + gr * (hi - lo);
        double fc = FracDiff(x, f0, c), fd = FracDiff(x, f0, dd);
        for (int it = 0; it < 30; it++)
        {
            if (fc < fd) { hi = dd; dd = c; fd = fc; c = hi - gr * (hi - lo); fc = FracDiff(x, f0, c); }
            else { lo = c; c = dd; fc = fd; dd = lo + gr * (hi - lo); fd = FracDiff(x, f0, dd); }
        }
        return 0.5 * (lo + hi);
    }

    private static double FracDiff(float[] x, int f0, double tau)
    {
        int it = (int)tau; double fr = tau - it;
        double acc = 0;
        for (int j = 0; j < YinWindow; j += 2)
        {
            int k = f0 + j + it;
            double y = Hermite4.Interpolate((double)x[k - 1], x[k], x[k + 1], x[k + 2], fr);
            double v = x[f0 + j] - y;
            acc += v * v;
        }
        return acc;
    }
}
