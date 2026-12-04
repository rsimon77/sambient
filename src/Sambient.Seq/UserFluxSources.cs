using Sambient.Dsp;
using Sambient.Dsp.Flux;
using Sambient.Dsp.Noise;

namespace Sambient.Seq;

/// <summary>
/// A FLUXY user source as stored in a project (slot U1..U8): the already prepared audio (mono, 32 kHz, at most 8 s, 16-bit) plus the
/// root note the oscillator plays it at. The slice tables and mips are NOT stored: <see cref="FluxAnalyzer"/> is deterministic, so
/// the same PCM and root give the same source when the project is opened again. Immutable.
/// </summary>
public sealed class UserFluxSource
{
    public UserFluxSource(string name, float rootMidi, int sampleRate, short[] pcm)
    {
        Name = SampleNames.Normalize(name);
        RootMidi = Math.Clamp(rootMidi, 0f, 127f);
        SampleRate = sampleRate;
        Pcm = pcm;
    }

    /// <summary>Display name (4..8 characters, same rules as NOISE sample names).</summary>
    public string Name { get; }
    /// <summary>MIDI pitch (fractional) at which the data plays back unchanged.</summary>
    public float RootMidi { get; }
    public int SampleRate { get; }
    /// <summary>Mono 16-bit samples (shared between copies, never modified).</summary>
    public short[] Pcm { get; }
    public int Frames => Pcm.Length;

    /// <summary>A copy with another root note.</summary>
    public UserFluxSource WithRoot(float rootMidi) => new(Name, rootMidi, SampleRate, Pcm);

    public float[] ToFloat()
    {
        var f = new float[Pcm.Length];
        for (int i = 0; i < f.Length; i++) f[i] = Pcm[i] * (1f / 32768f);
        return f;
    }
}

/// <summary>Outcome of preparing / analysing a FLUXY user source: the stored form and the built source, or a Hungarian error text.</summary>
public sealed record FluxImportResult(UserFluxSource? Stored, FluxSource? Source, string? Error)
{
    public bool Ok => Source != null && Stored != null;
}

/// <summary>
/// The user side of FLUXY: turns WAV files into user sources and keeps the <see cref="FluxBank"/> user slots and the
/// <see cref="Project"/>'s stored copies in step. The work (decode, mono mix, resample, analysis) runs on the
/// <see cref="BackgroundBuilder"/> thread, never on the UI or the audio thread; the finished immutable source is published to the
/// bank with one reference exchange. All user-facing error texts are Hungarian.
/// </summary>
public sealed class FluxUserLibrary
{
    /// <summary>Longest part of a file that is used (the analyzer region limit).</summary>
    public const int MaxSeconds = (int)FluxSource.MaxRegionSeconds;
    /// <summary>Default root of an unpitched user file (C4).</summary>
    public const float DefaultRoot = 60f;

    private readonly FluxBank _bank;
    private Project? _project;
    private int _generation;

    public FluxUserLibrary(FluxBank bank) { _bank = bank; }

    public Project? Project => _project;

    /// <summary>
    /// Makes <paramref name="project"/> the current project: its user sources are analysed and published, user slots it does not have
    /// are cleared. The returned task completes when every slot is published (the app does not wait for it).
    /// </summary>
    public Task Bind(Project? project)
    {
        _project = project;
        int gen = Interlocked.Increment(ref _generation);
        var tasks = new List<Task>();
        for (int slot = 1; slot <= FluxBank.UserSlots; slot++)
        {
            int s = slot;
            var u = project?.GetUserFlux(slot);
            if (u == null) { if (_bank.Get(FluxBank.FactoryCount + s) != null) _bank.SetUser(s, null); continue; }
            tasks.Add(BackgroundBuilder.Run(() =>
            {
                if (gen != Volatile.Read(ref _generation)) return;          // another project was bound meanwhile
                var r = Analyse(s, u, detectRoot: false);
                if (gen == Volatile.Read(ref _generation)) _bank.SetUser(s, r.Source);   // a failed analysis leaves the slot empty
            }));
        }
        return Task.WhenAll(tasks);
    }

    /// <summary>
    /// Reads, prepares and analyses a WAV file for user slot <paramref name="slot"/> (1..8), then publishes it and stores it in the
    /// project. Everything heavy runs on the background builder. <paramref name="root"/> null = detected root (60 when unpitched).
    /// On failure nothing changes and <see cref="FluxImportResult.Error"/> says why (Hungarian).
    /// </summary>
    public Task<FluxImportResult> ImportWavAsync(int slot, string path, float? root = null)
    {
        var tcs = new TaskCompletionSource<FluxImportResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var proj = _project;
        if (slot < 1 || slot > FluxBank.UserSlots) { tcs.SetResult(new(null, null, "Érvénytelen forrás-hely.")); return tcs.Task; }
        BackgroundBuilder.Run(() =>
        {
            try
            {
                var prep = Prepare(path, out string? err);
                if (prep == null) { tcs.SetResult(new(null, null, err)); return; }
                string name = SampleNames.Normalize(Path.GetFileNameWithoutExtension(path));
                var r = Analyse(slot, new UserFluxSource(name, root ?? DefaultRoot, SampleDsp.TargetRate, prep), detectRoot: root == null);
                if (r.Ok) Commit(proj, slot, r);
                tcs.SetResult(r);
            }
            catch (Exception ex) { tcs.SetResult(new(null, null, "A fájl feldolgozása nem sikerült: " + ex.Message)); }
        });
        return tcs.Task;
    }

    /// <summary>Re-analyses a slot with another root note (the audio is unchanged). Returns an error text or null.</summary>
    public Task<string?> SetRootAsync(int slot, float root)
    {
        var tcs = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var proj = _project;
        var cur = proj?.GetUserFlux(slot);
        if (cur == null) { tcs.SetResult("Ez a hely üres."); return tcs.Task; }
        BackgroundBuilder.Run(() =>
        {
            try
            {
                var r = Analyse(slot, cur.WithRoot(root), detectRoot: false);
                if (r.Ok) Commit(proj, slot, r);
                tcs.SetResult(r.Error);
            }
            catch (Exception ex) { tcs.SetResult(ex.Message); }
        });
        return tcs.Task;
    }

    /// <summary>Empties a user slot (bank and project).</summary>
    public void Clear(int slot)
    {
        if (slot < 1 || slot > FluxBank.UserSlots) return;
        _project?.SetUserFlux(slot, null);
        _bank.SetUser(slot, null);
    }

    /// <summary>Stores the result in the project it was made for and publishes it; dropped when another project was bound meanwhile.</summary>
    private void Commit(Project? proj, int slot, FluxImportResult r)
    {
        if (!ReferenceEquals(proj, _project)) return;
        proj?.SetUserFlux(slot, r.Stored);
        _bank.SetUser(slot, r.Source);
    }

    /// <summary>Analyses a stored source. With <paramref name="detectRoot"/> the detected root replaces the stored one.</summary>
    internal static FluxImportResult Analyse(int slot, UserFluxSource u, bool detectRoot)
    {
        string id = "U:" + slot;
        if (!FluxAnalyzer.TryBuild(u.ToFloat(), u.SampleRate, id, u.Name, detectRoot ? null : u.RootMidi, out var src, out var error) || src == null)
            return new FluxImportResult(null, null, Translate(error));
        var stored = detectRoot ? u.WithRoot(src.Pitched ? src.RootMidi : DefaultRoot) : u;
        return new FluxImportResult(stored, src, null);
    }

    /// <summary>Decodes the file and prepares the audio: mono mix, first 8 s, resample to 32 kHz, 16-bit. Null and an error on failure.</summary>
    public static short[]? Prepare(string path, out string? error)
    {
        error = null;
        var r = WavFile.Read(path);
        if (r.Data == null) { error = "A fájl nem olvasható WAV-fájlként: " + (r.Error ?? "ismeretlen hiba"); return null; }
        var d = r.Data;
        int n = (int)Math.Min(d.Frames, (long)d.SampleRate * MaxSeconds);
        var mono = new float[n];
        for (int i = 0; i < n; i++)
        {
            float v = d.IsMono ? d.Left[i] : 0.5f * (d.Left[i] + d.Right[i]);
            mono[i] = float.IsFinite(v) ? Math.Clamp(v, -1f, 1f) : 0f;
        }
        float[] x = d.SampleRate == SampleDsp.TargetRate ? mono : SampleDsp.Resample(mono, d.SampleRate, SampleDsp.TargetRate);
        if (x.Length > SampleDsp.TargetRate * MaxSeconds) x = x.AsSpan(0, SampleDsp.TargetRate * MaxSeconds).ToArray();
        if (x.Length < SampleDsp.TargetRate / 4) { error = "A fájl túl rövid: legalább 0,25 másodperc hangra van szükség."; return null; }
        var pcm = new short[x.Length];
        for (int i = 0; i < pcm.Length; i++) pcm[i] = WavFile.ToPcm16(x[i]);
        return pcm;
    }

    /// <summary>Hungarian text for an analyzer error.</summary>
    private static string Translate(string? e) => e switch
    {
        null => "Az elemzés nem sikerült.",
        "the audio is silent" => "A fájl néma (vagy majdnem néma): nincs mit lejátszani.",
        "the audio is shorter than 0.25 s" => "A fájl hangos része rövidebb 0,25 másodpercnél.",
        "the audio is too short to be sliced" => "A fájl túl rövid a szeleteléshez: legalább kb. 0,5 másodpercnyi hang kell.",
        "the audio is too quiet or too sparse to be sliced" => "A fájl túl halk vagy túl ritkás: nem vágható szeletekre.",
        "the audio contains invalid values" => "A fájl érvénytelen értékeket tartalmaz.",
        "unsupported sample rate" => "Nem támogatott mintavételi frekvencia.",
        _ => "Az elemzés nem sikerült: " + e,
    };
}
