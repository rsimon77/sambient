using Sambient.Engine;

namespace Sambient.Tests;

/// <summary>The lock-free level taps of the FX chain view: plausible values, decay, no allocation.</summary>
public class EngineMeterTests
{
    private static SeqRig Rig(int reverbType = 1)
    {
        var r = new SeqRig(waitForWaves: true);
        r.Engine.SetGlobal(GlobalParamId.ReverbType, reverbType);
        r.Engine.SetGlobal(GlobalParamId.ReverbMix, 60);
        return r;
    }

    [Fact]
    public void LayerMeters_FollowTheSoundingLayer_AndTheSendsFollowTheSendKnobs()
    {
        using var r = Rig();
        r.Engine.SetParam(0, ParamId.ReverbSend, 100);
        r.Engine.SetParam(0, ParamId.ShimmerSend, 0);
        r.Engine.NoteOn(0, 60, 110);
        r.Render(24000);
        var m = r.Engine.Meters;
        Assert.True(m.Peak(MeterId.Layer1) > 0.001f, $"layer 1 {m.Peak(MeterId.Layer1)}");
        Assert.Equal(0f, m.Peak(MeterId.Layer2));
        Assert.Equal(0f, m.Peak(MeterId.Layer3));
        Assert.Equal(0f, m.Peak(MeterId.Layer4));
        Assert.True(m.Peak(MeterId.SendReverb) > 0.001f);
        Assert.Equal(0f, m.Peak(MeterId.SendShimmer), 6);
        Assert.True(m.Peak(MeterId.ReverbWet) > 0f);
        Assert.True(m.Peak(MeterId.VolumeOut) >= r.Engine.PeakLeft - 1e-6f);
        Assert.InRange(m.Peak(MeterId.VolumeOut), 0f, 8f);
    }

    [Fact]
    public void PatternLevelZero_SilencesThePatternMeter_AndPostRoutingKeepsFxTails()
    {
        using var r = Rig();
        r.Engine.SetGlobal(GlobalParamId.FxRouting, 0);          // POST
        r.Engine.SetGlobal(GlobalParamId.FxType, 1);
        r.Engine.SetGlobal(GlobalParamId.PatternLevel, 0);
        r.Engine.NoteOn(0, 60, 110);
        r.Render(48000);
        var m = r.Engine.Meters;
        Assert.True(m.Peak(MeterId.PatternOut) < 1e-4f, $"{m.Peak(MeterId.PatternOut)}");
        Assert.True(m.Peak(MeterId.Layer1) > 0.001f);            // the layer itself is still playing
    }

    [Fact]
    public void Meters_DecayToSilence_AfterTheNoteEnds()
    {
        using var r = Rig(0);
        r.Engine.NoteOn(0, 60, 110);
        r.Render(12000);
        Assert.True(r.Engine.Meters.Peak(MeterId.Layer1) > 0.001f);
        r.Engine.AllNotesOff();
        r.Render(96000);
        Assert.True(r.Engine.Meters.Peak(MeterId.Layer1) < 0.01f, $"{r.Engine.Meters.Peak(MeterId.Layer1)}");
    }

    [Fact]
    public void Meters_DoNotAllocate()
    {
        using var r = Rig();
        r.Engine.NoteOn(0, 60, 100); r.Engine.NoteOn(1, 64, 100);
        var buf = new float[512 * 2];
        for (int i = 0; i < 60; i++) r.Engine.Render(buf, 512);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 300; i++) { r.Engine.Render(buf, 512); _ = r.Engine.Meters.Peak(MeterId.FxOut); }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
