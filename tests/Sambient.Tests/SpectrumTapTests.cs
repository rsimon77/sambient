using Sambient.Engine;

namespace Sambient.Tests;

public class SpectrumTapTests
{
    [Fact]
    public void Tap_returns_the_newest_window_oldest_first_across_the_ring_wrap()
    {
        var tap = new SpectrumTap();
        var block = new float[1000];
        long n = 0;
        for (int b = 0; b < 40; b++)                          // 40000 samples: wraps the 16384 ring twice
        {
            for (int i = 0; i < block.Length; i++) block[i] = n++;
            tap.Write(block);
        }
        Assert.Equal(40000, tap.Written);
        var win = new float[4096];
        Assert.True(tap.ReadLatest(win));
        for (int i = 0; i < win.Length; i++) Assert.Equal(40000 - 4096 + i, win[i]);
    }

    [Fact]
    public void Tap_reads_zero_filled_start_until_enough_samples_exist()
    {
        var tap = new SpectrumTap();
        tap.Write(new float[] { 1, 2, 3 });
        var win = new float[8];
        Assert.False(tap.ReadLatest(win));
        Assert.Equal(new float[] { 0, 0, 0, 0, 0, 1, 2, 3 }, win);
    }

    [Fact]
    public async Task Concurrent_reader_never_sees_a_torn_window()
    {
        var tap = new SpectrumTap();
        using var cts = new CancellationTokenSource();
        var writer = Task.Run(() =>
        {
            var block = new float[256]; long n = 0;
            while (!cts.IsCancellationRequested)
            {
                for (int i = 0; i < block.Length; i++) block[i] = n++ % 100000;      // a ramp: every window must be strictly consecutive (modulo keeps floats exact)
                tap.Write(block);
            }
        });
        var win = new float[2048];
        int checkedWindows = 0;
        for (int k = 0; k < 3000; k++)
        {
            if (!tap.ReadLatest(win)) { await Task.Yield(); continue; }
            for (int i = 1; i < win.Length; i++) Assert.Equal((win[i - 1] + 1) % 100000, win[i]);
            checkedWindows++;
        }
        cts.Cancel(); await writer;
        Assert.True(checkedWindows > 100);
    }

    [Fact]
    public async Task Engine_taps_carry_master_and_selected_layer_audio_with_zero_allocations()
    {
        var e = new AudioEngine(48000);
        await e.Bank.EnsureBuiltAsync(1);
        e.SetParam(0, ParamId.Wave, 1); e.SetParam(0, ParamId.Level, 100);
        e.SpectrumLayer = 0;
        e.NoteOn(0, 57, 110);
        var buf = new float[512 * 2];
        for (int i = 0; i < 20; i++) e.Render(buf, 512);
        var m = new float[2048]; var l = new float[2048];
        e.MasterTap.ReadLatest(m); e.LayerTap.ReadLatest(l);
        Assert.True(m.Max(MathF.Abs) > 0.001f, "master tap silent");
        Assert.True(l.Max(MathF.Abs) > 0.001f, "layer tap silent");
        // layer 2 is silent: its tap sees silence, the master still plays
        e.SpectrumLayer = 1;
        for (int i = 0; i < 12; i++) e.Render(buf, 512);
        e.LayerTap.ReadLatest(l);
        Assert.True(l.Max(MathF.Abs) < 1e-6f);
        e.SpectrumLayer = -1;
        for (int i = 0; i < 12; i++) e.Render(buf, 512);
        // allocation-free with the taps running (best of a few rounds: a tiered-JIT / runtime allocation on a loaded machine must not fail it)
        e.SpectrumLayer = 0;
        for (int i = 0; i < 60; i++) e.Render(buf, 512);
        long best = long.MaxValue;
        for (int round = 0; round < 5; round++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) e.Render(buf, 512);
            best = Math.Min(best, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        Assert.Equal(0, best);
    }
}
