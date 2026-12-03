namespace Sambient.Seq.Import;

/// <summary>Bridges native <c>.sambientpack</c> files into the shared import flow (dialog, <see cref="AmbientImportPlanner"/>).</summary>
public static class PresetPackImport
{
    public static bool IsPackPath(string path) => path.EndsWith(PresetPackFile.Extension, StringComparison.OrdinalIgnoreCase);

    /// <summary>Reads any importable file: a pack by extension, else a hardware .syx / .zip. Never throws.</summary>
    public static List<AmbientFileResult> ReadAny(string path)
    {
        if (!IsPackPath(path)) return AmbientSyx.ReadFile(path);
        string src = Path.GetFileName(path);
        var r = PresetPackFile.ReadFile(path);
        return [r.Ok ? new AmbientFileResult { Source = src, Pack = r.Pack } : new AmbientFileResult { Source = src, Error = r.Error }];
    }

    /// <summary>The importable palettes of a pack as planner items (native palettes: no conversion warnings).</summary>
    public static List<AmbientConversion> ToConversions(PresetPack pack)
        => pack.Presets.Select(p => new AmbientConversion { Palette = p.Palette.Clone() }).ToList();
}
