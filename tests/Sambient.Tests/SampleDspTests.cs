using System.Buffers.Binary;
using System.Text;
using Sambient.Audio;
using Sambient.Dsp.Noise;

namespace Sambient.Tests;

/// <summary>Sampling milestone, non-real-time parts: resampler, WAV reader / writer, loop crossfade, normalisation, names, input ring.</summary>
public class SampleDspTests
{
    private static float[] Sine(double hz, int rate, int n, double amp = 0.5)
    {
        var a = new float[n];
        for (int i = 0; i < n; i++) a[i] = (float)(amp * Math.Sin(2 * Math.PI * hz * i / rate));
        return a;
    }

    // ------------------------------------------------------------------ resampler

    [Theory]
    [InlineData(48000)]
    [InlineData(44100)]
    [InlineData(96000)]
    [InlineData(22050)]
    public void ResamplerKeepsASineAccurate(int srcRate)
    {
        var src = Sine(1000, srcRate, srcRate);               // 1 s
        var dst = SampleDsp.Resample(src, srcRate, 32000);
        Assert.Equal(32000, dst.Length);
        double worst = 0;
        for (int j = 100; j < dst.Length - 100; j++)
            worst = Math.Max(worst, Math.Abs(dst[j] - 0.5 * Math.Sin(2 * Math.PI * 1000 * j / 32000.0)));
        Assert.True(worst < 2e-3, $"max error {worst}");
    }

    [Fact]
    public void ResamplerRemovesFrequenciesAboveTheNewNyquist()
    {
        var src = Sine(20000, 48000, 48000);                  // above 16 kHz: must not alias into the 32 kHz result
        var dst = SampleDsp.Resample(src, 48000, 32000);
        double e = 0;
        for (int j = 200; j < dst.Length - 200; j++) e += dst[j] * dst[j];
        double rms = Math.Sqrt(e / (dst.Length - 400));
        Assert.True(rms < 0.01, $"alias rms {rms}");
    }

    [Fact]
    public void ResamplerSameRateIsACopyAndUpsamplingWorks()
    {
        var src = Sine(500, 32000, 4000);
        var same = SampleDsp.Resample(src, 32000, 32000);
        Assert.Equal(src, same);
        Assert.NotSame(src, same);
        var up = SampleDsp.Resample(Sine(500, 16000, 8000), 16000, 32000);
        Assert.Equal(16000, up.Length);
        Assert.True(Math.Abs(up[4000] - 0.5 * Math.Sin(2 * Math.PI * 500 * 4000 / 32000.0)) < 2e-3);
    }

    // ------------------------------------------------------------------ WAV parsing

    internal static byte[] MakeWav(int rate, int channels, int bits, bool isFloat, float[][] data, Action<MemoryStream>? extraBeforeData = null,
        bool extensible = false, uint? dataSizeOverride = null)
    {
        int frames = data[0].Length;
        int bytesPer = bits / 8;
        using var ms = new MemoryStream();
        void Tag(string t) => ms.Write(Encoding.ASCII.GetBytes(t));
        void U32(uint v) { var b = new byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(b, v); ms.Write(b); }
        void U16(ushort v) { var b = new byte[2]; BinaryPrimitives.WriteUInt16LittleEndian(b, v); ms.Write(b); }
        Tag("RIFF"); U32(0); Tag("WAVE");
        Tag("fmt "); U32(extensible ? 40u : 16u);
        U16(extensible ? (ushort)0xFFFE : (ushort)(isFloat ? 3 : 1)); U16((ushort)channels); U32((uint)rate);
        U32((uint)(rate * channels * bytesPer)); U16((ushort)(channels * bytesPer)); U16((ushort)bits);
        if (extensible)
        {
            U16(22); U16((ushort)bits); U32(3);
            U16(isFloat ? (ushort)3 : (ushort)1); ms.Write(new byte[14]);
        }
        extraBeforeData?.Invoke(ms);
        Tag("data"); U32(dataSizeOverride ?? (uint)(frames * channels * bytesPer));
        for (int i = 0; i < frames; i++)
            for (int c = 0; c < channels; c++)
            {
                float v = data[Math.Min(c, data.Length - 1)][i];
                switch (bits)
                {
                    case 8: ms.WriteByte((byte)(Math.Round(v * 127) + 128)); break;
                    case 16: { var b = new byte[2]; BinaryPrimitives.WriteInt16LittleEndian(b, (short)Math.Round(v * 32767)); ms.Write(b); break; }
                    case 24:
                    {
                        int x = (int)Math.Round(v * 8388607);
                        ms.WriteByte((byte)x); ms.WriteByte((byte)(x >> 8)); ms.WriteByte((byte)(x >> 16));
                        break;
                    }
                    case 32 when isFloat: { var b = new byte[4]; BinaryPrimitives.WriteSingleLittleEndian(b, v); ms.Write(b); break; }
                    case 32: { var b = new byte[4]; BinaryPrimitives.WriteInt32LittleEndian(b, (int)Math.Round(v * 2147483647.0)); ms.Write(b); break; }
                    case 64: { var b = new byte[8]; BinaryPrimitives.WriteDoubleLittleEndian(b, v); ms.Write(b); break; }
                }
            }
        var all = ms.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(all.AsSpan(4), (uint)(all.Length - 8));
        return all;
    }

    [Theory]
    [InlineData(8, false, 1.5e-2)]
    [InlineData(16, false, 1e-4)]
    [InlineData(24, false, 1e-6)]
    [InlineData(32, false, 1e-8)]
    [InlineData(32, true, 1e-9)]
    [InlineData(64, true, 1e-9)]
    public void ParsesAllSampleFormatsStereo(int bits, bool isFloat, double tol)
    {
        var l = Sine(300, 44100, 1000, 0.6); var r = Sine(450, 44100, 1000, 0.3);
        var res = WavFile.Parse(MakeWav(44100, 2, bits, isFloat, [l, r]));
        Assert.True(res.Ok, res.Error);
        Assert.Equal(44100, res.Data!.SampleRate);
        Assert.Equal(1000, res.Data.Frames);
        Assert.False(res.Data.IsMono);
        for (int i = 0; i < 1000; i += 37)
        {
            Assert.True(Math.Abs(res.Data.Left[i] - l[i]) <= tol + 1e-7, $"L {bits} {i}");
            Assert.True(Math.Abs(res.Data.Right[i] - r[i]) <= tol + 1e-7, $"R {bits} {i}");
        }
    }

    [Fact]
    public void MonoFileSharesOneChannelArrayAndExtensibleHeaderIsUnderstood()
    {
        var m = Sine(200, 22050, 500);
        var res = WavFile.Parse(MakeWav(22050, 1, 16, false, [m]));
        Assert.True(res.Ok);
        Assert.True(res.Data!.IsMono);
        var ext = WavFile.Parse(MakeWav(48000, 2, 24, false, [m, m], extensible: true));
        Assert.True(ext.Ok, ext.Error);
        Assert.Equal(48000, ext.Data!.SampleRate);
        var extF = WavFile.Parse(MakeWav(48000, 1, 32, true, [m], extensible: true));
        Assert.True(extF.Ok, extF.Error);
        Assert.True(Math.Abs(extF.Data!.Left[100] - m[100]) < 1e-6);
    }

    [Fact]
    public void ChunkWalkingSkipsUnknownAndOddSizedChunks()
    {
        var m = Sine(200, 32000, 400);
        var wav = MakeWav(32000, 1, 16, false, [m], ms =>
        {
            ms.Write(Encoding.ASCII.GetBytes("LIST")); ms.Write([5, 0, 0, 0]); ms.Write([1, 2, 3, 4, 5, 0]);   // odd size 5 + pad byte
            ms.Write(Encoding.ASCII.GetBytes("bext")); ms.Write([2, 0, 0, 0]); ms.Write([9, 9]);
        });
        var res = WavFile.Parse(wav);
        Assert.True(res.Ok, res.Error);
        Assert.Equal(400, res.Data!.Frames);
        Assert.True(Math.Abs(res.Data.Left[50] - m[50]) < 1e-4);
    }

    [Fact]
    public void TruncatedDataIsReadAsFarAsItGoes()
    {
        var m = Sine(200, 32000, 1000);
        var wav = MakeWav(32000, 1, 16, false, [m]);
        var cut = wav.AsSpan(0, wav.Length - 1001).ToArray();          // chop off 500.5 frames (odd byte count: partial frame dropped)
        var res = WavFile.Parse(cut);
        Assert.True(res.Ok, res.Error);
        Assert.Equal(499, res.Data!.Frames);
        var streamed = WavFile.Parse(MakeWav(32000, 1, 16, false, [m], dataSizeOverride: 0xFFFFFFFF));
        Assert.True(streamed.Ok);
        Assert.Equal(1000, streamed.Data!.Frames);
    }

    [Fact]
    public void OnlyTheFirstEightSecondsAreDecoded()
    {
        var m = new float[10 * 8000];
        var res = WavFile.Parse(MakeWav(8000, 1, 16, false, [m]));
        Assert.True(res.Ok);
        Assert.Equal(8 * 8000, res.Data!.Frames);
    }

    [Fact]
    public void MalformedFilesGiveMessagesNotExceptions()
    {
        Assert.False(WavFile.Parse(Array.Empty<byte>()).Ok);
        Assert.False(WavFile.Parse(new byte[11]).Ok);
        Assert.Contains("RIFF", WavFile.Parse(Encoding.ASCII.GetBytes("NOTAWAVEFILEATALL")).Error);
        var good = MakeWav(32000, 1, 16, false, [Sine(100, 32000, 100)]);

        var noWave = (byte[])good.Clone(); noWave[8] = (byte)'X';
        Assert.False(WavFile.Parse(noWave).Ok);

        Assert.Contains("fmt", WavFile.Parse(good.AsSpan(0, 20)).Error);                 // truncated inside fmt
        Assert.Contains("data", WavFile.Parse(good.AsSpan(0, 36)).Error);                // no data chunk
        var empty = MakeWav(32000, 1, 16, false, [new float[0]]);
        Assert.False(WavFile.Parse(empty).Ok);

        var adpcm = (byte[])good.Clone(); adpcm[20] = 2;                                  // format tag 2 = MS ADPCM
        Assert.Contains("encoding", WavFile.Parse(adpcm).Error);
        var zeroCh = (byte[])good.Clone(); zeroCh[22] = 0;
        Assert.Contains("channel", WavFile.Parse(zeroCh).Error);
        var badRate = (byte[])good.Clone(); BinaryPrimitives.WriteUInt32LittleEndian(badRate.AsSpan(24), 5);
        Assert.Contains("rate", WavFile.Parse(badRate).Error);
        var bad12 = (byte[])good.Clone(); bad12[34] = 12;
        Assert.Contains("bit depth", WavFile.Parse(bad12).Error);

        // fuzz: random corruption never throws
        var rng = new Random(7);
        for (int k = 0; k < 300; k++)
        {
            var f = (byte[])good.Clone();
            for (int j = 0; j < 4; j++) f[rng.Next(f.Length)] = (byte)rng.Next(256);
            var cut = f.AsSpan(0, rng.Next(f.Length + 1)).ToArray();
            _ = WavFile.Parse(cut);
        }
    }

    [Fact]
    public void FileLevelReadAndSizeCap()
    {
        string dir = Path.Combine(Path.GetTempPath(), "sambient-wav-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var missing = WavFile.Read(Path.Combine(dir, "nope.wav"));
            Assert.False(missing.Ok);
            string p = Path.Combine(dir, "a.wav");
            File.WriteAllBytes(p, MakeWav(32000, 1, 16, false, [Sine(100, 32000, 640)]));
            var (s, err) = WavFile.Import(p, new SampleProcessing("test", 0f, CrossfadeCurve.Exp, true));
            Assert.Null(err);
            Assert.Equal(640, s!.Length);
            Assert.Equal("TEST", s.Name);
            var (none, err2) = WavFile.Import(Path.Combine(dir, "junk.wav"), new SampleProcessing("x"));
            Assert.Null(none); Assert.NotNull(err2);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void ExportThenImportRoundTrips()
    {
        var s = new NoiseSample("RAIN", 32000, Sine(300, 32000, 3000, 0.7), Sine(500, 32000, 3000, 0.4));
        var pcm = WavFile.Parse(WavFile.ToBytes(s));
        Assert.True(pcm.Ok, pcm.Error);
        Assert.Equal(32000, pcm.Data!.SampleRate);
        for (int i = 0; i < 3000; i += 41)
        {
            Assert.True(Math.Abs(pcm.Data.Left[i] - s.Left[i]) < 1.1e-4);
            Assert.True(Math.Abs(pcm.Data.Right[i] - s.Right[i]) < 1.1e-4);
        }
        var f32 = WavFile.Parse(WavFile.ToBytes(s, float32: true));
        Assert.Equal(s.Left[123], f32.Data!.Left[123]);
    }

    [Fact]
    public void ImportResamplesTo32kAndHonoursProcessing()
    {
        var m = Sine(440, 48000, 48000 * 3, 0.2);
        var s = SampleDsp.Build(m, m, 48000, new SampleProcessing("pad", 1f, CrossfadeCurve.Line, true));
        Assert.Equal(32000, s.SampleRate);
        Assert.Equal(3 * 32000 - 32000, s.Length);                         // 3 s minus the 1 s crossfade
        float peak = 0; foreach (var v in s.Left) peak = Math.Max(peak, Math.Abs(v));
        Assert.Equal(SampleDsp.NormalizeTarget, peak, 3);
        var long12 = SampleDsp.Build(new float[48000 * 12], new float[48000 * 12], 48000, new SampleProcessing("x"));
        Assert.Equal(SampleDsp.MaxFrames, long12.Length);
    }

    // ------------------------------------------------------------------ crossfade / normalise / names

    [Theory]
    [InlineData(CrossfadeCurve.Exp)]
    [InlineData(CrossfadeCurve.Line)]
    public void CrossfadeMakesTheLoopSeamContinuous(CrossfadeCurve curve)
    {
        const int fs = 32000;
        var a = Sine(437.3, fs, 3 * fs, 0.8);                    // does not fit the loop length: a hard loop would click
        var (l, r) = SampleDsp.ApplyLoopCrossfade(a, a, fs, curve);
        Assert.Equal(2 * fs, l.Length);
        double maxStep = 0;
        for (int i = 1; i < l.Length; i++) maxStep = Math.Max(maxStep, Math.Abs(l[i] - l[i - 1]));
        double seam = Math.Abs(l[0] - l[^1]);
        Assert.True(seam <= maxStep * 1.05 + 1e-6, $"seam {seam} vs max sample step {maxStep}");
        Assert.Equal(l, r);
        // without the crossfade the same material has a large jump
        double hard = Math.Abs(a[0] - a[2 * fs - 1]);
        Assert.True(hard > 5 * maxStep);
        // input untouched
        Assert.Equal(3 * fs, a.Length);
    }

    [Fact]
    public void ExpCrossfadeKeepsPowerLineDipsForUncorrelatedMaterial()
    {
        const int fs = 32000;
        var rng = new Random(3);
        var a = new float[4 * fs]; for (int i = 0; i < a.Length; i++) a[i] = (float)(rng.NextDouble() * 2 - 1);
        double Rms(float[] x, int from, int len) { double e = 0; for (int i = from; i < from + len; i++) e += x[i] * x[i]; return Math.Sqrt(e / len); }
        var (exp, _) = SampleDsp.ApplyLoopCrossfade(a, a, 2 * fs, CrossfadeCurve.Exp);
        var (lin, _) = SampleDsp.ApplyLoopCrossfade(a, a, 2 * fs, CrossfadeCurve.Line);
        double outside = Rms(a, 0, fs);
        // the middle of the faded region (centre 0.25 s window of the 2 s crossfade)
        double eMid = Rms(exp, fs - 4000, 8000), lMid = Rms(lin, fs - 4000, 8000);
        Assert.InRange(eMid / outside, 0.93, 1.07);
        Assert.True(lMid / outside < 0.78, $"linear fade ratio {lMid / outside}");
    }

    [Fact]
    public void CrossfadeLengthIsClampedToHalfTheSample()
    {
        var a = Sine(100, 32000, 1000);
        var (l, _) = SampleDsp.ApplyLoopCrossfade(a, a, 99999, CrossfadeCurve.Exp);
        Assert.Equal(500, l.Length);
        var (z, _) = SampleDsp.ApplyLoopCrossfade(a, a, 0, CrossfadeCurve.Exp);
        Assert.Equal(1000, z.Length);
    }

    [Fact]
    public void NormalizeScalesBothChannelsByOneGainAndLeavesSilenceAlone()
    {
        var l = new float[] { 0.1f, -0.2f, 0.05f }; var r = new float[] { 0.4f, 0.1f, -0.05f };
        float g = SampleDsp.Normalize(l, r);
        Assert.Equal(SampleDsp.NormalizeTarget / 0.4f, g, 4);
        Assert.Equal(SampleDsp.NormalizeTarget, r[0], 5);
        Assert.Equal(-0.2f * g, l[1], 5);
        var z = new float[8]; var z2 = new float[8];
        Assert.Equal(1f, SampleDsp.Normalize(z, z2));
        Assert.All(z, v => Assert.Equal(0f, v));
    }

    [Theory]
    [InlineData("rain", "RAIN")]
    [InlineData("ab", "AB__")]
    [InlineData("  a very long name  ", "A VERY L")]
    [InlineData("", "SMPL")]
    [InlineData("kické", "KICK_")]
    public void SampleNamesAreFourToEightCharacters(string input, string expected)
    {
        string n = SampleNames.Normalize(input);
        Assert.Equal(expected, n);
        Assert.InRange(n.Length, 4, 8);
    }

    // ------------------------------------------------------------------ input ring

    [Fact]
    public void InputRingWrapsAroundAndKeepsOrder()
    {
        var ring = new InputRing(256, 0, 256);
        var rd = new float[2 * 100];
        long next = 0, expect = 0;
        for (int round = 0; round < 40; round++)
        {
            var w = new float[2 * 100];
            for (int i = 0; i < 100; i++) { w[2 * i] = next; w[2 * i + 1] = -next; next++; }
            Assert.Equal(100, ring.Write(w, 100));
            Assert.True(ring.Read(rd, 100));
            for (int i = 0; i < 100; i++) { Assert.Equal(expect, rd[2 * i]); Assert.Equal(-expect, rd[2 * i + 1]); expect++; }
        }
        Assert.Equal(0, ring.Underruns);
    }

    [Fact]
    public void InputRingPrimesUnderrunsAndSkipsAhead()
    {
        var ring = new InputRing(1024, prefillFrames: 200, highWaterFrames: 600);
        var buf = new float[2 * 64];
        var ones = new float[2 * 64]; Array.Fill(ones, 1f);
        ring.Write(ones, 64);
        Assert.False(ring.Read(buf, 64));                      // below prefill: silence, nothing consumed
        Assert.Equal(64, ring.Available);
        for (int i = 0; i < 3; i++) ring.Write(ones, 64);      // 256 queued
        Assert.True(ring.Read(buf, 64));
        Assert.Equal(1f, buf[0]);
        for (int i = 0; i < 5; i++) ring.Write(ones, 64);      // 192 + 320 = 512 queued ... then more than the high-water mark
        ring.Write(ones, 64); ring.Write(ones, 64);
        Assert.True(ring.Read(buf, 64));
        Assert.True(ring.Skips >= 1);
        Assert.True(ring.Available < 600);
        // drain: underrun answers with silence and re-primes
        while (ring.Read(buf, 64)) { }
        Assert.True(ring.Underruns >= 1);
        Assert.Equal(0f, buf[0]);
        // overrun: writing past capacity drops the excess
        var big = new float[2 * 2000];
        var small = new InputRing(256, 0, 256);
        Assert.Equal(256, small.Write(big, 2000));
        Assert.Equal(1744, small.Overruns);
    }
}
