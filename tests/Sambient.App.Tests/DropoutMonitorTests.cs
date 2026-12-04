using Sambient.App.Settings;
using Sambient.App.ViewModels;
using Sambient.Audio;
using Xunit;

namespace Sambient.App.Tests;

public class DropoutMonitorTests
{
    private sealed class FakeDiag : IAudioDiagnostics
    {
        public long Underflows { get; set; }
        public long LateCallbacks { get; set; }
        public long Callbacks { get; set; }
        public double MaxRenderMs { get; set; }
        public double MaxCallbackGapMs { get; set; }
        public void ResetDiagnostics() { Underflows = LateCallbacks = 0; MaxRenderMs = MaxCallbackGapMs = 0; }
    }

    [Fact]
    public void ACleanStream_ShowsNoDropouts_AndTheRenderLoad()
    {
        var m = new DropoutMonitor();
        var d = new FakeDiag { Callbacks = 1000, MaxRenderMs = 2.13 };
        m.Update(d, 512, 48000);
        Assert.False(m.HasDropouts);
        Assert.Equal(0, m.Count);
        Assert.Equal("No dropouts", m.SummaryText);
        Assert.Equal("", m.BadgeText);
        Assert.Equal("Peak render 2.1 ms of 10.7 ms (20 %)", m.LoadText);
        Assert.Equal(2.13 / (512 * 1000.0 / 48000), m.PeakLoad, 6);
    }

    [Fact]
    public void LateCallbacksAndUnderflows_AreCountedTogether_AndResetClearsThem()
    {
        var m = new DropoutMonitor();
        var d = new FakeDiag { Callbacks = 500, LateCallbacks = 2, Underflows = 1, MaxRenderMs = 12 };
        m.Update(d, 512, 48000);
        Assert.True(m.HasDropouts);
        Assert.Equal(3, m.Count);
        Assert.Equal("3 dropouts (2 late, 1 underflow)", m.SummaryText);
        Assert.Equal("⚠ 3 DROPOUTS", m.BadgeText);
        Assert.True(m.PeakLoad > 1);                       // the engine missed the deadline

        d.LateCallbacks = 1; d.Underflows = 0;
        m.Update(d, 512, 48000);
        Assert.Equal("1 dropout (1 late, 0 underflows)", m.SummaryText);
        Assert.Equal("⚠ 1 DROPOUT", m.BadgeText);

        d.ResetDiagnostics();
        m.Update(d, 512, 48000);
        Assert.False(m.HasDropouts);
        Assert.Equal("No dropouts", m.SummaryText);
    }

    [Fact]
    public void BeforeTheStreamRuns_TheLoadIsUnknown()
    {
        var m = new DropoutMonitor();
        m.Update(new FakeDiag(), 0, 0);
        Assert.Equal("Peak render: —", m.LoadText);
        Assert.Equal(0, m.PeakLoad);
    }

    [Fact]
    public void TheOutputDeviceName_SurvivesASettingsRoundTrip()
    {
        string dir = Path.Combine(Path.GetTempPath(), "sambient-dev-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, "settings.json");
            var s = AppSettings.Load(path);
            Assert.Null(s.OutputDeviceName);
            s.OutputDeviceName = "USB Audio Interface";
            s.Save();
            Assert.Equal("USB Audio Interface", AppSettings.Load(path).OutputDeviceName);
        }
        finally { Directory.Delete(dir, true); }
    }
}
