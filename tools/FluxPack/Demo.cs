using Sambient.Dsp;
using Sambient.Dsp.Flux;
using Sambient.Dsp.Wavetables;
using Sambient.Engine;

namespace Sambient.FluxTool;

/// <summary>
/// Offline listening demos through the real FLUXY voice (engine, no audio device): LOOP MED, natural onset on, mostly the sample (a little sub),
/// a slow triangle scan through the slices. <see cref="RenderPhrase"/> plays a short C3..C5 melody, <see cref="RenderChord"/> holds a chord.
/// Both write a 16-bit stereo WAV (never committed) and return its peak / rms in dBFS.
/// </summary>
public static class Demo
{
    private const int Fs = 48000;

    private static AudioEngine Engine(FluxBank bank, int slot)
    {
        var waves = new WavetableBank(); waves.EnsureBuiltAsync(1).GetAwaiter().GetResult();
        var p = new ParameterStore();
        p.Set(0, ParamId.Structure, (float)Structure.Flux);
        p.Set(0, ParamId.Wave, 1);
        p.Set(0, ParamId.FluxSource, slot);
        p.Set(0, ParamId.FluxLoop, 1);              // MED: 150 ms loops keep vibrato, beating and breath
        p.Set(0, ParamId.FluxOnset, 1);             // the source's own attack
        p.Set(0, ParamId.FilterType, 0);
        p.Set(0, ParamId.Attack, 6f);
        p.Set(0, ParamId.Release, 70f);
        p.Set(0, ParamId.Balance, 20f);             // mostly the source, a little sub
        p.Set(0, ParamId.Harmonic, 30f);
        p.Set(0, ParamId.ModDepth, 70f);            // slow triangle scan through the slices
        p.Set(0, ParamId.ModShape, (float)LfoShape.Triangle);
        p.Set(0, ParamId.ModRate, 34f);
        p.Set(0, ParamId.Level, 100f);
        return new AudioEngine(Fs, p, waves, flux: bank);
    }

    private static (double PeakDb, double RmsDb) Play(AudioEngine e, (int Note, double On, double Off)[] notes, double seconds, string path)
    {
        int frames = (int)(seconds * Fs);
        var outp = new float[frames * 2]; var buf = new float[512 * 2];
        var on = new bool[notes.Length]; var done = new bool[notes.Length];
        for (int pos = 0; pos < frames; pos += 512)
        {
            double t = pos / (double)Fs;
            for (int i = 0; i < notes.Length; i++)
            {
                if (!on[i] && !done[i] && t >= notes[i].On) { e.NoteOn(0, notes[i].Note, 100); on[i] = true; }
                if (on[i] && t >= notes[i].Off) { e.NoteOff(0, notes[i].Note); on[i] = false; done[i] = true; }
            }
            Array.Clear(buf); e.Render(buf, 512);
            Array.Copy(buf, 0, outp, pos * 2, Math.Min(buf.Length, outp.Length - pos * 2));
        }
        int fade = (int)(0.3 * Fs);                // 0.3 s fade-out at the end
        for (int i = 0; i < fade; i++) { float g = (float)i / fade; int k = (frames - 1 - i) * 2; outp[k] *= g; outp[k + 1] *= g; }
        using var f = File.Create(path); using var w = new BinaryWriter(f);
        int bytes = outp.Length * 2;
        w.Write("RIFF"u8.ToArray()); w.Write(36 + bytes); w.Write("WAVEfmt "u8.ToArray());
        w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(Fs); w.Write(Fs * 4); w.Write((short)4); w.Write((short)16);
        w.Write("data"u8.ToArray()); w.Write(bytes);
        foreach (float v in outp) w.Write((short)Math.Clamp((int)Math.Round(v * 32767.0), -32767, 32767));
        double peak = outp.Max(Math.Abs), rms = Math.Sqrt(outp.Average(v => (double)v * v));
        return (20 * Math.Log10(peak), 20 * Math.Log10(rms));
    }

    /// <summary>A 9 s melody from C3 up to C5 and back (a little overlapped, legato phrasing).</summary>
    public static (double PeakDb, double RmsDb) RenderPhrase(FluxBank bank, int slot, string path)
    {
        // (note, start s, end s)
        (int Note, double On, double Off)[] phrase =
        [
            (48, 0.0, 1.6), (55, 1.5, 2.8), (64, 2.7, 3.6), (60, 3.5, 4.3), (62, 4.2, 4.9), (67, 4.8, 5.7),
            (72, 5.6, 7.2), (64, 7.1, 7.9), (60, 7.8, 8.8),
        ];
        return Play(Engine(bank, slot), phrase, 9.4, path);
    }

    /// <summary>A held C major 9 chord (C3 G3 E4 B4 D5) for 6 s, staggered entries, the scan moving slowly through the source.</summary>
    public static (double PeakDb, double RmsDb) RenderChord(FluxBank bank, int slot, string path)
    {
        (int Note, double On, double Off)[] chord = [(48, 0.0, 5.2), (55, 0.25, 5.2), (64, 0.5, 5.2), (71, 0.75, 5.2), (74, 1.0, 5.2)];
        return Play(Engine(bank, slot), chord, 6.2, path);
    }
}
