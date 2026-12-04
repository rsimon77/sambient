namespace Sambient.Seq;

/// <summary>
/// A Sambient project: the FULL SET of what a user composes - all 128 Pattern Palettes (8 banks x 16), the song chains and the
/// project-level settings. It lives in memory (the <see cref="PatternBank"/> reads and writes its slots) and is stored as one
/// <c>.sambient</c> file by <see cref="ProjectFile"/>. Banks 1-4 start as copies of the factory presets, banks 5-8 as INIT.
///
/// DIRTY. <see cref="IsDirty"/> becomes true on every change that a file save would persist (palette written into a slot,
/// revert / init of a slot, chain or settings edits, rename) and is cleared only by a successful save (or by loading).
/// <see cref="Changed"/> fires on every dirty / name / structure change. Thread-safe.
/// </summary>
public sealed class Project
{
    public const int SlotCount = PatternBank.Banks * PatternBank.SlotsPerBank;
    public const int MaxNameLength = 64;

    private readonly object _gate = new();
    private readonly PatternPalette?[] _slots = new PatternPalette?[SlotCount];   // null = pristine default (factory preset / INIT)
    private readonly ulong[] _fp = new ulong[SlotCount];                          // fingerprint of the non-null slots
    private readonly UserSample?[] _userSamples = new UserSample?[Sambient.Dsp.Noise.NoiseBank.SlotCount + 1];   // index = slot 1..8; null = factory texture
    private readonly UserFluxSource?[] _userFlux = new UserFluxSource?[Sambient.Dsp.Flux.FluxBank.UserSlots + 1];   // index = FLUXY user slot 1..8
    private readonly List<SongChain> _chains = new() { new SongChain() };
    private string _name = "Untitled";
    private ProjectSettings _settings = new();
    private volatile bool _dirty;

    // factory defaults (fingerprint + name per slot): computed once per process
    private static readonly Lazy<(ulong[] Fp, string[] Names)> Defaults = new(() =>
    {
        var fp = new ulong[SlotCount]; var names = new string[SlotCount];
        for (int i = 0; i < SlotCount; i++)
        {
            var p = DefaultPalette(i / PatternBank.SlotsPerBank, i % PatternBank.SlotsPerBank);
            fp[i] = PatternFingerprint.Of(p); names[i] = p.Name;
        }
        return (fp, names);
    });

    public event Action? Changed;

    public string? FilePath { get; set; }
    public DateTimeOffset Created { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset Modified { get; set; } = DateTimeOffset.UtcNow;
    /// <summary>Format version of the file this project was loaded from (informational).</summary>
    public int LoadedFormatVersion { get; internal set; } = ProjectFile.Version;
    /// <summary>
    /// Raw JSON of the parts of the file's "samples" section that this version does not understand (entries other than the user
    /// samples "S1".."S8"), kept verbatim across load/save so a newer file does not lose them; null/empty when there are none.
    /// The user samples themselves are in <see cref="GetUserSample"/>. See <see cref="ProjectFile"/>.
    /// </summary>
    public string? SamplesJson { get; set; }

    public bool IsDirty => _dirty;

    private Project() { }

    /// <summary>A new project: factory presets in banks 1-4, INIT in banks 5-8, one empty "Song" chain, default settings. Not dirty.</summary>
    public static Project CreateNew(string name = "Untitled", ProjectSettings? settings = null)
    {
        var p = new Project { _name = NormalizeName(name), _settings = (settings ?? new ProjectSettings()).Normalized() };
        return p;
    }

    public static string NormalizeName(string? name)
    {
        name = (name ?? "").Trim();
        foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, ' ');
        name = name.Trim();
        if (name.Length == 0) name = "Untitled";
        return name.Length > MaxNameLength ? name[..MaxNameLength].TrimEnd() : name;
    }

    /// <summary>The factory default of a slot: the factory preset (banks 1-4) or INIT.</summary>
    public static PatternPalette DefaultPalette(int bank, int slot) => FactoryPresets.Get(bank, slot) ?? new PatternPalette("INIT");

    // ------------------------------------------------------------ dirty

    private void Raise() => Changed?.Invoke();

    public void MarkDirty() { _dirty = true; Raise(); }

    /// <summary>Clears the dirty flag (after a successful save or when a file was just loaded).</summary>
    public void MarkClean() { _dirty = false; Raise(); }

    // ------------------------------------------------------------ name + settings

    public string Name => _name;

    /// <summary>Renames the project; true (and dirty) when the name changed.</summary>
    public bool Rename(string name)
    {
        name = NormalizeName(name);
        lock (_gate) { if (name == _name) return false; _name = name; }
        MarkDirty();
        return true;
    }

    public ProjectSettings Settings { get { lock (_gate) return _settings; } }

    /// <summary>Replaces the settings; true (and dirty) when they changed.</summary>
    public bool SetSettings(ProjectSettings s)
    {
        s = s.Normalized();
        lock (_gate) { if (s == _settings) return false; _settings = s; }
        MarkDirty();
        return true;
    }

    // ------------------------------------------------------------ palettes

    private static int Index(int bank, int slot)
    {
        if ((uint)bank >= PatternBank.Banks) throw new ArgumentOutOfRangeException(nameof(bank));
        if ((uint)slot >= PatternBank.SlotsPerBank) throw new ArgumentOutOfRangeException(nameof(slot));
        return PatternBank.SlotIndex(bank, slot);
    }

    /// <summary>A fresh working copy of the palette in a slot.</summary>
    public PatternPalette GetPalette(int bank, int slot)
    {
        int i = Index(bank, slot);
        lock (_gate) { var s = _slots[i]; if (s != null) return s.Clone(); }
        return DefaultPalette(bank, slot);
    }

    public string GetName(int bank, int slot)
    {
        int i = Index(bank, slot);
        lock (_gate) { var s = _slots[i]; if (s != null) return s.Name; }
        return Defaults.Value.Names[i];
    }

    /// <summary>Fingerprint of the palette stored in a slot.</summary>
    public ulong GetFingerprint(int bank, int slot)
    {
        int i = Index(bank, slot);
        lock (_gate) return _slots[i] != null ? _fp[i] : Defaults.Value.Fp[i];
    }

    /// <summary>True when the slot differs from its factory default (preset or INIT).</summary>
    public bool IsModified(int bank, int slot) => GetFingerprint(bank, slot) != Defaults.Value.Fp[Index(bank, slot)];

    /// <summary>Stores a copy of the palette in the slot. True (and dirty) when the slot content changed.</summary>
    public bool SetPalette(int bank, int slot, PatternPalette palette)
    {
        int i = Index(bank, slot);
        ulong fp = PatternFingerprint.Of(palette);
        lock (_gate)
        {
            ulong cur = _slots[i] != null ? _fp[i] : Defaults.Value.Fp[i];
            if (fp == cur) return false;
            Store(i, palette.Clone(), fp);
        }
        MarkDirty();
        return true;
    }

    /// <summary>Puts the factory default (preset or INIT) back into the slot. True (and dirty) when it was changed.</summary>
    public bool RevertSlot(int bank, int slot)
    {
        int i = Index(bank, slot);
        lock (_gate)
        {
            bool changed = _slots[i] != null && _fp[i] != Defaults.Value.Fp[i];
            _slots[i] = null;
            if (!changed) return false;
        }
        MarkDirty();
        return true;
    }

    /// <summary>Overwrites the slot with an empty INIT palette.</summary>
    public bool InitSlot(int bank, int slot) => SetPalette(bank, slot, new PatternPalette("INIT"));

    /// <summary>Loader path: stores a palette without touching the dirty flag.</summary>
    internal void LoadSlot(int bank, int slot, PatternPalette palette)
    {
        int i = Index(bank, slot);
        ulong fp = PatternFingerprint.Of(palette);
        lock (_gate) Store(i, fp == Defaults.Value.Fp[i] ? null : palette, fp);
    }

    private void Store(int i, PatternPalette? p, ulong fp) { _slots[i] = p; _fp[i] = fp; }

    // ------------------------------------------------------------ user samples (NOISE slots)

    /// <summary>The project's own sample of NOISE slot 1..8, or null when the slot uses its procedural factory texture.</summary>
    public UserSample? GetUserSample(int slot)
    {
        if (slot < 1 || slot > Sambient.Dsp.Noise.NoiseBank.SlotCount) return null;
        lock (_gate) return _userSamples[slot];
    }

    /// <summary>Slots (1..8) that carry a user sample.</summary>
    public IReadOnlyList<int> UserSampleSlots
    {
        get { lock (_gate) return Enumerable.Range(1, Sambient.Dsp.Noise.NoiseBank.SlotCount).Where(i => _userSamples[i] != null).ToList(); }
    }

    /// <summary>Stores (or with null removes) the user sample of a slot. True (and dirty) when the slot's sample object changed.</summary>
    public bool SetUserSample(int slot, UserSample? sample)
    {
        if (slot < 1 || slot > Sambient.Dsp.Noise.NoiseBank.SlotCount) return false;
        lock (_gate)
        {
            if (ReferenceEquals(_userSamples[slot], sample)) return false;
            _userSamples[slot] = sample;
        }
        MarkDirty();
        return true;
    }

    /// <summary>Loader path: stores a sample without touching the dirty flag.</summary>
    internal void LoadUserSample(int slot, UserSample sample)
    {
        if (slot < 1 || slot > Sambient.Dsp.Noise.NoiseBank.SlotCount) return;
        lock (_gate) _userSamples[slot] = sample;
    }

    // ------------------------------------------------------------ user FLUXY sources (U1..U8)

    /// <summary>The project's own FLUXY source of user slot 1..8, or null when the slot is empty.</summary>
    public UserFluxSource? GetUserFlux(int slot)
    {
        if (slot < 1 || slot > Sambient.Dsp.Flux.FluxBank.UserSlots) return null;
        lock (_gate) return _userFlux[slot];
    }

    /// <summary>Slots (1..8) that carry a FLUXY user source.</summary>
    public IReadOnlyList<int> UserFluxSlots
    {
        get { lock (_gate) return Enumerable.Range(1, Sambient.Dsp.Flux.FluxBank.UserSlots).Where(i => _userFlux[i] != null).ToList(); }
    }

    /// <summary>Stores (or with null removes) the FLUXY user source of a slot. True (and dirty) when the slot's object changed.</summary>
    public bool SetUserFlux(int slot, UserFluxSource? source)
    {
        if (slot < 1 || slot > Sambient.Dsp.Flux.FluxBank.UserSlots) return false;
        lock (_gate)
        {
            if (ReferenceEquals(_userFlux[slot], source)) return false;
            _userFlux[slot] = source;
        }
        MarkDirty();
        return true;
    }

    /// <summary>Loader path: stores a FLUXY user source without touching the dirty flag.</summary>
    internal void LoadUserFlux(int slot, UserFluxSource source)
    {
        if (slot < 1 || slot > Sambient.Dsp.Flux.FluxBank.UserSlots) return;
        lock (_gate) _userFlux[slot] = source;
    }

    // ------------------------------------------------------------ chains

    public int ChainCount { get { lock (_gate) return _chains.Count; } }

    /// <summary>A copy of chain <paramref name="index"/> (0 = the "Song" chain).</summary>
    public SongChain GetChain(int index = 0)
    {
        lock (_gate) return _chains[Math.Clamp(index, 0, _chains.Count - 1)].Clone();
    }

    public IReadOnlyList<SongChain> GetChains() { lock (_gate) return _chains.Select(c => c.Clone()).ToList(); }

    /// <summary>The main song chain (index 0).</summary>
    public SongChain Song => GetChain(0);

    /// <summary>Replaces a chain (normalized); true (and dirty) when it changed.</summary>
    public bool SetChain(int index, SongChain chain)
    {
        var c = chain.Normalized();
        lock (_gate)
        {
            if ((uint)index >= _chains.Count) return false;
            if (_chains[index].ValueEquals(c)) return false;
            _chains[index] = c;
        }
        MarkDirty();
        return true;
    }

    public int AddChain(string name)
    {
        int idx;
        lock (_gate) { _chains.Add(new SongChain { Name = string.IsNullOrWhiteSpace(name) ? "Chain" : name.Trim() }); idx = _chains.Count - 1; }
        MarkDirty();
        return idx;
    }

    /// <summary>Removes a chain; the main song chain (index 0) cannot be removed.</summary>
    public bool RemoveChain(int index)
    {
        lock (_gate) { if (index <= 0 || index >= _chains.Count) return false; _chains.RemoveAt(index); }
        MarkDirty();
        return true;
    }

    /// <summary>Loader path: replaces all chains (at least one) without touching the dirty flag.</summary>
    internal void LoadChains(IEnumerable<SongChain> chains)
    {
        var list = chains.Select(c => c.Normalized()).ToList();
        if (list.Count == 0) list.Add(new SongChain());
        lock (_gate) { _chains.Clear(); _chains.AddRange(list); }
    }

    // ------------------------------------------------------------ WAVE names (device WT.RN)

    public const int WaveCount = 32;
    public const int WaveNameMinLength = 4, WaveNameMaxLength = 8;
    private readonly string?[] _waveNames = new string?[WaveCount];

    /// <summary>
    /// Normalizes a user WAVE name: upper case, 4..8 characters of A-Z 0-9 . - ; returns null when it is not valid
    /// (a blank name is "reset", see <see cref="SetWaveName"/>).
    /// </summary>
    public static string? NormalizeWaveName(string? name)
    {
        name = (name ?? "").Trim().ToUpperInvariant();
        if (name.Length < WaveNameMinLength || name.Length > WaveNameMaxLength) return null;
        foreach (char c in name) if (!(c is >= 'A' and <= 'Z' or >= '0' and <= '9' or '.' or '-')) return null;
        return name;
    }

    /// <summary>The user name of WAVE 1..32, or null when it has none (the default short name applies).</summary>
    public string? GetWaveName(int wave)
    {
        if (wave < 1 || wave > WaveCount) return null;
        lock (_gate) return _waveNames[wave - 1];
    }

    /// <summary>A copy of all 32 names (index = wave - 1; null = default).</summary>
    public string?[] GetWaveNames() { lock (_gate) return (string?[])_waveNames.Clone(); }

    /// <summary>
    /// Renames WAVE 1..32 (<see cref="NormalizeWaveName"/> rules); a null / blank name resets it to the default. False when the
    /// name is invalid or unchanged; true (and dirty) when it changed.
    /// </summary>
    public bool SetWaveName(int wave, string? name)
    {
        if (wave < 1 || wave > WaveCount) return false;
        string? n = string.IsNullOrWhiteSpace(name) ? null : NormalizeWaveName(name);
        if (n == null && !string.IsNullOrWhiteSpace(name)) return false;
        lock (_gate) { if (_waveNames[wave - 1] == n) return false; _waveNames[wave - 1] = n; }
        MarkDirty();
        return true;
    }

    /// <summary>Loader path: replaces the names (invalid ones are dropped) without touching the dirty flag.</summary>
    internal void LoadWaveNames(IEnumerable<KeyValuePair<int, string>> names)
    {
        lock (_gate)
        {
            Array.Clear(_waveNames);
            foreach (var kv in names)
                if (kv.Key is >= 1 and <= WaveCount && NormalizeWaveName(kv.Value) is { } n) _waveNames[kv.Key - 1] = n;
        }
    }

    // ------------------------------------------------------------ GRAIN user patches

    private readonly Dictionary<string, Sambient.Dsp.Effects.GrainParams> _grainPatches = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>User GRAIN patches stored over factory patches: factory patch name -> base parameters (a copy; empty = all factory).</summary>
    public Dictionary<string, Sambient.Dsp.Effects.GrainParams> GetGrainPatches()
    {
        lock (_gate) return new Dictionary<string, Sambient.Dsp.Effects.GrainParams>(_grainPatches, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Stores a user patch over the factory patch of this name. False for an unknown name or unchanged values; true (and dirty) otherwise.</summary>
    public bool SetGrainPatch(string name, Sambient.Dsp.Effects.GrainParams p)
    {
        int idx = Sambient.Dsp.Effects.GrainPatches.IndexOf(name);
        if (idx < 0) return false;
        string key = Sambient.Dsp.Effects.GrainPatches.Factory[idx].Name;
        p = p.Clamped();
        lock (_gate) { if (_grainPatches.TryGetValue(key, out var old) && old == p) return false; _grainPatches[key] = p; }
        MarkDirty();
        return true;
    }

    /// <summary>Removes the user patch of this name (the factory patch applies again). True (and dirty) when there was one.</summary>
    public bool ClearGrainPatch(string name)
    {
        int idx = Sambient.Dsp.Effects.GrainPatches.IndexOf(name);
        if (idx < 0) return false;
        lock (_gate) { if (!_grainPatches.Remove(Sambient.Dsp.Effects.GrainPatches.Factory[idx].Name)) return false; }
        MarkDirty();
        return true;
    }

    /// <summary>Loader path: replaces the user patches (unknown names are dropped) without touching the dirty flag.</summary>
    internal void LoadGrainPatches(IEnumerable<KeyValuePair<string, Sambient.Dsp.Effects.GrainParams>> patches)
    {
        lock (_gate)
        {
            _grainPatches.Clear();
            foreach (var kv in patches)
            {
                int idx = Sambient.Dsp.Effects.GrainPatches.IndexOf(kv.Key);
                if (idx >= 0) _grainPatches[Sambient.Dsp.Effects.GrainPatches.Factory[idx].Name] = kv.Value.Clamped();
            }
        }
    }

    internal void LoadMeta(string name, ProjectSettings settings)
    {
        lock (_gate) { _name = NormalizeName(name); _settings = settings.Normalized(); }
    }
}
