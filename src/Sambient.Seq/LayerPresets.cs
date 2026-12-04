using System.Text.Json;
using System.Text.Json.Serialization;
using Sambient.Engine;

namespace Sambient.Seq;

/// <summary>SYNTH presets belong to layers 1-3, NOISE presets to layer 4.</summary>
public enum LayerPresetKind { Synth, Noise }

/// <summary>
/// A layer preset (a Sambient extra: the original device only has whole Pattern Palettes): a name and the SOUND parameters of one layer
/// (wave, oscillator / structure, filter, envelope, level / pan / sends, LFOs, voice mode, octave, velocity, tuning key ...), never the
/// sequence or the track settings (length, step note, RND STEP) and never MUTE. A preset only applies to a compatible layer
/// (synth to synth, noise to noise).
/// </summary>
public sealed class LayerPreset
{
    /// <summary>Layer parameters that make up a preset (in <see cref="ParamId"/> order).</summary>
    public static readonly ParamId[] SoundParams = Enum.GetValues<ParamId>()
        .Where(id => id is not (ParamId.Mute or ParamId.SeqLength or ParamId.RndStep or ParamId.StepNote)).ToArray();

    private static readonly bool[] IsSound = BuildIsSound();
    private static bool[] BuildIsSound()
    {
        var a = new bool[ParamTable.LayerParamCount];
        foreach (var id in SoundParams) a[(int)id] = true;
        return a;
    }

    public string Name { get; }
    public LayerPresetKind Kind { get; }
    public bool IsFactory { get; }
    /// <summary>Values indexed by (int)ParamId; only <see cref="SoundParams"/> entries are meaningful.</summary>
    public float[] Values { get; }

    public LayerPreset(string name, LayerPresetKind kind, float[] values, bool isFactory = false)
    {
        Name = (name ?? "").Trim();
        Kind = kind;
        IsFactory = isFactory;
        Values = new float[ParamTable.LayerParamCount];
        foreach (var id in Enum.GetValues<ParamId>())
        {
            int i = (int)id;
            Values[i] = i < values.Length && IsSound[i] ? ParamTable.Clamp(id, values[i]) : ParamTable.Get(id).Default;
        }
    }

    public static LayerPresetKind KindOf(int layer) => layer == ParameterStore.NoiseLayerIndex ? LayerPresetKind.Noise : LayerPresetKind.Synth;

    public bool IsCompatible(int layer) => (uint)layer < ParameterStore.MaxLayers && KindOf(layer) == Kind;

    public LayerPreset WithName(string name) => new(name, Kind, Values, IsFactory);

    /// <summary>Reads the base sound values of a layer from the store.</summary>
    public static LayerPreset Capture(string name, ParameterStore store, int layer)
    {
        var v = new float[ParamTable.LayerParamCount];
        foreach (var id in SoundParams) v[(int)id] = store.GetBase(layer, id);
        return new LayerPreset(name, KindOf(layer), v);
    }

    /// <summary>Reads the sound values of one layer of a palette.</summary>
    public static LayerPreset FromPalette(string name, PatternPalette palette, int layer, bool isFactory = false)
        => new(name, KindOf(layer), palette.Layers[layer], isFactory);

    /// <summary>
    /// Writes the preset through <paramref name="set"/> (layer, id, value), STRUCTURE first because the engine puts a DRONE structure on octave -2
    /// (the preset's own octave is written after it). On the NOISE layer UNISON becomes POLY. Returns false (nothing written) for an incompatible layer.
    /// </summary>
    public bool ApplyTo(int layer, Action<int, ParamId, float> set)
    {
        if (!IsCompatible(layer)) return false;
        bool noise = Kind == LayerPresetKind.Noise;
        if (!noise) set(layer, ParamId.Structure, Values[(int)ParamId.Structure]);
        foreach (var id in SoundParams)
        {
            if (id == ParamId.Structure) continue;
            float v = Values[(int)id];
            if (noise && id == ParamId.VoiceMode && (int)v == (int)VoiceMode.Unison) v = (int)VoiceMode.Poly;
            set(layer, id, v);
        }
        return true;
    }

    /// <summary>True when every sound parameter of the layer (base values) equals the preset: false shows the preset as modified ("•").</summary>
    public bool Matches(ParameterStore store, int layer)
    {
        if (!IsCompatible(layer)) return false;
        bool noise = Kind == LayerPresetKind.Noise;
        foreach (var id in SoundParams)
        {
            if (noise && id == ParamId.Structure) continue;
            float want = Values[(int)id], have = store.GetBase(layer, id);
            if (noise && id == ParamId.VoiceMode && (int)want == (int)VoiceMode.Unison) want = (int)VoiceMode.Poly;
            if (MathF.Abs(want - have) > 0.001f) return false;
        }
        return true;
    }

    /// <summary>True when both presets have the same kind and sound values (name ignored).</summary>
    public bool SameSound(LayerPreset o)
    {
        if (o.Kind != Kind) return false;
        foreach (var id in SoundParams) if (MathF.Abs(Values[(int)id] - o.Values[(int)id]) > 0.001f) return false;
        return true;
    }

    /// <summary>True when the layer is untouched (all sound values at their defaults): such layers are not offered as factory presets.</summary>
    public bool IsInit()
    {
        foreach (var id in SoundParams) if (MathF.Abs(Values[(int)id] - ParamTable.Get(id).Default) > 0.001f) return false;
        return true;
    }
}

/// <summary>
/// The layer preset library: FACTORY presets derived at runtime from the 64 factory Pattern Palettes (one entry per palette layer, named
/// "DEEPDRFT · L1"; INIT layers and sound duplicates skipped) and USER presets saved in a JSON file (tolerant load, atomic save).
/// Not thread-safe (UI thread).
/// </summary>
public sealed class LayerPresetLibrary
{
    public const int NameMax = 24;
    private static readonly Lazy<IReadOnlyList<LayerPreset>> FactoryList = new(BuildFactory);
    private readonly List<LayerPreset> _user = new();

    /// <summary>Where <see cref="Save"/> writes (null: memory only).</summary>
    public string? FilePath { get; }

    public LayerPresetLibrary(string? filePath = null) { FilePath = filePath; }

    public static IReadOnlyList<LayerPreset> Factory => FactoryList.Value;
    /// <summary>The factory FLUXY presets (their own list; synth layers only), see <see cref="FluxyPresets"/>.</summary>
    public static IReadOnlyList<LayerPreset> FactoryFluxy => FluxyPresets.All;
    public IReadOnlyList<LayerPreset> User => _user;

    /// <summary>Factory presets, the factory FLUXY presets, then the user presets that apply to the layer.</summary>
    public IEnumerable<LayerPreset> ForLayer(int layer)
        => Factory.Concat(FactoryFluxy).Concat(_user).Where(p => p.IsCompatible(layer));

    public static string NormalizeName(string? name)
    {
        name = (name ?? "").Trim();
        return name.Length > NameMax ? name[..NameMax].TrimEnd() : name;
    }

    private static IReadOnlyList<LayerPreset> BuildFactory()
    {
        var list = new List<LayerPreset>();
        for (int bank = 0; bank < PatternBank.PresetBanks; bank++)
            for (int slot = 0; slot < PatternBank.SlotsPerBank; slot++)
            {
                var pal = FactoryPresets.Get(bank, slot);
                if (pal == null) continue;
                string pn = pal.Name.Trim();
                if (pn.Length == 0 || pn == "INIT") continue;
                for (int l = 0; l < SeqLimits.Tracks; l++)
                {
                    var p = LayerPreset.FromPalette($"{pn} · L{l + 1}", pal, l, isFactory: true);
                    if (p.IsInit()) continue;
                    if (list.Any(q => q.SameSound(p))) continue;
                    list.Add(p);
                }
            }
        return list;
    }

    // ------------------------------------------------------------------ user presets

    /// <summary>Adds a user preset (a same-named, same-kind one is replaced). Returns the stored preset.</summary>
    public LayerPreset AddUser(string name, ParameterStore store, int layer)
    {
        var p = LayerPreset.Capture(NormalizeName(name), store, layer);
        _user.RemoveAll(q => q.Kind == p.Kind && string.Equals(q.Name, p.Name, StringComparison.OrdinalIgnoreCase));
        _user.Add(p);
        Save();
        return p;
    }

    public LayerPreset? Rename(LayerPreset preset, string newName)
    {
        int i = _user.IndexOf(preset);
        newName = NormalizeName(newName);
        if (i < 0 || newName.Length == 0) return null;
        var np = preset.WithName(newName);
        _user.RemoveAll(q => q != preset && q.Kind == np.Kind && string.Equals(q.Name, np.Name, StringComparison.OrdinalIgnoreCase));
        i = _user.IndexOf(preset);
        _user[i] = np;
        Save();
        return np;
    }

    public bool Delete(LayerPreset preset)
    {
        bool ok = _user.Remove(preset);
        if (ok) Save();
        return ok;
    }

    // ------------------------------------------------------------------ persistence

    private sealed class FileModel
    {
        public int Version { get; set; } = 1;
        public List<Entry> Presets { get; set; } = new();
    }

    private sealed class Entry
    {
        public string? Name { get; set; }
        public string? Kind { get; set; }
        public Dictionary<string, float>? Values { get; set; }
    }

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.Never };

    /// <summary>Loads the user presets; a missing or corrupt file gives an empty library, bad entries are skipped, unknown parameters ignored.</summary>
    public static LayerPresetLibrary Load(string? path)
    {
        var lib = new LayerPresetLibrary(path);
        try
        {
            if (path == null || !File.Exists(path)) return lib;
            var m = JsonSerializer.Deserialize<FileModel>(File.ReadAllText(path), Json);
            if (m?.Presets == null) return lib;
            foreach (var e in m.Presets)
            {
                if (e == null || string.IsNullOrWhiteSpace(e.Name) || e.Values == null) continue;
                if (!Enum.TryParse<LayerPresetKind>(e.Kind, true, out var kind)) continue;
                var v = new float[ParamTable.LayerParamCount];
                foreach (var id in Enum.GetValues<ParamId>()) v[(int)id] = ParamTable.Get(id).Default;
                foreach (var kv in e.Values)
                    if (Enum.TryParse<ParamId>(kv.Key, out var id) && float.IsFinite(kv.Value)) v[(int)id] = kv.Value;
                var p = new LayerPreset(NormalizeName(e.Name), kind, v);
                if (p.Name.Length == 0) continue;
                lib._user.RemoveAll(q => q.Kind == p.Kind && string.Equals(q.Name, p.Name, StringComparison.OrdinalIgnoreCase));
                lib._user.Add(p);
            }
        }
        catch
        {
            lib._user.Clear();       // corrupt file: start empty (the next save replaces it)
        }
        return lib;
    }

    /// <summary>Writes the user presets atomically (temp file + move); best effort.</summary>
    public void Save()
    {
        if (FilePath == null) return;
        try
        {
            var m = new FileModel();
            foreach (var p in _user)
            {
                var vals = new Dictionary<string, float>();
                foreach (var id in LayerPreset.SoundParams) vals[id.ToString()] = p.Values[(int)id];
                m.Presets.Add(new Entry { Name = p.Name, Kind = p.Kind.ToString(), Values = vals });
            }
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(m, Json));
            File.Move(tmp, FilePath, overwrite: true);
        }
        catch
        {
            // best effort: a read-only disk must not crash the app
        }
    }
}
