using System.Text;
using System.Text.Json;

namespace Sambient.Seq;

/// <summary>One preset of a <see cref="PresetPack"/>: a pattern palette plus catalogue data (category, tags, description).</summary>
public sealed class PackPreset
{
    /// <summary>The palette (its <see cref="PatternPalette.Name"/> is the LCD name, at most 8 characters).</summary>
    public required PatternPalette Palette { get; init; }
    /// <summary>Short category such as AMBIENT, CINEMATIC, RELAX, NATURE, DOWNTEMPO, DREAMY (free text, may be empty).</summary>
    public string Category { get; init; } = "";
    public IReadOnlyList<string> Tags { get; init; } = [];
    public string Description { get; init; } = "";
    public string Name => Palette.Name.TrimEnd();
}

/// <summary>A named collection of palettes that travels as one <c>.sambientpack</c> file.</summary>
public sealed class PresetPack
{
    public string Name { get; init; } = "";
    public string Author { get; init; } = "";
    public string Description { get; init; } = "";
    public List<PackPreset> Presets { get; } = [];
    /// <summary>Non-fatal problems found while reading (skipped entries).</summary>
    public List<string> Warnings { get; } = [];
}

/// <summary>Result of reading a pack: either <see cref="Pack"/> or a human readable <see cref="Error"/>.</summary>
public readonly record struct PresetPackResult(PresetPack? Pack, string? Error)
{
    public bool Ok => Pack != null;
}

/// <summary>
/// The native Sambient preset pack: a UTF-8 JSON file (<c>.sambientpack</c>). The palettes are embedded with the existing palette JSON
/// (<see cref="PatternJson"/>, one object per preset under <c>"palette"</c>), so a pack can carry every Sambient-only feature (chord mode,
/// GRAIN, MIRAGE, p-locks, ...) and the two formats can never drift apart.
/// <code>
/// { "format": "sambient-preset-pack", "version": 1, "name": "...", "author": "...", "description": "...",
///   "presets": [ { "name": "DEEPDRFT", "category": "AMBIENT", "tags": ["drone"], "description": "...", "palette": { "format": "sambient-pattern", ... } } ] }
/// </code>
/// Reading never throws: an unknown version, a wrong format id, bad JSON or an oversized file yields an error message; single broken
/// presets are skipped with a warning.
/// </summary>
public static class PresetPackFile
{
    public const string FormatId = "sambient-preset-pack";
    public const int Version = 1;
    public const string Extension = ".sambientpack";
    public const int MaxFileBytes = 16 * 1024 * 1024;
    public const int MaxPresets = 128;

    public static string Serialize(PresetPack pack)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            w.WriteStartObject();
            w.WriteString("format", FormatId);
            w.WriteNumber("version", Version);
            w.WriteString("name", pack.Name);
            w.WriteString("author", pack.Author);
            w.WriteString("description", pack.Description);
            w.WriteStartArray("presets");
            foreach (var p in pack.Presets)
            {
                w.WriteStartObject();
                w.WriteString("name", p.Name);
                w.WriteString("category", p.Category);
                w.WriteStartArray("tags");
                foreach (var t in p.Tags) w.WriteStringValue(t);
                w.WriteEndArray();
                w.WriteString("description", p.Description);
                w.WritePropertyName("palette");
                w.WriteRawValue(PatternJson.Serialize(p.Palette), skipInputValidation: true);
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(ms.ToArray()) + "\n";
    }

    public static void Write(string path, PresetPack pack)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, Serialize(pack), new UTF8Encoding(false));
    }

    public static PresetPackResult ReadFile(string path)
    {
        try
        {
            var fi = new FileInfo(path);
            if (!fi.Exists) return Fail("file not found");
            if (fi.Length > MaxFileBytes) return Fail("file too large");
            return Parse(File.ReadAllText(path, Encoding.UTF8));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Fail("cannot read the file: " + e.Message);
        }
    }

    public static PresetPackResult Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return Fail("not a Sambient preset pack (the JSON root is not an object)");
            if (!root.TryGetProperty("format", out var f) || f.ValueKind != JsonValueKind.String || f.GetString() != FormatId)
                return Fail("not a Sambient preset pack (missing or wrong \"format\")");
            if (!root.TryGetProperty("version", out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out int ver) || ver < 1)
                return Fail("the pack has no valid \"version\"");
            if (ver > Version) return Fail($"the pack uses format version {ver}, this Sambient reads up to version {Version}: please update Sambient");
            if (!root.TryGetProperty("presets", out var ps) || ps.ValueKind != JsonValueKind.Array) return Fail("the pack has no \"presets\" list");

            var pack = new PresetPack { Name = Str(root, "name"), Author = Str(root, "author"), Description = Str(root, "description") };
            int index = 0;
            foreach (var pe in ps.EnumerateArray())
            {
                index++;
                if (pack.Presets.Count >= MaxPresets) { pack.Warnings.Add($"only the first {MaxPresets} presets are read"); break; }
                if (pe.ValueKind != JsonValueKind.Object || !pe.TryGetProperty("palette", out var pal) || pal.ValueKind != JsonValueKind.Object)
                { pack.Warnings.Add($"preset {index}: no palette, skipped"); continue; }
                var palette = PatternJson.TryParse(pal.GetRawText());
                if (palette == null) { pack.Warnings.Add($"preset {index}: the palette is not readable, skipped"); continue; }
                string name = Str(pe, "name");
                if (name.Length > 0) palette.Name = name;
                var tags = new List<string>();
                if (pe.TryGetProperty("tags", out var te) && te.ValueKind == JsonValueKind.Array)
                    foreach (var t in te.EnumerateArray()) if (t.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(t.GetString())) tags.Add(t.GetString()!.Trim());
                pack.Presets.Add(new PackPreset { Palette = palette, Category = Str(pe, "category"), Tags = tags, Description = Str(pe, "description") });
            }
            if (pack.Presets.Count == 0) return Fail("the pack contains no readable presets");
            return new PresetPackResult(pack, null);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException or ArgumentException)
        {
            return Fail("not valid JSON: " + e.Message);
        }
    }

    private static string Str(JsonElement e, string name) => e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() ?? "" : "";

    private static PresetPackResult Fail(string error) => new(null, error);
}
