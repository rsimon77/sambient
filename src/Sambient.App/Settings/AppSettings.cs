using System.Text.Json;
using System.Text.Json.Serialization;
using Sambient.Control;

namespace Sambient.App.Settings;

/// <summary>Small persisted UI settings (~/Library/Application Support/Sambient/settings.json). Tolerates a missing or corrupt file.</summary>
public sealed class AppSettings
{
    public bool KeyboardVisible { get; set; }
    /// <summary>Path of the project that was open when the app last ran (reopened at startup).</summary>
    public string? LastProjectPath { get; set; }
    /// <summary>"Open Recent": most recent first, at most 10 (see <see cref="Sambient.Seq.RecentProjects"/>).</summary>
    public List<string> RecentProjects { get; set; } = new();
    /// <summary>Audio buffer size in frames (128/256/512/1024). Larger = more robust against dropouts (clicks), more latency.</summary>
    public int AudioBufferFrames { get; set; } = 512;
    /// <summary>Name of the chosen output device (null = system default). Names are stable, device ids are not.</summary>
    public string? OutputDeviceName { get; set; }
    /// <summary>Octave number of the first visible C on the on-screen keyboard (1..4; C3 = MIDI 48).</summary>
    public int KeyboardOctave { get; set; } = 3;
    /// <summary>Launchkey MIDI channel 1..4 plays layer 1..4 (default off: notes go to the selected layer).</summary>
    /// <summary>Legacy flag, superseded by <see cref="Midi"/> (migrated by <see cref="Load"/>, then cleared).</summary>
    public bool MidiChannelToLayer { get; set; }
    /// <summary>MIDI CC knob mode: false = Jump (the parameter follows the knob at once), true = Latch / pickup.</summary>
    public bool MidiLatch { get; set; }
    /// <summary>Pitch bend range in semitones (0..24; default 2).</summary>
    public int PitchBendRange { get; set; } = 2;
    /// <summary>Classic polyphony budget (34 shared oscillators, L1 &gt; L4 priority stealing).</summary>
    public bool ClassicBudget { get; set; }

    // ---- LINE IN / sampling panel (app-level; the input itself is always OFF at startup)
    /// <summary>LINE IN GAIN 0..127 (63.5 = 0 dB).</summary>
    public float LineInGain { get; set; } = 63.5f;
    public bool LineInMono { get; set; }
    /// <summary>LINE IN to REVERB send 0..127 (0 = OFF).</summary>
    public int LineInReverbSend { get; set; }
    public int LineInShimmerSend { get; set; }
    public int LineInGrainSend { get; set; }
    /// <summary>LINE IN passes through the master FX.</summary>
    public bool LineInFx { get; set; } = true;
    /// <summary>Name of the chosen input device (null = system default). Names are stable, device ids are not.</summary>
    public string? InputDeviceName { get; set; }
    /// <summary>AUTO-REC threshold in dB (0 = OFF, else -60..-20).</summary>
    public int SamplingAutoRecDb { get; set; }
    /// <summary>Loop crossfade in seconds (0 = OFF, 1..4).</summary>
    public int SamplingCrossfade { get; set; }
    /// <summary>Crossfade curve: false = EXP, true = LINE.</summary>
    public bool SamplingCurveLine { get; set; }
    public bool SamplingNormalize { get; set; } = true;

    /// <summary>Clamps the LINE IN / sampling values into their ranges (a hand-edited file).</summary>
    public void NormalizePanels()
    {
        LineInGain = float.IsFinite(LineInGain) ? Math.Clamp(LineInGain, 0f, 127f) : 63.5f;
        LineInReverbSend = Math.Clamp(LineInReverbSend, 0, 127);
        LineInShimmerSend = Math.Clamp(LineInShimmerSend, 0, 127);
        LineInGrainSend = Math.Clamp(LineInGrainSend, 0, 127);
        SamplingAutoRecDb = SamplingAutoRecDb == 0 ? 0 : Math.Clamp(SamplingAutoRecDb, -60, -20);
        SamplingCrossfade = Math.Clamp(SamplingCrossfade, 0, 4);
    }

    /// <summary>All MIDI settings (ports, channels, clock, PC, sensing). null in a pre-MIDI-settings file: <see cref="EnsureMidi"/> creates and migrates.</summary>
    public MidiSettings? Midi { get; set; }

    /// <summary>Returns <see cref="Midi"/>, creating it from the defaults (and the legacy channel flag) when absent.</summary>
    public MidiSettings EnsureMidi()
    {
        if (Midi == null)
        {
            Midi = MidiSettings.CreateDefault();
            if (MidiChannelToLayer) Midi.ApplyLegacyChannelToLayer(true);
            MidiChannelToLayer = false;
        }
        Midi.Normalize();
        return Midi;
    }

    /// <summary>Last used pattern palette (0-based bank 0..7 / slot 0..15); loaded at startup.</summary>
    public int LastBank { get; set; }
    public int LastSlot { get; set; }
    // The BPM mode, reverb reset, metronome, pre-count and master tune below are PROJECT settings now (saved in the .sambient file).
    // They are kept here only as the pre-project values: the first-launch migration seeds the Default project from them.
    /// <summary>Master tune is shown in Hz instead of cents.</summary>
    public bool ShowMasterTuneHz { get; set; }
    /// <summary>Master tune in cents (a system setting, not part of a palette).</summary>
    public float MasterTuneCents { get; set; }
    public bool AutoStep { get; set; }
    public bool FollowPlayhead { get; set; } = true;
    /// <summary>The step sequencer panel shows the piano roll instead of the 16-step buttons.</summary>
    public bool PianoRollView { get; set; }
    /// <summary>BPM mode GLBL (keep the current BPM when a palette loads); default PTN.</summary>
    public bool BpmGlobal { get; set; }
    public bool ResetReverbOnChange { get; set; }
    public int MetronomeVolume { get; set; } = 8;
    public int PreCount { get; set; } = 2;
    /// <summary>UI scale in percent (one of <see cref="UiScaleSteps"/>; default 100).</summary>
    public int UiScale { get; set; } = 100;
    /// <summary>Spectrum analyzer source: false = the selected layer, true = the master output.</summary>
    public bool SpectrumMaster { get; set; }
    /// <summary>Selected drawer tab ("steps", "roll", "patterns", "song", "tuning", "midi", "sampling", "keyboard").</summary>
    public string DrawerTab { get; set; } = "steps";
    public static readonly int[] UiScaleSteps = [80, 90, 100, 110, 120, 135, 150];
    /// <summary>Expanded state of the collapsible sections (key = section name).</summary>
    public Dictionary<string, bool> Expanders { get; set; } = new();

    /// <summary>Where <see cref="Save"/> writes by default (set by <see cref="Load"/>; tests point it at a temp file).</summary>
    [JsonIgnore] public string? FilePath { get; set; }

    public bool IsExpanded(string key, bool def) => Expanders.TryGetValue(key, out var v) ? v : def;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static string DefaultPath => AppDataPaths.File("settings.json");

    public static AppSettings Load(string? path = null)
    {
        try
        {
            path ??= DefaultPath;
            if (!File.Exists(path)) { var fresh = new AppSettings { FilePath = path }; fresh.EnsureMidi(); return fresh; }
            var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Json) ?? new AppSettings();
            s.FilePath = path;
            s.KeyboardOctave = Math.Clamp(s.KeyboardOctave, 1, 4);
            s.LastBank = Math.Clamp(s.LastBank, 0, 7);
            s.LastSlot = Math.Clamp(s.LastSlot, 0, 15);
            s.MasterTuneCents = Math.Clamp(s.MasterTuneCents, -75f, 75f);
            s.MetronomeVolume = Math.Clamp(s.MetronomeVolume, 0, 15);
            s.PreCount = Math.Clamp(s.PreCount, 0, 8);
            s.PitchBendRange = Math.Clamp(s.PitchBendRange, 0, 24);
            s.EnsureMidi();
            s.UiScale = Array.IndexOf(UiScaleSteps, s.UiScale) >= 0 ? s.UiScale : 100;
            s.DrawerTab = string.IsNullOrWhiteSpace(s.DrawerTab) ? "steps" : s.DrawerTab;
            s.NormalizePanels();
            s.Expanders ??= new();
            s.RecentProjects ??= new();
            if (s.AudioBufferFrames is not (128 or 256 or 512 or 1024)) s.AudioBufferFrames = 512;
            return s;
        }
        catch
        {
            var fresh = new AppSettings { FilePath = path };
            fresh.EnsureMidi();
            return fresh;
        }
    }

    public void Save(string? path = null)
    {
        try
        {
            path ??= FilePath ?? DefaultPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
            File.Move(tmp, path, overwrite: true);
        }
        catch
        {
            // best effort: a read-only disk must not crash the app
        }
    }
}
