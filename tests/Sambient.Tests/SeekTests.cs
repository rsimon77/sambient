using Sambient.Engine;
using Sambient.Seq;

namespace Sambient.Tests;

/// <summary>SeekTo (draggable playhead): while playing, while stopped, polymeter mapping, ties, stuck notes, allocation.</summary>
public class SeekTests
{
    private static readonly double Step16 = SeqRig.StepSamples(0.25, 120);

    private static SeqRig Rig(int len = 8)
    {
        var r = new SeqRig(waitForWaves: true);
        for (int t = 1; t < 4; t++) r.Seq.SetTrackLength(t, 1);       // track 0 is the longest = the cycle master
        r.Seq.SetTrackLength(0, len); r.Seq.SetTrackStepNote(0, StepNote.Sixteenth1_16);
        for (int s = 0; s < len; s++) r.Seq.AddStepNote(0, s, 60 + s);
        return r;
    }

    private static SeqTapEvent Seeked(SeqRig r) => r.Of(SeqTapKind.Seek).Single();

    [Fact]
    public void SeekWhilePlaying_ResumesOnTheExactSample()
    {
        using var r = Rig();
        r.Seq.Play();
        r.Render(10000, block: 256);
        Assert.True(r.Seq.SeekTo(5.0));
        r.Render(16000, block: 256);
        var seek = Seeked(r);
        var steps = r.Of(SeqTapKind.Step, 0).Where(e => e.Sample >= seek.Sample).ToList();
        Assert.Equal(5, steps[0].Step);
        Assert.Equal(seek.Sample, steps[0].Sample);
        Assert.Equal(6, steps[1].Step);
        Assert.True(Math.Abs(steps[1].Sample - (seek.Sample + Step16)) < 1.0);
        Assert.True(Math.Abs(steps[2].Sample - (seek.Sample + 2 * Step16)) < 1.0);
    }

    [Fact]
    public void SeekToFraction_ContinuesWithTheRemainderOfTheStep()
    {
        using var r = Rig();
        r.Seq.Play();
        r.Render(5000);
        r.Seq.SeekTo(2.5);
        r.Render(4000);
        var seek = Seeked(r);
        var steps = r.Of(SeqTapKind.Step, 0).Where(e => e.Sample >= seek.Sample).ToList();
        Assert.Equal(3, steps[0].Step);
        Assert.True(Math.Abs(steps[0].Sample - (seek.Sample + 0.5 * Step16)) < 1.0);
    }

    [Fact]
    public void SeekIntoTheLastHalfStep_StillCountsThePatternCycle()
    {
        using var r = Rig(8);
        r.Seq.Play();
        r.Render(3000);
        r.Seq.SeekTo(7.5);
        r.Render(8000);
        var seek = Seeked(r);
        var cyc = r.Of(SeqTapKind.CycleBoundary).Where(e => e.Sample >= seek.Sample).ToList();
        Assert.NotEmpty(cyc);
        Assert.True(Math.Abs(cyc[0].Sample - (seek.Sample + 0.5 * Step16)) < 1.0);
        var next = r.Of(SeqTapKind.Step, 0).First(e => e.Sample >= seek.Sample + 0.4 * Step16);
        Assert.Equal(0, next.Step);                          // wrapped to step 1
    }

    [Fact]
    public void Seek_PlacesEveryTrackByItsOwnStepLength_Polymeter()
    {
        using var r = new SeqRig(waitForWaves: true);
        for (int t = 2; t < 4; t++) r.Seq.SetTrackLength(t, 1);
        r.Seq.SetTrackLength(0, 16); r.Seq.SetTrackStepNote(0, StepNote.Sixteenth1_16);     // 4 quarters
        r.Seq.SetTrackLength(1, 3); r.Seq.SetTrackStepNote(1, StepNote.Eighth1_8);          // 1.5 quarters
        for (int s = 0; s < 16; s++) r.Seq.AddStepNote(0, s, 60);
        for (int s = 0; s < 3; s++) r.Seq.AddStepNote(1, s, 64);
        r.Seq.Play();
        r.Render(2000);
        Assert.True(r.Seq.SeekTo(10.0, track: 0));        // 2.5 quarters -> track 1 at 5 eighths = step 5 mod 3 = 2
        r.Render(4000);
        var seek = Seeked(r);
        Assert.Equal(10, r.Of(SeqTapKind.Step, 0).First(e => e.Sample >= seek.Sample).Step);
        Assert.Equal(2, r.Of(SeqTapKind.Step, 1).First(e => e.Sample >= seek.Sample).Step);

        r.Events.Clear();
        r.Seq.SeekTo(2.5, track: 1);                      // 2.5 eighths = 1.25 quarters -> track 0 at 5 sixteenths; track 1 finishes its half step and wraps to step 1
        r.Render(9000);
        seek = Seeked(r);
        Assert.Equal(5, r.Of(SeqTapKind.Step, 0).First(e => e.Sample >= seek.Sample).Step);
        Assert.Equal(0, r.Of(SeqTapKind.Step, 1).First(e => e.Sample >= seek.Sample).Step);
    }

    [Fact]
    public void Seek_ContinuesTiesThatSpanTheTarget_AndLeavesNoStuckNotes()
    {
        using var r = Rig(8);
        r.Seq.ClearTrackNotes(0);
        r.Seq.AddStepNote(0, 1, 60, 100, tie: 6);          // steps 1..6
        r.Seq.AddStepNote(0, 4, 72, 100, tie: 1);
        r.Seq.AddStepNote(0, 6, 67, 100, tie: 1);
        r.Seq.Play();
        r.Render((int)(Step16 * 2.5));                      // inside step 2: the tied note is sounding
        r.Seq.SeekTo(5.0);
        r.Render(20000);
        var seek = Seeked(r);
        var after = r.Events.Where(e => e.Sample >= seek.Sample).ToList();
        Assert.Contains(after, e => e.Kind == SeqTapKind.NoteOn && e.Note == 60 && e.Sample == seek.Sample);     // the tie continues
        var off = after.First(e => e.Kind == SeqTapKind.NoteOff && e.Note == 60 && e.Sample > seek.Sample);
        Assert.True(Math.Abs(off.Sample - (seek.Sample + (1 + 6 - 1 + 0.98 - 5) * Step16)) < 1.5, $"{off.Sample - seek.Sample}");
        Assert.DoesNotContain(after, e => e.Kind == SeqTapKind.NoteOn && e.Note == 72);        // step 5 holds no other note
        r.Seq.Stop();
        r.Render(2000);
        var balance = new Dictionary<(int, int), int>();
        foreach (var e in r.Events)
        {
            if (e.Kind == SeqTapKind.NoteOn) balance[(e.Track, e.Note)] = balance.GetValueOrDefault((e.Track, e.Note)) + 1;
            if (e.Kind == SeqTapKind.NoteOff) balance[(e.Track, e.Note)] = balance.GetValueOrDefault((e.Track, e.Note)) - 1;
        }
        Assert.All(balance, kv => Assert.Equal(0, kv.Value));
    }

    [Fact]
    public void Seek_ReleasesTheNotesSoundingBeforeTheJump()
    {
        using var r = Rig(8);
        r.Seq.ClearTrackNotes(0);
        r.Seq.AddStepNote(0, 0, 60, 100, tie: 4);
        r.Seq.Play();
        r.Render((int)(Step16 * 1.5));
        r.Seq.SeekTo(6.0);                                  // the tie (0..3) no longer spans the target
        r.Render(4000);
        var seek = Seeked(r);
        Assert.Contains(r.Events, e => e.Kind == SeqTapKind.NoteOff && e.Note == 60 && e.Sample == seek.Sample);
        Assert.DoesNotContain(r.Events, e => e.Kind == SeqTapKind.NoteOn && e.Note == 60 && e.Sample >= seek.Sample);
    }

    [Fact]
    public void SeekWhileStopped_SetsTheStartPositionOfTheNextPlay()
    {
        using var r = Rig(8);
        Assert.False(r.Seq.HasStartPosition);
        Assert.Null(r.Seq.StartPositionSteps(0));
        Assert.True(r.Seq.SeekTo(6.0));
        Assert.True(r.Seq.HasStartPosition);
        Assert.Equal(6.0, r.Seq.StartPositionSteps(0)!.Value, 6);
        r.Seq.Play();
        r.Render((int)(Step16 * 3.2));
        var steps = r.Of(SeqTapKind.Step, 0);
        Assert.Equal(0, steps[0].Sample);
        Assert.Equal([6, 7, 0, 1], steps.Take(4).Select(e => e.Step).ToArray());
        Assert.True(Math.Abs(steps[1].Sample - Step16) < 1.0);
        r.Seq.Stop(); r.Render(1000);
        Assert.True(r.Seq.HasStartPosition);                 // survives a STOP from playing
        r.Seq.Stop(); r.Render(1000);
        Assert.False(r.Seq.HasStartPosition);                // STOP while stopped clears it
        r.Events.Clear();
        r.Seq.Play(); r.Render(2000);
        Assert.Equal(0, r.Of(SeqTapKind.Step, 0)[0].Step);
    }

    [Fact]
    public void StartPosition_AppliesAfterThePreCount()
    {
        using var r = Rig(8);
        r.Seq.RecordArmed = true; r.Seq.PreCountBeats = 1;
        r.Seq.SeekTo(4.0);
        r.Seq.Play();
        r.Render(SeqRig.Fs);                                // one beat pre-count + a bit
        var first = r.Of(SeqTapKind.Step, 0).First();
        Assert.Equal(4, first.Step);
        Assert.True(first.Sample >= SeqRig.StepSamples(1, 120) - 1);
    }

    [Fact]
    public void SeekWrapsIntoTheTrackLength_AndFollowsTheMasterByDefault()
    {
        using var r = new SeqRig(waitForWaves: true);
        r.Seq.SetTrackLength(0, 4); r.Seq.SetTrackLength(1, 12); r.Seq.SetTrackLength(2, 1); r.Seq.SetTrackLength(3, 1);
        Assert.Equal(1, r.Seq.MasterTrack);
        r.Seq.SeekTo(14.0);                                 // 14 mod 12 = 2 on the master
        Assert.Equal(2.0, r.Seq.StartPositionSteps(1)!.Value, 6);
        r.Seq.SeekTo(-1.0, 0);                              // -1 mod 4 = 3
        Assert.Equal(3.0, r.Seq.StartPositionSteps(0)!.Value, 6);
    }

    [Fact]
    public void SeekAndRender_DoNotAllocateOnTheAudioThread()
    {
        using var r = Rig(16);
        r.Seq.ClearTrackNotes(0);
        for (int s = 0; s < 16; s++) r.Seq.AddStepNote(0, s, 48 + s, 100, tie: 3);
        r.Seq.Tap = null;
        r.Seq.Play();
        var buf = new float[AudioEngine.MaxBlock * 2];
        for (int i = 0; i < 60; i++) r.Engine.Render(buf, 256);
        for (int i = 0; i < 6; i++) { r.Seq.SeekTo(i * 2.5); r.Engine.Render(buf, 256); }   // warm up the seek path
        long total = 0;
        for (int i = 0; i < 120; i++)
        {
            r.Seq.SeekTo((i * 3.7) % 16);                   // allocation of the posting side is not measured
            long before = GC.GetAllocatedBytesForCurrentThread();
            r.Engine.Render(buf, 256);
            total += GC.GetAllocatedBytesForCurrentThread() - before;
        }
        Assert.Equal(0, total);
    }

    [Fact]
    public void PositionSteps_ReportsThePlayheadAfterASeek()
    {
        using var r = Rig(8);
        Assert.Null(r.Seq.PositionSteps(0));
        r.Seq.Play(); r.Render(500);
        r.Seq.SeekTo(5.25); r.Render(16);
        double p = r.Seq.PositionSteps(0)!.Value;
        Assert.InRange(p, 5.25, 5.25 + 16 / Step16 + 0.01);
        Assert.InRange(r.Seq.PositionQuarters, 5.25 * 0.25, 5.25 * 0.25 + 0.01);
    }
}
