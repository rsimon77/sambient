using Sambient.Dsp.Flux;
using Sambient.FluxTool;
using Xunit.Abstractions;

namespace Sambient.Tests;

/// <summary>
/// The FLUXY listening gate: the 12 factory sources, played through the real FLUXY voice (LOOP MED, natural onset, sample only, C3 and C4, an
/// early and a middle scan position), must be mutually distinct (1/3-octave long-term spectra at least <see cref="Distinct.MinPairDb"/> dB
/// RMS apart for every pair and condition), never near a sine in their sustained part, and must change along the scan.
/// See <see cref="Distinct"/> (also available as <c>FluxPack --distinct [--pack FILE]</c>).
/// </summary>
public class FluxDistinctnessTests
{
    private readonly ITestOutputHelper _out;
    public FluxDistinctnessTests(ITestOutputHelper output) { _out = output; }

    private static byte[] CommittedPack()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "Sambient.slnx"))) d = d.Parent;
        return File.ReadAllBytes(Path.Combine(d!.FullName, "src", "Sambient.Dsp", "Flux", "factory.bin"));
    }

    [Fact]
    public void Factory_sources_are_mutually_distinct_rich_and_evolving()
    {
        var bank = Distinct.LoadBank(CommittedPack());
        var (lev, rich) = Distinct.Measure(bank);
        foreach (var (nn, s) in Distinct.NearestNeighbours(lev).Select((n, i) => (n, i)))
            _out.WriteLine($"{FluxBank.IdOf(s + 1),-8} nearest {nn.Min,5:F1} dB ({FluxBank.IdOf(nn.Other + 1)}, {nn.Cond}), richness {100 * rich.Min(r => r[s]):F1} % min");
        var bad = Distinct.Violations(bank);
        Assert.True(bad.Count == 0, "FLUXY sources are not distinct enough:\n" + string.Join("\n", bad));
    }

    [Fact]
    public void The_gate_catches_duplicate_and_sine_like_sources()
    {
        // slot 2 = slot 1 (identical sources) and slot 3 a plain sine: both must be reported
        var committed = FluxPackFormat.Read(CommittedPack(), out _)!;
        var entries = committed.ToList();
        int i1 = entries.FindIndex(e => e.Id == "F:BOW1"), i2 = entries.FindIndex(e => e.Id == "F:BOW2"), i3 = entries.FindIndex(e => e.Id == "F:PLUCK");
        entries[i2] = entries[i1] with { Id = "F:BOW2", Name = "BOW2" };
        var sine = new short[32000 * 4];
        for (int i = 0; i < sine.Length; i++) sine[i] = (short)(0.5 * 32767 * Math.Sin(2 * Math.PI * 195.9977 * i / 32000.0));
        entries[i3] = new FluxPackEntry("F:PLUCK", "PLUCK", 55f, 32000, sine);
        var bank = Distinct.LoadBank(FluxPackFormat.Write(entries));
        var bad = Distinct.Violations(bank);
        Assert.Contains(bad, b => b.Contains("F:BOW1") && b.Contains("F:BOW2") && b.Contains("sound alike"));
        Assert.Contains(bad, b => b.Contains("F:PLUCK") && b.Contains("near a sine"));
    }
}
