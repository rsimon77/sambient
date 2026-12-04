namespace Sambient.App.Tips;

/// <summary>
/// Central store of all tooltip texts, keyed by stable topic ids ("knob.harmonic", "transport.play", ...). One table per
/// language; <see cref="Language"/> selects the active one and falls back to Hungarian for ids a language does not translate yet.
/// To add English: create <c>HelpTexts.En*.cs</c> filling <see cref="English"/> and set <c>HelpTexts.Language = "en"</c>.
/// </summary>
public static partial class HelpTexts
{
    /// <summary>Active language code ("hu" or "en").</summary>
    public static string Language { get; set; } = "hu";

    /// <summary>The Hungarian table (complete; the reference for coverage).</summary>
    public static IReadOnlyDictionary<string, HelpTopic> Hungarian => _hu;
    /// <summary>The English table (empty until translated).</summary>
    public static IReadOnlyDictionary<string, HelpTopic> English => _en;

    private static readonly Dictionary<string, HelpTopic> _hu = new();
    private static readonly Dictionary<string, HelpTopic> _en = new();

    static HelpTexts()
    {
        AddTransport();
        AddHeader();
        AddSequencer();
        AddPatterns();
        AddSynth();
        AddStructures();
        AddLfo();
        AddFx();
        AddTuning();
        AddWaves();
        AddImport();
        AddExtras();
        AddChord();
        AddUi();
        AddPresets();
        AddPanels();
        AddChain();
        AddGrain();
        AddFluxy();
    }

    /// <summary>Topic for the id in the active language (Hungarian fallback), or null when the id is unknown.</summary>
    public static HelpTopic? Get(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (Language == "en" && _en.TryGetValue(id, out var en)) return en;
        return _hu.TryGetValue(id, out var hu) ? hu : null;
    }

    public static bool Contains(string id) => _hu.ContainsKey(id);

    /// <summary>Localized static labels of the tooltip template.</summary>
    public static string RangeLabel => Language == "en" ? "Range" : "Tartomány";
    public static string ShortcutLabel => Language == "en" ? "Shortcut" : "Billentyű";
    public static string MidiLearnHint => Language == "en" ? "Right-click: MIDI learn" : "Jobb klikk: MIDI learn";

    private static void Hu(string id, string title, string body, string? range = null, string? shortcut = null, bool midi = false)
    {
        if (!_hu.TryAdd(id, new HelpTopic(title, body, range, shortcut, midi)))
            throw new InvalidOperationException("Duplicate help topic id: " + id);
    }

    /// <summary>A parameter knob topic (right-click = MIDI learn).</summary>
    private static void Knob(string id, string title, string body, string? range = null) => Hu(id, title, body, range, null, true);
}
