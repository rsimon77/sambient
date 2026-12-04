using Sambient.Dsp;
using Sambient.Dsp.Flux;
using Sambient.Dsp.Wavetables;
using Sambient.Engine;

namespace Sambient.FluxTool;

/// <summary>Offline listening demos: a C3-C5 phrase played through the real FLUXY voice (slow triangle scan), rendered to memory and written as WAV.</summary>
public static class Demo
{
    private const int Fs = 48000;

    public static (double PeakDb, double RmsDb) Render(FluxBank bank, int slot, string path, double seconds = 6.5)
    {
        var waves = new WavetableBank(); waves.EnsureBuiltAsync(1).GetAwaiter().GetResult();
        var p = new ParameterStore();
        p.Set(0, ParamId.Structure, (float)Structure.Flux);
        p.Set(0, ParamId.Wave, 1);
        p.Set(0, ParamId.FluxSource, slot);
        p.Set(0, ParamId.FilterType, 0);
        p.Set(0, ParamId.Balance, 20f);            // mostly the source, a little sub
        p.Set(0, ParamId.Harmonic, 30f);
        p.Set(0, ParamId.ModDepth, 70f);           // slow triangle scan through the slices
        p.Set(0, ParamId.ModShape, (float)LfoShape.Triangle);
        p.Set(0, ParamId.ModRate, 38f);
        p.Set(0, ParamId.Level, 100f);
        var e = new AudioEngine(Fs, p, waves, flux: bank);

        // phrase: (note, start s, end s)
        (int note, double on, double off)[] phrase =
            [(48, 0.0, 1.9), (55, 1.2, 3.1), (60, 2.4, 4.3), (64, 3.5, 5.0), (67, 4.2, 5.6), (72, 4.9, 5.9)];
        int frames = (int)(seconds * Fs);
        var outp = new float[frames * 2]; var buf = new float[512 * 2];
        var on = new bool[phrase.Length];
        for (int done = 0; done < frames; done += 512)
        {
            double t = done / (double)Fs;
            for (int i = 0; i < phrase.Length; i++)
            {
                if (!on[i] && t >= phrase[i].on) { e.NoteOn(0, phrase[i].note, 100); on[i] = true; }
                if (on[i] && t >= phrase[i].off) { e.NoteOff(0, phrase[i].note); on[i] = false; phrase[i].off = double.MaxValue; }
            }
            Array.Clear(buf); e.Render(buf, 512);
            Array.Copy(buf, 0, outp, done * 2, Math.Min(buf.Length, outp.Length - done * 2));
        }
        // 0.3 s fade-out at the end, then write 16-bit stereo
        int fade = (int)(0.3 * Fs);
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
}
