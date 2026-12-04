namespace Sambient.Dsp.Flux;

/// <summary>
/// The FLUXY source bank: 20 slots, 1-based like <c>ParamId.FluxSource</c>. Slots 1..12 are the factory sources (loaded from the
/// embedded <c>factory.bin</c>, see <see cref="FluxPackFormat"/>), slots 13..20 are the user slots U1..U8 (empty until stage 3 fills
/// them through <see cref="SetUser"/>).
///
/// Threading. <see cref="Get"/> is called on the audio thread: it is one bounds check and one <c>Volatile.Read</c> (wait-free,
/// allocation free). Decoding and analysis run on <see cref="BackgroundBuilder"/> (one work item per source, so wavetable builds
/// interleave); each finished immutable <see cref="FluxSource"/> is published with a reference exchange. Until a slot is published
/// <see cref="Get"/> returns null and the layer plays its sub oscillator alone.
/// </summary>
public sealed class FluxBank : IFluxSourceProvider
{
    /// <summary>Factory slots (1..12).</summary>
    public const int FactoryCount = 12;
    /// <summary>User slots U1..U8 (13..20).</summary>
    public const int UserSlots = 8;
    /// <summary>All slots.</summary>
    public const int SlotCount = FactoryCount + UserSlots;

    /// <summary>
    /// Stable ids of the factory sources in slot order. The slot number is what projects and presets store (<c>ParamId.FluxSource</c>),
    /// so this order is FROZEN: new sources may only be appended in a later bank version, never inserted or reordered
    /// (a test pins the list). The pack file itself is matched by id, so its internal order does not matter.
    /// </summary>
    public static readonly IReadOnlyList<string> FactoryIds =
    [
        "F:BOW1", "F:BOW2", "F:PLUCK", "F:HARP", "F:BREATH", "F:REED",
        "F:BELL", "F:GLASS", "F:CHOIR", "F:VOWEL", "F:TINE", "F:DUST",
    ];

    /// <summary>Name of the embedded resource that holds the factory pack.</summary>
    public const string ResourceName = "Sambient.Dsp.Flux.factory.bin";

    private readonly FluxSource?[] _slots = new FluxSource?[SlotCount];
    private readonly string?[] _errors = new string?[SlotCount];
    private int _factoryLoaded;

    /// <summary>Raised (on the thread that published) after a slot received a new source or was cleared; argument = 1-based slot.</summary>
    public event Action<int>? SlotChanged;

    /// <summary>Id of factory slot <paramref name="index"/> (1..12), else null.</summary>
    public static string? IdOf(int index) => index >= 1 && index <= FactoryCount ? FactoryIds[index - 1] : null;

    /// <summary>Slot (1..12) of a factory id, or 0 when the id is unknown (a newer project in an older app).</summary>
    public static int IndexOf(string? id)
    {
        for (int i = 0; i < FactoryIds.Count; i++) if (FactoryIds[i] == id) return i + 1;
        return 0;
    }

    /// <summary>
    /// Stable id of any slot 1..20 as stored in project files: <c>F:BOW1</c> for factory slots, <c>U:1</c>..<c>U:8</c> for user slots
    /// (the same id the analysed <see cref="FluxSource.Id"/> carries). Null outside 1..20.
    /// </summary>
    public static string? SlotId(int index)
        => index >= 1 && index <= FactoryCount ? FactoryIds[index - 1]
         : index > FactoryCount && index <= SlotCount ? "U:" + (index - FactoryCount).ToString(System.Globalization.CultureInfo.InvariantCulture) : null;

    /// <summary>Slot 1..20 of a stored id (<c>F:...</c> or <c>U:1</c>..<c>U:8</c>), or 0 when the id is unknown (a newer project in an older app).</summary>
    public static int SlotOfId(string? id)
    {
        if (id == null) return 0;
        if (id.StartsWith("U:", StringComparison.Ordinal))
            return int.TryParse(id.AsSpan(2), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int u) && u >= 1 && u <= UserSlots
                ? FactoryCount + u : 0;
        return IndexOf(id);
    }

    /// <inheritdoc />
    public FluxSource? Get(int index) => (uint)(index - 1) < (uint)SlotCount ? Volatile.Read(ref _slots[index - 1]) : null;

    /// <summary>True when the slot holds a built source.</summary>
    public bool IsReady(int index) => Get(index) != null;

    /// <summary>Number of factory sources published so far.</summary>
    public int FactoryReady => Volatile.Read(ref _factoryLoaded);

    /// <summary>Why a slot could not be built (null when fine or not tried yet).</summary>
    public string? ErrorOf(int index) => (uint)(index - 1) < (uint)SlotCount ? Volatile.Read(ref _errors[index - 1]) : null;

    /// <summary>Publishes (or with null clears) user slot <paramref name="slot"/> (1..8). Any thread. Stage 3 calls this after analysing a user WAV.</summary>
    public void SetUser(int slot, FluxSource? source)
    {
        if (slot < 1 || slot > UserSlots) throw new ArgumentOutOfRangeException(nameof(slot));
        Publish(FactoryCount + slot, source);
    }

    private void Publish(int index, FluxSource? source)
    {
        Interlocked.Exchange(ref _slots[index - 1], source);
        SlotChanged?.Invoke(index);
    }

    /// <summary>
    /// Starts loading the factory pack on the background builder (<paramref name="pack"/>, else the embedded resource, else a loose
    /// file next to the app) and returns a task that completes when every source is published or has failed. Call once per bank.
    /// </summary>
    public Task LoadFactoryAsync(Stream? pack = null)
    {
        byte[]? bytes;
        try { bytes = pack != null ? ReadAll(pack) : ReadEmbedded() ?? ReadLooseFile(); }
        catch (Exception ex) { Fail(ex.Message); return Task.CompletedTask; }
        if (bytes == null) { Fail("factory pack not found"); return Task.CompletedTask; }
        var entries = FluxPackFormat.Read(bytes, out string? err);
        if (entries == null) { Fail(err); return Task.CompletedTask; }

        var tasks = new List<Task>();
        for (int slot = 1; slot <= FactoryCount; slot++)
        {
            int index = slot;
            var entry = entries.FirstOrDefault(e => e.Id == FactoryIds[index - 1]);
            if (entry == null) { Volatile.Write(ref _errors[index - 1], "missing in the factory pack"); continue; }
            tasks.Add(BackgroundBuilder.Run(() => BuildFactory(index, entry)));
        }
        return Task.WhenAll(tasks);
    }

    private void Fail(string? message)
    {
        for (int i = 1; i <= FactoryCount; i++) Volatile.Write(ref _errors[i - 1], message);
    }

    private void BuildFactory(int index, FluxPackEntry e)
    {
        if (!FluxAnalyzer.TryBuild(FluxPackFormat.ToFloat(e.Pcm), e.SampleRate, e.Id, e.Name, e.RootMidi, out var src, out var error) || src == null)
        {
            Volatile.Write(ref _errors[index - 1], error ?? "analysis failed");
            return;
        }
        Publish(index, src);
        Interlocked.Increment(ref _factoryLoaded);
    }

    private static byte[] ReadAll(Stream s)
    {
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        return ms.ToArray();
    }

    private static byte[]? ReadEmbedded()
    {
        using var s = typeof(FluxBank).Assembly.GetManifestResourceStream(ResourceName);
        return s == null ? null : ReadAll(s);
    }

    /// <summary>Fallback layout (design section 6): <c>Contents/Resources/flux/factory.bin</c> beside <c>Contents/MacOS</c>, or <c>flux/factory.bin</c> beside the binaries.</summary>
    private static byte[]? ReadLooseFile()
    {
        string b = AppContext.BaseDirectory;
        foreach (string p in new[] { Path.Combine(b, "..", "Resources", "flux", "factory.bin"), Path.Combine(b, "flux", "factory.bin") })
            if (File.Exists(p)) return File.ReadAllBytes(p);
        return null;
    }
}
