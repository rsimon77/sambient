namespace Sambient.Dsp.Noise;

/// <summary>An immutable stereo sample for the NOISE layer (default: 8 s, 32 kHz, seamless loop).</summary>
public sealed class NoiseSample
{
    public NoiseSample(string name, int sampleRate, float[] left, float[] right)
    {
        Name = name; SampleRate = sampleRate; Left = left; Right = right;
    }
    public string Name { get; }
    public int SampleRate { get; }
    public float[] Left { get; }
    public float[] Right { get; }
    public int Length => Left.Length;
}

/// <summary>
/// 8 sample slots (1..8). Slots are built lazily on a background thread from <see cref="NoiseTextures"/> (the factory textures);
/// <see cref="Get"/> is lock-free and allocation-free. Built samples are published with Volatile.Write.
///
/// A slot can be overridden by a USER sample (recorded, imported from WAV, or loaded from a project): <see cref="Set"/>,
/// <see cref="IsUser"/>, <see cref="Rename"/>; <see cref="RevertToFactory"/> brings the procedural texture back.
/// <see cref="SlotChanged"/> fires (on the calling / worker thread) after every Set / Rename / Revert so a project can follow along.
/// </summary>
public sealed class NoiseBank
{
    public const int SlotCount = 8;
    public static readonly string[] DefaultNames = { "RAIN", "FIRE", "RMBL", "FRST", "SEA", "WIND", "WODS", "FLUT" };

    private readonly NoiseSample?[] _samples = new NoiseSample?[SlotCount + 1];
    private readonly NoiseSample?[] _factory = new NoiseSample?[SlotCount + 1];
    private readonly bool[] _user = new bool[SlotCount + 1];
    private readonly Task?[] _tasks = new Task?[SlotCount + 1];
    private readonly object _lock = new();

    /// <summary>Raised after a slot's content or name changed (user sample set, renamed, reverted). Not raised when a factory texture finishes building.</summary>
    public event Action<int>? SlotChanged;

    private static bool Valid(int slot) => slot >= 1 && slot <= SlotCount;

    /// <summary>Starts building the slot if needed (non-RT). Returns the same task on repeated calls.</summary>
    public Task EnsureBuiltAsync(int slot)
    {
        if (!Valid(slot)) return Task.CompletedTask;
        lock (_lock)
        {
            return _tasks[slot] ??= BackgroundBuilder.Run(() =>
            {
                var s = NoiseTextures.Generate(slot);
                lock (_lock) _factory[slot] = s;
                // A user sample set while building wins.
                Interlocked.CompareExchange(ref _samples[slot], s, null);
            });
        }
    }

    public bool IsReady(int slot) => Valid(slot) && Volatile.Read(ref _samples[slot]) != null;

    /// <summary>Audio-thread safe. Null while not built.</summary>
    public NoiseSample? Get(int slot) => Valid(slot) ? Volatile.Read(ref _samples[slot]) : null;

    /// <summary>True when the slot holds a user sample (recorded / imported / loaded from a project) instead of its factory texture.</summary>
    public bool IsUser(int slot) { if (!Valid(slot)) return false; lock (_lock) return _user[slot]; }

    /// <summary>Display name of the slot: the sample's name, or the factory default while it is still being built.</summary>
    public string GetName(int slot) => !Valid(slot) ? "" : Get(slot)?.Name ?? DefaultNames[slot - 1];

    /// <summary>Replaces a slot with a user sample (non-RT); publication is atomic. Raises <see cref="SlotChanged"/>.</summary>
    public void Set(int slot, NoiseSample sample) => Set(slot, sample, user: true);

    /// <summary>Replaces a slot; <paramref name="user"/> false stores it as the slot's factory content (no user override).</summary>
    public void Set(int slot, NoiseSample sample, bool user)
    {
        if (!Valid(slot)) return;
        ArgumentNullException.ThrowIfNull(sample);
        lock (_lock) { _tasks[slot] = Task.CompletedTask; _user[slot] = user; }
        Volatile.Write(ref _samples[slot], sample);
        SlotChanged?.Invoke(slot);
    }

    /// <summary>Renames a slot's sample (the audio arrays are shared, not copied). Returns the normalised name, or null for an invalid / unbuilt slot.</summary>
    public string? Rename(int slot, string name)
    {
        var cur = Get(slot);
        if (cur == null) return null;
        string n = SampleNames.Normalize(name);
        if (n == cur.Name) return n;
        var renamed = new NoiseSample(n, cur.SampleRate, cur.Left, cur.Right);
        // a renamed factory texture counts as a user override: the new name is part of the project
        Set(slot, renamed, user: true);
        return n;
    }

    /// <summary>
    /// Puts the procedural factory texture back into the slot (non-RT; the texture is generated on the builder thread when it was never
    /// needed before). The task completes when the slot has been restored. Raises <see cref="SlotChanged"/>.
    /// </summary>
    public Task RevertToFactory(int slot)
    {
        if (!Valid(slot)) return Task.CompletedTask;
        NoiseSample? f;
        lock (_lock) f = _factory[slot];
        if (f != null) { Set(slot, f, user: false); return Task.CompletedTask; }
        return BackgroundBuilder.Run(() =>
        {
            var s = NoiseTextures.Generate(slot);
            lock (_lock) _factory[slot] ??= s;
            Set(slot, s, user: false);
        });
    }
}

public enum SamplePlayMode { Loop, OneShot }

/// <summary>
/// Stereo sample voice for the NOISE layer. Cubic (Hermite) interpolation, allocation-free.
/// Mutable struct: keep as a field/array element.
/// </summary>
public struct SamplePlayer
{
    private const int FadeInSamples = 96;     // ~2 ms at 48 kHz (output samples)
    private const double FadeOutSource = 64;  // one-shot fade-out length in source samples

    private float[]? _l, _r;
    private int _len;
    private double _pos;
    private double _rate;
    private SamplePlayMode _mode;
    private bool _playing;
    private int _fade;

    public void SetSample(NoiseSample? sample)
    {
        if (sample == null || sample.Length < 2) { _l = null; _r = null; _len = 0; _playing = false; return; }
        _l = sample.Left; _r = sample.Right; _len = Math.Min(sample.Left.Length, sample.Right.Length);
        _playing = false;
    }

    public void SetMode(SamplePlayMode mode) => _mode = mode;

    /// <summary>Playback ratio relative to the sample's ORIGINAL pitch, already including sample-rate conversion
    /// (sample.SampleRate / outputRate) × 2^(semitones/12). Can change every sample (pitch modulation).</summary>
    public void SetRate(double ratio) => _rate = ratio;

    /// <summary>(Re)starts from position 0 with a ~2 ms fade-in (both modes; deterministic).</summary>
    public void Start()
    {
        _pos = 0; _fade = 0;
        _playing = _l != null;
    }

    public readonly bool IsPlaying => _playing;

    public void Next(out float left, out float right)
    {
        if (!_playing || _l == null || _r == null) { left = 0; right = 0; return; }

        double pos = _pos;
        int i = (int)pos;
        float x = (float)(pos - i);
        float l, r;
        if (_mode == SamplePlayMode.Loop)
        {
            int n = _len;
            int i0 = i, im1 = i - 1, i1 = i + 1, i2 = i + 2;
            if (im1 < 0) im1 += n;
            if (i1 >= n) i1 -= n;
            if (i2 >= n) i2 -= n;
            l = Hermite(_l[im1], _l[i0], _l[i1], _l[i2], x);
            r = Hermite(_r[im1], _r[i0], _r[i1], _r[i2], x);
        }
        else
        {
            int last = _len - 1;
            int im1 = i - 1 < 0 ? 0 : i - 1;
            int i1 = i + 1 > last ? last : i + 1;
            int i2 = i + 2 > last ? last : i + 2;
            l = Hermite(_l[im1], _l[i], _l[i1], _l[i2], x);
            r = Hermite(_r[im1], _r[i], _r[i1], _r[i2], x);
            double remaining = last - pos;
            if (remaining < FadeOutSource)
            {
                float g = (float)(remaining / FadeOutSource);
                g = g * g * (3f - 2f * g);
                l *= g; r *= g;
            }
        }

        if (_fade < FadeInSamples)
        {
            float g = (float)_fade / FadeInSamples;
            g = g * g * (3f - 2f * g);
            l *= g; r *= g;
            _fade++;
        }
        left = l; right = r;

        pos += _rate;
        if (_mode == SamplePlayMode.Loop)
        {
            double len = _len;
            if (pos >= len) { pos -= len; if (pos >= len) pos %= len; }
            else if (pos < 0) { pos += len; if (pos < 0) pos = ((pos % len) + len) % len; }
        }
        else if (pos >= _len - 1 || pos < 0)
        {
            _playing = false;
        }
        _pos = pos;
    }

    private static float Hermite(float ym1, float y0, float y1, float y2, float x)
    {
        float c1 = 0.5f * (y1 - ym1);
        float c2 = ym1 - 2.5f * y0 + 2f * y1 - 0.5f * y2;
        float c3 = 0.5f * (y2 - ym1) + 1.5f * (y0 - y1);
        return ((c3 * x + c2) * x + c1) * x + y0;
    }
}
