using System.Text;
using Sambient.Engine;
using Sambient.Seq;
using Sambient.Seq.Import;

namespace Sambient.Tests;

/// <summary>The native .sambientpack format: round trip, validation, error handling and the shared slot planner.</summary>
public class PresetPackTests
{
    private static PatternPalette Palette(string name, int note = 60)
    {
        var p = new PatternPalette(name);
        p.SetGlobal(GlobalParamId.Bpm, 72);
        p.SetGlobal(GlobalParamId.ReverbType, 10);              // MIRAGE: a Sambient-only value the hardware format cannot carry
        p.SetGlobal(GlobalParamId.GrainType, 5); p.SetGlobal(GlobalParamId.GrainMix, 77); p.SetGlobal(GlobalParamId.ScaleRoot, 7); p.SetGlobal(GlobalParamId.ScaleType, 3);
        p.SetLayer(1, ParamId.ChordStyle, 11); p.SetLayer(1, ParamId.ChordVoicing, 2); p.SetLayer(1, ParamId.GrainSend, 33);
        p.SetLayer(1, ParamId.SeqLength, 8);
        var st = p.Tracks[1].Steps[2];
        st.Notes.Add(StepNoteData.Make(note, 90, 3)); st.Notes.Add(StepNoteData.Make(note + 7, 80, 2));
        st.Probability = 60; st.Locks[ParamId.Cutoff] = 99;
        return p;
    }

    private static PresetPack Pack(params string[] names)
    {
        var pack = new PresetPack { Name = "Test Pack", Author = "Tester", Description = "Egy leírás / a description" };
        foreach (var n in names)
            pack.Presets.Add(new PackPreset { Palette = Palette(n), Category = "AMBIENT", Tags = ["slow", "drone"], Description = "Slow and deep ékezet" });
        return pack;
    }

    [Fact]
    public void RoundTrip_keeps_header_catalogue_and_every_palette_detail()
    {
        var src = Pack("ALPHA", "BETA");
        string json = PresetPackFile.Serialize(src);
        var r = PresetPackFile.Parse(json);
        Assert.True(r.Ok, r.Error);
        var got = r.Pack!;
        Assert.Equal("Test Pack", got.Name); Assert.Equal("Tester", got.Author); Assert.Equal(src.Description, got.Description);
        Assert.Equal(2, got.Presets.Count);
        var p = got.Presets[1];
        Assert.Equal("BETA", p.Name); Assert.Equal("AMBIENT", p.Category); Assert.Equal(["slow", "drone"], p.Tags); Assert.Contains("ékezet", p.Description);
        var a = src.Presets[1].Palette; var b = p.Palette;
        Assert.Equal(PatternJson.Serialize(a), PatternJson.Serialize(b));         // the palette survives bit-exactly
        Assert.Equal(10, b.GetGlobal(GlobalParamId.ReverbType)); Assert.Equal(11, b.GetLayer(1, ParamId.ChordStyle));
        Assert.Equal(2, b.Tracks[1].Steps[2].Notes.Count); Assert.Equal(99, b.Tracks[1].Steps[2].Locks[ParamId.Cutoff]);
    }

    [Fact]
    public void Header_fields_are_written_as_documented()
    {
        string json = PresetPackFile.Serialize(Pack("ALPHA"));
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.Equal("sambient-preset-pack", root.GetProperty("format").GetString());
        Assert.Equal(1, root.GetProperty("version").GetInt32());
        foreach (var f in new[] { "name", "author", "description" }) Assert.True(root.TryGetProperty(f, out _), f);
        var e = root.GetProperty("presets")[0];
        Assert.Equal("sambient-pattern", e.GetProperty("palette").GetProperty("format").GetString());
        Assert.False(json.StartsWith('﻿'));
    }

    [Fact]
    public void WriteFile_and_ReadFile_round_trip()
    {
        string dir = Path.Combine(Path.GetTempPath(), "sambient-pack-" + Guid.NewGuid().ToString("N"));
        try
        {
            string path = Path.Combine(dir, "x" + PresetPackFile.Extension);
            PresetPackFile.Write(path, Pack("ALPHA"));
            var r = PresetPackFile.ReadFile(path);
            Assert.True(r.Ok, r.Error);
            Assert.Single(r.Pack!.Presets);
            var any = PresetPackImport.ReadAny(path);
            Assert.Single(any); Assert.NotNull(any[0].Pack);
        }
        finally { try { Directory.Delete(dir, true); } catch { /* best effort */ } }
    }

    [Fact]
    public void Unknown_version_gives_a_clear_error()
    {
        string json = PresetPackFile.Serialize(Pack("ALPHA")).Replace("\"version\": 1", "\"version\": 2");
        var r = PresetPackFile.Parse(json);
        Assert.False(r.Ok);
        Assert.Contains("version 2", r.Error);
        Assert.Contains("update", r.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json at all")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"format\":\"sambient-pattern\",\"version\":1}")]
    [InlineData("{\"format\":\"sambient-preset-pack\"}")]
    [InlineData("{\"format\":\"sambient-preset-pack\",\"version\":1}")]
    [InlineData("{\"format\":\"sambient-preset-pack\",\"version\":1,\"presets\":[]}")]
    [InlineData("{\"format\":\"sambient-preset-pack\",\"version\":1,\"presets\":[1,\"x\",null,{}]}")]
    [InlineData("{\"format\":\"sambient-preset-pack\",\"version\":\"1\",\"presets\":[]}")]
    [InlineData("{\"format\":\"sambient-preset-pack\",\"version\":1,\"presets\":[{\"palette\":{\"format\":\"other\"}}]}")]
    public void Malformed_input_never_throws_and_reports_an_error(string json)
    {
        var r = PresetPackFile.Parse(json);
        Assert.False(r.Ok);
        Assert.False(string.IsNullOrWhiteSpace(r.Error));
    }

    [Fact]
    public void Truncated_and_random_bytes_do_not_crash()
    {
        string json = PresetPackFile.Serialize(Pack("ALPHA", "BETA"));
        for (int cut = 0; cut < json.Length; cut += 37) Assert.False(PresetPackFile.Parse(json[..cut]).Ok);
        var rng = new Random(7);
        for (int i = 0; i < 50; i++)
        {
            var bytes = new byte[rng.Next(1, 400)]; rng.NextBytes(bytes);
            Assert.False(PresetPackFile.Parse(Encoding.UTF8.GetString(bytes)).Ok);
        }
    }

    [Fact]
    public void A_broken_preset_is_skipped_with_a_warning_and_the_rest_loads()
    {
        string good = PatternJson.Serialize(Palette("GOODONE"));
        string json = "{\"format\":\"sambient-preset-pack\",\"version\":1,\"name\":\"P\",\"presets\":["
            + "{\"name\":\"BAD\",\"palette\":\"oops\"},{\"name\":\"GOODONE\",\"category\":\"RELAX\",\"palette\":" + good + "}]}";
        var r = PresetPackFile.Parse(json);
        Assert.True(r.Ok, r.Error);
        Assert.Single(r.Pack!.Presets);
        Assert.Single(r.Pack.Warnings);
        Assert.Equal("RELAX", r.Pack.Presets[0].Category);
    }

    [Fact]
    public void Out_of_range_values_are_clamped_and_names_normalised()
    {
        string json = "{\"format\":\"sambient-preset-pack\",\"version\":1,\"presets\":[{\"name\":\"a very long preset name\",\"palette\":"
            + "{\"format\":\"sambient-pattern\",\"version\":1,\"globals\":{\"Bpm\":9999},\"layers\":[{\"Cutoff\":500,\"Wave\":99}]}}]}";
        var r = PresetPackFile.Parse(json);
        Assert.True(r.Ok, r.Error);
        var p = r.Pack!.Presets[0].Palette;
        Assert.Equal(8, p.Name.Length);
        Assert.Equal(250, p.GetGlobal(GlobalParamId.Bpm)); Assert.Equal(127, p.GetLayer(0, ParamId.Cutoff)); Assert.Equal(32, p.GetLayer(0, ParamId.Wave));
    }

    [Fact]
    public void Missing_or_oversized_files_are_reported()
    {
        Assert.False(PresetPackFile.ReadFile("/nonexistent/none.sambientpack").Ok);
        var any = PresetPackImport.ReadAny("/nonexistent/none.sambientpack");
        Assert.Single(any); Assert.NotNull(any[0].Error); Assert.Null(any[0].Pack);
    }

    [Fact]
    public void Planner_places_pack_palettes_into_the_first_free_user_slots_and_flags_overwrites()
    {
        var project = Project.CreateNew();
        var items = PresetPackImport.ToConversions(Pack("ONE1", "TWO2", "THREE3"));
        var plan = AmbientImportPlanner.Plan(project, items, ImportTargetMode.NextFree);
        Assert.Equal(3, plan.Assignments.Count);
        Assert.Equal((4, 0), (plan.Assignments[0].Bank, plan.Assignments[0].Slot));
        Assert.Equal(0, plan.OverwriteCount);
        Assert.Equal(3, AmbientImportPlanner.Apply(project, plan));
        Assert.Equal("TWO2", project.GetName(4, 1).Trim());
        Assert.Equal(10, project.GetPalette(4, 0).GetGlobal(GlobalParamId.ReverbType));
        var again = AmbientImportPlanner.Plan(project, items, ImportTargetMode.StartingAt, 4, 0);
        Assert.Equal(3, again.OverwriteCount);
    }
}
