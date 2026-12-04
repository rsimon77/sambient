using System.Diagnostics;
using System.Globalization;
using Sambient.Dsp.Flux;
using Sambient.FluxTool;

// Sambient.FluxPack: renders the 12 FLUXY factory sources from code and writes src/Sambient.Dsp/Flux/factory.bin. Usage:
//   FluxPack                      write factory.bin next to the Dsp sources (reproducible byte for byte)
//   FluxPack --out FILE           write the pack to FILE
//   FluxPack --report [--only N]  print level / pitch / analyser metrics per source (does not write the pack)
//   FluxPack --demo DIR           render a C3-C5 phrase (NN-NAME.wav) and a held chord (NN-NAME-chord.wav) per source through the FLUXY voice (LOOP MED, natural onset, slow scan)
//   FluxPack --distinct [--pack FILE] [--gate] [--matrix] [--levels]   distinctness of the sources as played through the engine (see Distinct.cs)
//   FluxPack --wav DIR            additionally dump each source as WAV for listening (use a temp dir: WAVs are never committed)
var inv = CultureInfo.InvariantCulture;
string? Opt(string name) { int i = Array.IndexOf(args, "--" + name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
bool Flag(string name) => args.Contains("--" + name);

string RepoRoot()
{
    var d = new DirectoryInfo(AppContext.BaseDirectory);
    while (d != null && !File.Exists(Path.Combine(d.FullName, "Sambient.slnx"))) d = d.Parent;
    return d?.FullName ?? Directory.GetCurrentDirectory();
}

if (Flag("distinct"))
{
    // distinctness of the sources as played through the engine; --pack FILE scores any pack, default = the generator's output
    byte[] bytes = Opt("pack") is { } pf ? File.ReadAllBytes(pf) : FluxFactory.BuildPack();
    var bank = Distinct.LoadBank(bytes);
    var (lev, rich) = Distinct.Measure(bank);
    var nn = Distinct.NearestNeighbours(lev);
    Console.WriteLine("source   nearest(dB)  neighbour  condition  | richness % per condition (" + string.Join(", ", Distinct.Conds.Select(c => c.Name)) + ")");
    for (int s = 0; s < nn.Length; s++)
        Console.WriteLine($"{FluxBank.IdOf(s + 1)![2..],-8} {nn[s].Min,9:F1}    {FluxBank.IdOf(nn[s].Other + 1)![2..],-9} {nn[s].Cond,-9}  | " +
            string.Join("  ", Enumerable.Range(0, Distinct.Conds.Length).Select(c => (100 * rich[c][s]).ToString("F1", inv).PadLeft(6))));
    Console.WriteLine("scan evolution (distance early vs mid scan position, dB):  C3 / C4");
    for (int s = 0; s < nn.Length; s++)
        Console.WriteLine($"{FluxBank.IdOf(s + 1)![2..],-8} {Distinct.Distance(lev[0][s], lev[1][s]),6:F1} {Distinct.Distance(lev[2][s], lev[3][s]),6:F1}");
    if (Flag("gate"))
    {
        var v = Distinct.Violations(bank);
        Console.WriteLine($"gate (pair >= {Distinct.MinPairDb} dB, richness >= {Distinct.MinRichnessPercent} %, evolution >= {Distinct.MinEvolutionDb} dB): " + (v.Count == 0 ? "PASS" : $"FAIL, {v.Count} violations"));
        foreach (var x in v) Console.WriteLine("  " + x);
    }
    if (Flag("levels"))
        for (int c = 0; c < Distinct.Conds.Length; c++)
        {
            Console.WriteLine("band levels (dB, mean removed), " + Distinct.Conds[c].Name + "; bands " + string.Join(" ", Enumerable.Range(0, Distinct.Bands).Select(b => ((int)Distinct.BandCentre(b)).ToString())));
            for (int a = 0; a < nn.Length; a++)
                Console.WriteLine($"{FluxBank.IdOf(a + 1)![2..],-7}" + string.Join("", lev[c][a].Select(v => ((int)Math.Round(v)).ToString().PadLeft(4))));
        }
    if (Flag("matrix"))
        for (int c = 0; c < Distinct.Conds.Length; c++)
        {
            Console.WriteLine("pairwise distances, " + Distinct.Conds[c].Name);
            for (int a = 0; a < nn.Length; a++)
                Console.WriteLine($"{FluxBank.IdOf(a + 1)![2..],-7}" + string.Join(" ", Enumerable.Range(0, nn.Length).Select(b => Distinct.Distance(lev[c][a], lev[c][b]).ToString("F1", inv).PadLeft(5))));
        }
    return 0;
}

var sw = Stopwatch.StartNew();
var (entries, audio) = FluxFactory.Build(Opt("only"));
Console.WriteLine($"rendered {entries.Count} sources in {sw.ElapsedMilliseconds} ms");

if (Opt("wav") is { } wavDir)
{
    Directory.CreateDirectory(wavDir);
    for (int i = 0; i < entries.Count; i++) Kit.WriteWav(Path.Combine(wavDir, entries[i].Name + ".wav"), audio[i]);
}

if (Opt("demo") is { } demoDir)
{
    Directory.CreateDirectory(demoDir);
    var bank = new FluxBank();
    bank.LoadFactoryAsync().GetAwaiter().GetResult();
    var lines = new string[12];
    Parallel.For(1, 13, slot =>
    {
        string n = $"{slot:00}-{FluxBank.IdOf(slot)![2..]}";
        var (pk, rm) = Demo.RenderPhrase(bank, slot, Path.Combine(demoDir, n + ".wav"));
        var (pk2, rm2) = Demo.RenderChord(bank, slot, Path.Combine(demoDir, n + "-chord.wav"));
        lines[slot - 1] = $"{n,-9} phrase peak {pk,6:F1} rms {rm,6:F1} dBFS | chord peak {pk2,6:F1} rms {rm2,6:F1} dBFS";
    });
    foreach (var l in lines) Console.WriteLine(l);
    Console.WriteLine("demos -> " + demoDir);
    return 0;
}

if (Flag("report"))
{
    Console.WriteLine("name    root  len(s)  peak(dBFS) rms(dBFS)   dc     detRoot  pitched  cents  bytes  analyse(ms)");
    for (int i = 0; i < entries.Count; i++)
    {
        var e = entries[i]; var x = FluxPackFormat.ToFloat(e.Pcm);
        double peak = x.Max(Math.Abs), rms = Math.Sqrt(x.Select(v => (double)v * v).Average()), dc = x.Average(v => (double)v);
        var t = Stopwatch.StartNew();
        bool ok = FluxAnalyzer.TryBuild(x, e.SampleRate, e.Id, e.Name, null, out var src, out var err);
        long ms = t.ElapsedMilliseconds;
        string det = ok ? src!.RootMidi.ToString("F2", inv) : "FAIL " + err;
        string cents = ok && src!.Pitched ? (100.0 * (src.RootMidi - e.RootMidi)).ToString("F1", inv) : "-";
        Console.WriteLine($"{e.Name,-7} {e.RootMidi,4:F0} {x.Length / (double)e.SampleRate,7:F2} {20 * Math.Log10(peak),10:F1} {20 * Math.Log10(rms),9:F1} {dc,8:F5} {det,8} {(ok && src!.Pitched ? "yes" : "no"),8} {cents,6} {e.Pcm.Length * 2,7} {ms,6}");
    }
    Console.WriteLine("RMS envelope (dB re peak) every 0.25 s, and share of energy above 5 kHz:");
    for (int i = 0; i < entries.Count; i++)
    {
        var x = FluxPackFormat.ToFloat(entries[i].Pcm);
        var env = new List<string>();
        for (int a = 0; a + 8000 <= x.Length; a += 8000)
        {
            double e = 0; for (int j = 0; j < 8000; j++) e += x[a + j] * (double)x[a + j];
            env.Add((10 * Math.Log10(e / 8000 / 0.5 + 1e-12)).ToString("F0", inv));
        }
        var hp = Sambient.FluxTool.Biquad.HighPass(Kit.Rate, 5000, 0.7071); double eh = 0, et = 0;
        foreach (float v in x) { double h = hp.Tick(v); eh += h * h; et += v * (double)v; }
        Console.WriteLine($"{entries[i].Name,-7} hf {100 * eh / et,5:F2}%  " + string.Join(" ", env));
    }
    return 0;
}

if (Flag("spectrum"))
{
    for (int i = 0; i < entries.Count; i++)
    {
        var x = FluxPackFormat.ToFloat(entries[i].Pcm);
        Console.WriteLine(entries[i].Name + " (root " + entries[i].RootMidi + ")");
        foreach (double t0 in new[] { 0.3, 1.2, 2.2, 3.0 })
        {
            int a = (int)(t0 * Kit.Rate); const int N = 4096; if (a + N > x.Length) continue;
            var mag = new double[N / 2];
            for (int k = 1; k < N / 2; k++)
            {
                if (k * (double)Kit.Rate / N > 9000) break;
                double re = 0, im = 0;
                for (int j = 0; j < N; j++) { double v = x[a + j] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * j / N)); double ph = 2 * Math.PI * k * j / N; re += v * Math.Cos(ph); im -= v * Math.Sin(ph); }
                mag[k] = Math.Sqrt(re * re + im * im);
            }
            double mx = mag.Max(), cen = 0, tot = 0;
            for (int k = 1; k < N / 2; k++) { cen += mag[k] * mag[k] * k; tot += mag[k] * mag[k]; }
            var pk = new List<(double f, double db)>();
            for (int k = 2; k < N / 2 - 1; k++) if (mag[k] > mag[k - 1] && mag[k] >= mag[k + 1] && mag[k] > mx * 0.05) pk.Add((k * (double)Kit.Rate / N, 20 * Math.Log10(mag[k] / mx)));
            Console.WriteLine($"  t={t0:F1}s centroid {cen / tot * Kit.Rate / N,6:F0} Hz  peaks: " + string.Join(" ", pk.Take(16).Select(q => $"{q.f:F0}/{q.db:F0}")));
        }
    }
    return 0;
}

byte[] pack = FluxPackFormat.Write(entries);
string path = Opt("out") ?? Path.Combine(RepoRoot(), "src", "Sambient.Dsp", "Flux", "factory.bin");
if (Opt("only") != null) { Console.Error.WriteLine("--only is for --report / --wav; the pack needs all sources"); return 2; }
File.WriteAllBytes(path, pack);
Console.WriteLine($"{entries.Count} sources -> {path} ({pack.Length / 1024} KB)");
return 0;
