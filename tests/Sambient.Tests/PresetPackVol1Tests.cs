using Sambient.Engine;
using Sambient.PackTool;
using Sambient.Seq;

namespace Sambient.Tests;

/// <summary>
/// Quality gates for the committed "Sambient Presets Vol. 1" pack (presets/Sambient-Presets-Vol1.sambientpack): 30 valid, in-key, level-matched
/// presets that make sound right after PLAY. Rendering is offline (no audio device). Regenerate with
/// <c>dotnet run -c Release --project tools/Sambient.PresetPack</c> (and <c>-- --calibrate</c> after sound changes).
/// </summary>
public class PresetPackVol1Tests
{
    private static string PackPath()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "Sambient.slnx"))) d = d.Parent;
        return Path.Combine(d?.FullName ?? throw new InvalidOperationException("Sambient.slnx not found"), "presets", "Sambient-Presets-Vol1.sambientpack");
    }

    private static PresetPack Load()
    {
        var r = PresetPackFile.ReadFile(PackPath());
        Assert.True(r.Ok, r.Error);
        Assert.Empty(r.Pack!.Warnings);
        return r.Pack;
    }

    [Fact]
    public void Committed_pack_matches_the_generator()
    {
        string committed = File.ReadAllText(PackPath());
        Assert.True(committed == PresetPackFile.Serialize(PresetsVol1.Build()),
            "presets/Sambient-Presets-Vol1.sambientpack is stale: run `dotnet run -c Release --project tools/Sambient.PresetPack`");
    }

    [Fact]
    public void Pack_has_thirty_unique_valid_presets_across_the_styles()
    {
        var pack = Load();
        Assert.Equal(30, pack.Presets.Count);
        Assert.Equal(30, pack.Presets.Select(p => p.Name).Distinct().Count());
        var factory = Enumerable.Range(0, 12).Select(i => FactoryPresets.Get(0, i)!.Name.TrimEnd()).ToHashSet();
        var issues = new List<string>();
        foreach (var p in pack.Presets)
        {
            if (factory.Contains(p.Name)) issues.Add(p.Name + " collides with a factory palette");
            issues.AddRange(PresetAnalysis.StaticIssues(p).Select(i => p.Name + ": " + i));
            issues.AddRange(PresetAnalysis.KeyIssues(p.Palette, out int n).Select(i => p.Name + ": " + i));
            if (n == 0) issues.Add(p.Name + ": no pitched notes");
        }
        Assert.True(issues.Count == 0, string.Join("\n", issues));
        foreach (var cat in new[] { "AMBIENT", "CINEMATIC", "RELAX", "NATURE", "DOWNTEMPO", "DREAMY" })
            Assert.True(pack.Presets.Count(p => p.Category == cat) >= 4, cat);
    }

    [Fact]
    public void Pack_uses_the_synth_features_broadly()
    {
        var ps = Load().Presets.Select(p => p.Palette).ToList();
        var structures = ps.SelectMany(p => Enumerable.Range(0, 3).Select(l => (int)p.GetLayer(l, ParamId.Structure))).ToHashSet();
        Assert.Equal(6, structures.Count);
        var reverbs = ps.Select(p => (int)p.GetGlobal(GlobalParamId.ReverbType)).ToHashSet();
        Assert.Equal(10, reverbs.Count);
        Assert.True(ps.Select(p => (int)p.GetGlobal(GlobalParamId.FxType)).ToHashSet().Count(t => t > 0) >= 5);
        Assert.True(ps.Select(p => (int)p.GetGlobal(GlobalParamId.Temperament)).ToHashSet().Count >= 6);
        Assert.True(ps.Select(p => (int)p.GetGlobal(GlobalParamId.ScaleType)).ToHashSet().Count >= 6);
        Assert.True(ps.Count(p => Enumerable.Range(0, 4).Any(l => p.GetLayer(l, ParamId.GrainSend) > 0)) >= 15);
        Assert.True(ps.SelectMany(p => Enumerable.Range(0, 3).Select(l => (int)p.GetLayer(l, ParamId.ChordStyle))).Where(s => s > 0).ToHashSet().Count >= 10);
        Assert.True(ps.SelectMany(p => Enumerable.Range(0, 3).Select(l => (int)p.GetLayer(l, ParamId.VoiceMode))).ToHashSet().Count == 5);
        Assert.Contains(ps, p => p.GetGlobal(GlobalParamId.ReverbType) == 10 && Enumerable.Range(0, 4).Any(l => p.GetLayer(l, ParamId.ShimmerSend) > 0));
    }

    [Fact]
    public void Every_preset_renders_clean_level_matched_and_audible_per_layer()
    {
        var pack = Load();
        var failures = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(pack.Presets, new ParallelOptions { MaxDegreeOfParallelism = 4 }, p =>
        {
            var row = PresetAnalysis.Analyze(p);
            foreach (var i in row.Issues) failures.Add($"{row.Name}: {i}");
        });
        Assert.True(failures.IsEmpty, string.Join("\n", failures.OrderBy(x => x)));
    }
}
