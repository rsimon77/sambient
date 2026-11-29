using Avalonia;
using Avalonia.Input;
using Sambient.App.PianoRoll;
using Xunit;

namespace Sambient.App.Tests;

/// <summary>The draggable playhead of the piano roll: ruler hit-testing (scrub strip / END flag / step numbers) and the scrub gesture.</summary>
public class PlayheadScrubTests
{
    private static (PianoRollEditor ed, FakeRollHost host, long[] clock) Make(int length = 16)
    {
        var host = new FakeRollHost { Length = length };
        var ed = new PianoRollEditor(host);
        ed.SetSize(754, 400);
        ed.SetTrack(host.GetTrack());
        ed.View.SetScale(40, 14);
        ed.View.ScrollX = 0;
        var clock = new long[1];
        ed.Clock = () => clock[0];
        return (ed, host, clock);
    }

    private static double X(PianoRollEditor ed, double step) => ed.GridRect.X + ed.View.StepToX(step);
    private const double Upper = 6, Lower = 20;

    [Fact]
    public void HitTest_SeparatesScrubStrip_EndFlag_AndStepNumbers()
    {
        var (ed, _, _) = Make(16);
        Assert.Equal(RulerPart.Scrub, ed.RulerPartAt(new Point(X(ed, 5.5), Lower)));
        Assert.Equal(RulerPart.Steps, ed.RulerPartAt(new Point(X(ed, 5.5), Upper)));
        Assert.Equal(RulerPart.EndFlag, ed.RulerPartAt(new Point(X(ed, 16) + 2, Upper)));
        Assert.Equal(RulerPart.Scrub, ed.RulerPartAt(new Point(X(ed, 16) + 2, Lower)));       // the lower strip always scrubs
        Assert.Equal(RulerPart.None, ed.RulerPartAt(new Point(X(ed, 5), PianoRollEditor.RulerH + 10)));
        Assert.Equal(RulerPart.None, ed.RulerPartAt(new Point(10, Upper)));                   // key column
    }

    [Fact]
    public void StepNumberClick_StillSelectsTheStep_AndNeverSeeks()
    {
        var (ed, host, _) = Make(16);
        ed.SetPlayhead(3.2, false);
        var p = new Point(X(ed, 7.5), Upper);
        ed.PointerPressed(p, KeyModifiers.None, RollButton.Left, 1);
        ed.PointerReleased(p, KeyModifiers.None);
        Assert.Equal(7, host.SelectedStep);
        Assert.Empty(host.Seeks);
    }

    [Fact]
    public void EndFlagDrag_StillChangesTheLength_AndNeverSeeks()
    {
        var (ed, host, _) = Make(16);
        var from = new Point(X(ed, 16) + 1, Upper);
        ed.PointerPressed(from, KeyModifiers.None, RollButton.Left, 1);
        ed.PointerMoved(new Point(X(ed, 12) + 3, Upper), KeyModifiers.None);
        ed.PointerReleased(new Point(X(ed, 12) + 3, Upper), KeyModifiers.None);
        Assert.Equal(12, host.Length);
        Assert.Empty(host.Seeks);
    }

    [Fact]
    public void ScrubWhileStopped_SeeksOnReleaseOnly_AndShowsTheStartMarker()
    {
        var (ed, host, _) = Make(16);
        ed.PointerPressed(new Point(X(ed, 3.2), Lower), KeyModifiers.None, RollButton.Left, 1);
        Assert.Equal(3, ed.ScrubPreview);                                                      // snaps to whole steps
        ed.PointerMoved(new Point(X(ed, 9.4), Lower), KeyModifiers.None);
        Assert.Equal(9, ed.ScrubPreview);
        Assert.Empty(host.Seeks);
        ed.PointerReleased(new Point(X(ed, 9.4), Lower), KeyModifiers.None);
        Assert.Equal([9.0], host.Seeks);
        Assert.Null(ed.ScrubPreview);
        Assert.Equal(9, ed.StartMarker);
        Assert.Equal(-1, host.SelectedStep);                                                    // the step selection was not touched
    }

    [Fact]
    public void ScrubWhilePlaying_JumpsAtOnce_ThenFollowsAt10Hz()
    {
        var (ed, host, clock) = Make(16);
        ed.SetPlayhead(2.5, false);
        ed.PointerPressed(new Point(X(ed, 8), Lower), KeyModifiers.None, RollButton.Left, 1);
        Assert.Equal([8.0], host.Seeks);
        clock[0] += 30;
        ed.PointerMoved(new Point(X(ed, 9), Lower), KeyModifiers.None);
        Assert.Single(host.Seeks);                                                              // throttled
        clock[0] += 80;
        ed.PointerMoved(new Point(X(ed, 10), Lower), KeyModifiers.None);
        Assert.Equal([8.0, 10.0], host.Seeks);
        ed.PointerReleased(new Point(X(ed, 11), Lower), KeyModifiers.None);
        Assert.Equal(11.0, host.Seeks[^1]);
    }

    [Fact]
    public void Scrub_AltIsFree_AndIsClampedInsideTheTrack()
    {
        var (ed, host, _) = Make(16);
        var p = new Point(X(ed, 4.25), Lower);
        ed.PointerPressed(p, KeyModifiers.Alt, RollButton.Left, 1);
        Assert.Equal(4.25, ed.ScrubPreview!.Value, 3);
        ed.PointerMoved(new Point(X(ed, 40), Lower), KeyModifiers.None);
        Assert.Equal(15, ed.ScrubPreview);                                                      // last step
        ed.PointerMoved(new Point(X(ed, -3), Lower), KeyModifiers.None);
        Assert.Equal(0, ed.ScrubPreview);
        ed.PointerCancelled();
        Assert.Null(ed.ScrubPreview);
        Assert.Empty(host.Seeks);                                                               // cancelled: nothing sent
    }
}
